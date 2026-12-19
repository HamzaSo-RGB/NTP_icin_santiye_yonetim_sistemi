using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Services;
using SantiyeYS.UI.Forms;

namespace SantiyeYS.UI.Controls;

/// <summary>
/// Personel avans listesi, ekleme ve silme işlemlerini yöneten modül kontrolü.
/// </summary>
public class AdvanceControl : BaseModuleControl
{
    private readonly IAdvanceService _advanceService;
    private readonly IEmployeeService _employeeService;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;

    private readonly GridControl _gridControl;
    private readonly GridView _gridView;
    private readonly SimpleButton _addButton = new() { Text = "Avans Ekle" };
    private readonly SimpleButton _deleteButton = new() { Text = "Seçileni Sil" };
    private readonly SimpleButton _exportButton = new() { Text = "Excel'e Aktar" };

    /// <summary>
    /// Seçili avans değiştiğinde tetiklenir.
    /// </summary>
    public event EventHandler? SelectedAdvanceChanged;

    public AdvanceControl(
        IAdvanceService advanceService,
        IEmployeeService employeeService,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService)
    {
        _advanceService = advanceService ?? throw new ArgumentNullException(nameof(advanceService));
        _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));

        ModuleTitle = "Avans Yönetimi";

        _gridControl = new GridControl { Dock = DockStyle.Fill };
        _gridView = new GridView(_gridControl);
        _gridControl.MainView = _gridView;

        ConfigureGridView();
        var actionPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            Padding = new Padding(8, 6, 8, 0),
            WrapContents = false
        };
        actionPanel.Controls.Add(_addButton);
        actionPanel.Controls.Add(_deleteButton);
        actionPanel.Controls.Add(_exportButton);
        _addButton.Width = 110;
        _deleteButton.Width = 120;
        _exportButton.Width = 120;
        _addButton.Enabled = CanManageAdvances;
        _deleteButton.Enabled = false;
        _addButton.Click += async (_, _) => await AddAdvanceAsync();
        _deleteButton.Click += async (_, _) => await DeleteSelectedAdvanceAsync();
        _exportButton.Click += (_, _) => ExportToExcel();

        Controls.Add(_gridControl);
        Controls.Add(actionPanel);
        _gridControl.BringToFront();

        _sessionContext.ActiveProjectChanged += OnActiveProjectChanged;
        Disposed += (_, _) => _sessionContext.ActiveProjectChanged -= OnActiveProjectChanged;
        Load += async (_, _) => await SafeRefreshAsync();
    }

    public bool CanManageAdvances =>
        _sessionContext.CurrentRole.HasValue &&
        _authorizationService.CanManageEmployeesAndAdvances(_sessionContext.CurrentRole.Value);

    public AdvanceDto? SelectedAdvance => _gridView.GetFocusedRow() as AdvanceDto;

    private void ConfigureGridView()
    {
        _gridView.OptionsBehavior.Editable = false;
        _gridView.OptionsBehavior.ReadOnly = true;
        _gridView.OptionsView.ShowAutoFilterRow = true;
        _gridView.OptionsView.ShowGroupPanel = true;
        _gridView.OptionsView.ShowFooter = true;
        _gridView.OptionsView.ColumnAutoWidth = false;
        _gridView.OptionsView.EnableAppearanceEvenRow = true;
        _gridView.OptionsFind.AlwaysVisible = true;
        _gridView.OptionsFind.FindNullPrompt = "Personel veya açıklama ara...";
        _gridView.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";

        var amountColumn = new GridColumn
        {
            FieldName = nameof(AdvanceDto.Amount),
            Caption = "Tutar (TL)",
            Width = 130,
            Visible = true,
            DisplayFormat = { FormatType = DevExpress.Utils.FormatType.Numeric, FormatString = "N2" }
        };
        amountColumn.Summary.Add(DevExpress.Data.SummaryItemType.Sum, nameof(AdvanceDto.Amount), "Toplam: {0:N2}");

        _gridView.Columns.AddRange(new[]
        {
            new GridColumn { FieldName = nameof(AdvanceDto.EmployeeName), Caption = "Personel", Width = 190, Visible = true },
            amountColumn,
            new GridColumn
            {
                FieldName = nameof(AdvanceDto.RequestDate),
                Caption = "Tarih",
                Width = 110,
                Visible = true,
                DisplayFormat = { FormatType = DevExpress.Utils.FormatType.DateTime, FormatString = "dd.MM.yyyy" }
            },
            new GridColumn { FieldName = nameof(AdvanceDto.Status), Caption = "Durum", Width = 110, Visible = true },
            new GridColumn { FieldName = nameof(AdvanceDto.Description), Caption = "Açıklama", Width = 280, Visible = true }
        });

        _gridView.FocusedRowChanged += (_, _) =>
        {
            UpdateActionButtons();
            SelectedAdvanceChanged?.Invoke(this, EventArgs.Empty);
        };
    }

    private void UpdateActionButtons()
    {
        _addButton.Enabled = CanManageAdvances;
        _deleteButton.Enabled = CanManageAdvances && SelectedAdvance != null;
    }

    private async void OnActiveProjectChanged(object? sender, EventArgs e)
    {
        await SafeRefreshAsync();
    }

    public override async Task RefreshDataAsync()
    {
        var advances = await _advanceService.GetAdvancesAsync(projectId: _sessionContext.ActiveProjectId);
        _gridControl.DataSource = advances;
        _gridView.BestFitColumns();
        UpdateActionButtons();
        SelectedAdvanceChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task AddAdvanceAsync()
    {
        if (!CanManageAdvances)
        {
            ShowWarning("Avans ekleme yetkiniz bulunmamaktadır.");
            return;
        }

        try
        {
            var employees = await _employeeService.GetAllEmployeesAsync(_sessionContext.ActiveProjectId);
            using var form = new AdvanceEditForm(_advanceService, employees);
            if (form.ShowDialog(FindForm()) == DialogResult.OK)
            {
                await SafeRefreshAsync();
                ShowInfo("Avans kaydı başarıyla oluşturuldu.");
            }
        }
        catch (Exception ex)
        {
            HandleException(ex, "Avans formu açılırken hata oluştu.");
        }
    }

    public async Task DeleteSelectedAdvanceAsync()
    {
        if (!CanManageAdvances)
        {
            ShowWarning("Avans silme yetkiniz bulunmamaktadır.");
            return;
        }

        var selected = SelectedAdvance;
        if (selected == null)
        {
            ShowWarning("Lütfen silmek istediğiniz avans kaydını tablodan seçiniz.");
            return;
        }

        if (!ConfirmAction(
                $"'{selected.EmployeeName}' için {selected.Amount:N2} TL tutarındaki avans kaydını silmek istediğinize emin misiniz?",
                "Avans Silme Onayı"))
        {
            return;
        }

        try
        {
            await _advanceService.DeleteAdvanceAsync(selected.Id);
            await SafeRefreshAsync();
            ShowInfo("Avans kaydı başarıyla silindi.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Avans silinirken hata oluştu.");
        }
    }

    public void ExportToExcel()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Excel Dosyası Olarak Kaydet",
            Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
            FileName = $"Avans_Listesi_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
        };

        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _gridView.ExportToXlsx(dialog.FileName);
            ShowInfo("Avans listesi Excel dosyasına başarıyla aktarıldı.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Excel dışa aktarma sırasında hata oluştu.");
        }
    }
}