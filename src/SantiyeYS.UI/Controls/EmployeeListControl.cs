using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Services;
using SantiyeYS.UI.Forms;

namespace SantiyeYS.UI.Controls;

/// <summary>
/// Personel listeleme, filtreleme, arama ve CRUD işlemlerini yöneten modül kontrolü.
/// </summary>
public class EmployeeListControl : BaseModuleControl
{
    private readonly IEmployeeService _employeeService;
    private readonly IProjectService _projectService;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;

    private readonly GridControl _gridControl;
    private readonly GridView _gridView;

    /// <summary>
    /// Seçili personel değiştiğinde tetiklenir.
    /// </summary>
    public event EventHandler? SelectedEmployeeChanged;

    public EmployeeListControl(
        IEmployeeService employeeService,
        IProjectService projectService,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService)
    {
        _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));
        _projectService = projectService ?? throw new ArgumentNullException(nameof(projectService));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));

        ModuleTitle = "Personel Yönetimi";

        _gridControl = new GridControl { Dock = DockStyle.Fill };
        _gridView = new GridView(_gridControl);
        _gridControl.MainView = _gridView;

        ConfigureGridView();

        Controls.Add(_gridControl);
        _gridControl.BringToFront();

        _sessionContext.ActiveProjectChanged += OnActiveProjectChanged;
        Disposed += (_, _) => _sessionContext.ActiveProjectChanged -= OnActiveProjectChanged;
        Load += async (_, _) => await SafeRefreshAsync();
    }

    public bool CanManageEmployees =>
        _sessionContext.CurrentRole.HasValue &&
        _authorizationService.CanManageEmployeesAndAdvances(_sessionContext.CurrentRole.Value);

    public EmployeeDto? SelectedEmployee => _gridView.GetFocusedRow() as EmployeeDto;

    private void ConfigureGridView()
    {
        _gridView.OptionsBehavior.Editable = false;
        _gridView.OptionsBehavior.ReadOnly = true;
        _gridView.OptionsView.ShowAutoFilterRow = true;
        _gridView.OptionsView.ShowGroupPanel = true;
        _gridView.OptionsView.ColumnAutoWidth = false;
        _gridView.OptionsView.EnableAppearanceEvenRow = true;
        _gridView.OptionsFind.AlwaysVisible = true;
        _gridView.OptionsFind.FindNullPrompt = "Ad, soyad, unvan veya ekip ara...";
        _gridView.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";

        _gridView.Columns.AddRange(new[]
        {
            new GridColumn { FieldName = nameof(EmployeeDto.FullName), Caption = "Ad Soyad", Width = 170, Visible = true },
            new GridColumn { FieldName = nameof(EmployeeDto.Title), Caption = "Unvan", Width = 150, Visible = true },
            new GridColumn { FieldName = nameof(EmployeeDto.Team), Caption = "Ekip", Width = 120, Visible = true },
            new GridColumn { FieldName = nameof(EmployeeDto.PhoneNumber), Caption = "Telefon", Width = 120, Visible = true },
            new GridColumn { FieldName = nameof(EmployeeDto.ProjectName), Caption = "Şantiye", Width = 200, Visible = true },
            new GridColumn { FieldName = nameof(EmployeeDto.SubcontractorName), Caption = "Taşeron", Width = 180, Visible = true },
            new GridColumn
            {
                FieldName = nameof(EmployeeDto.DailyWage),
                Caption = "Günlük Yevmiye (TL)",
                Width = 140,
                Visible = true,
                DisplayFormat = { FormatType = DevExpress.Utils.FormatType.Numeric, FormatString = "N2" }
            },
            new GridColumn
            {
                FieldName = nameof(EmployeeDto.HireDate),
                Caption = "İşe Giriş",
                Width = 100,
                Visible = true,
                DisplayFormat = { FormatType = DevExpress.Utils.FormatType.DateTime, FormatString = "dd.MM.yyyy" }
            },
            new GridColumn { FieldName = nameof(EmployeeDto.IsActive), Caption = "Durum", Width = 90, Visible = true }
        });

        _gridView.FocusedRowChanged += (_, _) => SelectedEmployeeChanged?.Invoke(this, EventArgs.Empty);

        _gridView.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == nameof(EmployeeDto.IsActive) && e.Value is bool active)
            {
                e.DisplayText = active ? "Aktif" : "Pasif";
            }
        };

        _gridView.RowCellStyle += (_, e) =>
        {
            if (e.Column.FieldName != nameof(EmployeeDto.IsActive))
                return;

            if (_gridView.GetRowCellValue(e.RowHandle, nameof(EmployeeDto.IsActive)) is not bool active)
                return;

            e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
            e.Appearance.Options.UseFont = true;
            e.Appearance.Options.UseBackColor = true;
            e.Appearance.Options.UseForeColor = true;

            if (active)
            {
                e.Appearance.BackColor = Color.FromArgb(230, 247, 236);
                e.Appearance.ForeColor = Color.FromArgb(25, 135, 84);
            }
            else
            {
                e.Appearance.BackColor = Color.FromArgb(253, 237, 237);
                e.Appearance.ForeColor = Color.FromArgb(220, 53, 69);
            }
        };

        _gridView.DoubleClick += async (_, _) =>
        {
            if (CanManageEmployees && SelectedEmployee != null)
            {
                await EditSelectedEmployeeAsync();
            }
        };
    }

    private async void OnActiveProjectChanged(object? sender, EventArgs e)
    {
        await SafeRefreshAsync();
    }

    public override async Task RefreshDataAsync()
    {
        var employees = await _employeeService.GetAllEmployeesAsync(_sessionContext.ActiveProjectId);
        _gridControl.DataSource = employees;
        _gridView.BestFitColumns();
        SelectedEmployeeChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task AddEmployeeAsync()
    {
        if (!CanManageEmployees)
        {
            ShowWarning("Personel ekleme yetkiniz bulunmamaktadır.");
            return;
        }

        using var form = new EmployeeEditForm(_employeeService, _projectService);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await SafeRefreshAsync();
            ShowInfo("Personel kaydı başarıyla oluşturuldu.");
        }
    }

    public async Task EditSelectedEmployeeAsync()
    {
        if (!CanManageEmployees)
        {
            ShowWarning("Personel düzenleme yetkiniz bulunmamaktadır.");
            return;
        }

        var selected = SelectedEmployee;
        if (selected == null)
        {
            ShowWarning("Lütfen düzenlemek istediğiniz personeli tablodan seçiniz.");
            return;
        }

        using var form = new EmployeeEditForm(_employeeService, _projectService, selected);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await SafeRefreshAsync();
            ShowInfo("Personel bilgileri başarıyla güncellendi.");
        }
    }

    public async Task DeleteSelectedEmployeeAsync()
    {
        if (!CanManageEmployees)
        {
            ShowWarning("Personel silme yetkiniz bulunmamaktadır.");
            return;
        }

        var selected = SelectedEmployee;
        if (selected == null)
        {
            ShowWarning("Lütfen silmek istediğiniz personeli tablodan seçiniz.");
            return;
        }

        if (!ConfirmAction($"'{selected.FullName}' personelini silmek istediğinize emin misiniz?", "Personel Silme Onayı"))
        {
            return;
        }

        try
        {
            await _employeeService.DeleteEmployeeAsync(selected.Id);
            await SafeRefreshAsync();
            ShowInfo("Personel kaydı başarıyla silindi.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Personel silinirken hata oluştu.");
        }
    }

    public void ExportToExcel()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Excel Dosyası Olarak Kaydet",
            Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
            FileName = $"Personel_Listesi_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
        };

        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _gridView.ExportToXlsx(dialog.FileName);
            ShowInfo("Personel listesi Excel dosyasına başarıyla aktarıldı.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Excel dışa aktarma sırasında hata oluştu.");
        }
    }
}
