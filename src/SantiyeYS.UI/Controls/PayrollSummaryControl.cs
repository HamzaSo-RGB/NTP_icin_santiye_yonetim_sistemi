using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Services;

namespace SantiyeYS.UI.Controls;

/// <summary>
/// Ay ve şantiye bazında personel hakediş özetini (çalışılan gün, fazla mesai, brüt, avans, net) gösteren modül.
/// </summary>
public class PayrollSummaryControl : BaseModuleControl
{
    private readonly IPayrollService _payrollService;
    private readonly ISessionContext _sessionContext;

    private readonly GridControl _gridControl;
    private readonly GridView _gridView;
    private readonly SpinEdit _spinYear = new();
    private readonly SpinEdit _spinMonth = new();
    private readonly LabelControl _lblInfo = new();
    private readonly SimpleButton _exportButton = new() { Text = "Excel'e Aktar" };

    public PayrollSummaryControl(IPayrollService payrollService, ISessionContext sessionContext)
    {
        _payrollService = payrollService ?? throw new ArgumentNullException(nameof(payrollService));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));

        ModuleTitle = "Hakediş Özeti";

        _gridControl = new GridControl { Dock = DockStyle.Fill };
        _gridView = new GridView(_gridControl);
        _gridControl.MainView = _gridView;

        ConfigureGridView();
        var filterPanel = BuildFilterPanel();

        Controls.Add(_gridControl);
        Controls.Add(filterPanel);
        _gridControl.BringToFront();

        _spinYear.EditValueChanged += async (_, _) => await SafeRefreshAsync();
        _spinMonth.EditValueChanged += async (_, _) => await SafeRefreshAsync();
        _exportButton.Click += (_, _) => ExportToExcel();

        _sessionContext.ActiveProjectChanged += OnActiveProjectChanged;
        Disposed += (_, _) => _sessionContext.ActiveProjectChanged -= OnActiveProjectChanged;
        Load += async (_, _) => await SafeRefreshAsync();
    }

    private Control BuildFilterPanel()
    {
        _spinYear.Properties.MinValue = 2020;
        _spinYear.Properties.MaxValue = 2100;
        _spinYear.Properties.IsFloatValue = false;
        _spinYear.Properties.Mask.EditMask = "d";
        _spinYear.Properties.Mask.UseMaskAsDisplayFormat = true;
        _spinYear.Value = DateTime.Today.Year;
        _spinYear.Width = 80;

        _spinMonth.Properties.MinValue = 1;
        _spinMonth.Properties.MaxValue = 12;
        _spinMonth.Properties.IsFloatValue = false;
        _spinMonth.Properties.Mask.EditMask = "d";
        _spinMonth.Properties.Mask.UseMaskAsDisplayFormat = true;
        _spinMonth.Value = DateTime.Today.Month;
        _spinMonth.Width = 60;
        _exportButton.Width = 120;

        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(8, 8, 8, 0),
            WrapContents = false
        };

        panel.Controls.Add(new LabelControl { Text = "Yıl:", Margin = new Padding(0, 6, 4, 0) });
        panel.Controls.Add(_spinYear);
        panel.Controls.Add(new LabelControl { Text = "Ay:", Margin = new Padding(16, 6, 4, 0) });
        panel.Controls.Add(_spinMonth);
        panel.Controls.Add(_exportButton);
        _lblInfo.Margin = new Padding(24, 6, 0, 0);
        panel.Controls.Add(_lblInfo);
        return panel;
    }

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
        _gridView.OptionsFind.FindNullPrompt = "Personel ara...";
        _gridView.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";

        _gridView.Columns.AddRange(new[]
        {
            new GridColumn { FieldName = nameof(PayrollSummaryDto.EmployeeName), Caption = "Personel", Width = 190, Visible = true },
            Number(nameof(PayrollSummaryDto.WorkedDays), "Çalışılan Gün", 120, sum: true),
            Number(nameof(PayrollSummaryDto.OvertimeHours), "Fazla Mesai (Saat)", 140, sum: true),
            Number(nameof(PayrollSummaryDto.BasePay), "Yevmiye Tutarı (TL)", 150, sum: true),
            Number(nameof(PayrollSummaryDto.OvertimePay), "Mesai Tutarı (TL)", 140, sum: true),
            Number(nameof(PayrollSummaryDto.GrossPay), "Brüt (TL)", 130, sum: true),
            Number(nameof(PayrollSummaryDto.AdvanceDeductions), "Avans (TL)", 120, sum: true),
            Number(nameof(PayrollSummaryDto.NetPay), "Net Ödenecek (TL)", 150, sum: true)
        });
    }

    private static GridColumn Number(string field, string caption, int width, bool sum)
    {
        var column = new GridColumn
        {
            FieldName = field,
            Caption = caption,
            Width = width,
            Visible = true,
            DisplayFormat = { FormatType = DevExpress.Utils.FormatType.Numeric, FormatString = "N2" }
        };

        if (sum)
        {
            column.Summary.Add(DevExpress.Data.SummaryItemType.Sum, field, "{0:N2}");
        }

        return column;
    }

    private async void OnActiveProjectChanged(object? sender, EventArgs e)
    {
        await SafeRefreshAsync();
    }

    public override async Task RefreshDataAsync()
    {
        if (_sessionContext.ActiveProjectId is not int projectId)
        {
            _gridControl.DataSource = null;
            _lblInfo.Text = "Hakediş özeti için önce Ribbon'dan bir aktif şantiye seçiniz.";
            return;
        }

        _lblInfo.Text = string.Empty;
        int year = (int)_spinYear.Value;
        int month = (int)_spinMonth.Value;

        var summaries = await _payrollService.CalculateMonthlyPayrollAsync(projectId, year, month);
        _gridControl.DataSource = summaries;
        _gridView.BestFitColumns();
    }

    public void ExportToExcel()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Excel Dosyası Olarak Kaydet",
            Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
            FileName = $"Hakedis_Ozeti_{_spinYear.Value}_{_spinMonth.Value:00}.xlsx"
        };

        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _gridView.ExportToXlsx(dialog.FileName);
            ShowInfo("Hakediş özeti Excel dosyasına başarıyla aktarıldı.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Excel dışa aktarma sırasında hata oluştu.");
        }
    }
}