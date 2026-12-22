using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Services;

namespace SantiyeYS.UI.Controls;

/// <summary>
/// Aktif şantiye KPI kartları ve grafiklerini gösteren dashboard sekmesi.
/// </summary>
public sealed class DashboardModuleControl : BaseModuleControl
{
    private readonly IDashboardService _dashboardService;
    private readonly IReportDataService _reportDataService;
    private readonly IReadOnlyList<IReportExporter> _exporters;
    private readonly ISessionContext _sessionContext;
    private readonly FlowLayoutPanel _cards = new() { Dock = DockStyle.Top, Height = 126, Padding = new Padding(8), WrapContents = false, AutoScroll = true };
    private readonly ChartControl _taskChart = new() { Dock = DockStyle.Fill };
    private readonly ChartControl _paymentChart = new() { Dock = DockStyle.Fill };
    private readonly TableLayoutPanel _chartsLayout;
    private readonly LabelControl _emptyState = new() { Dock = DockStyle.Fill, Text = "Dashboard verilerini görüntülemek için aktif bir şantiye seçiniz.", Visible = false };
    private readonly ComboBoxEdit _reportSelector = new() { Width = 220 };

    public DashboardModuleControl(IDashboardService dashboardService, IReportDataService reportDataService, IEnumerable<IReportExporter> exporters, ISessionContext sessionContext)
    {
        _dashboardService = dashboardService ?? throw new ArgumentNullException(nameof(dashboardService));
        _reportDataService = reportDataService ?? throw new ArgumentNullException(nameof(reportDataService));
        _exporters = exporters?.ToList() ?? throw new ArgumentNullException(nameof(exporters));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        ModuleTitle = "Dashboard";
        ConfigureCharts();
        ConfigureReportSelector();

        _chartsLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(8) };
        _chartsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _chartsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _chartsLayout.Controls.Add(_taskChart, 0, 0);
        _chartsLayout.Controls.Add(_paymentChart, 1, 0);
        var chartHost = new PanelControl { Dock = DockStyle.Fill };
        chartHost.Controls.Add(_chartsLayout);
        chartHost.Controls.Add(_emptyState);

        var exportBar = new FlowLayoutPanel { Dock = DockStyle.Fill, Height = 42, Padding = new Padding(6) };
        exportBar.Controls.Add(new LabelControl { Text = "Rapor:", Padding = new Padding(0, 8, 0, 0) });
        exportBar.Controls.Add(_reportSelector);
        foreach (var exporter in _exporters)
        {
            var button = new SimpleButton { Text = $"{exporter.FormatName} dışa aktar", Width = 130 };
            button.Click += async (_, _) => await ExportReportAsync(exporter);
            exportBar.Controls.Add(button);
        }

        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 126));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.Controls.Add(exportBar, 0, 0);
        content.Controls.Add(_cards, 0, 1);
        content.Controls.Add(chartHost, 0, 2);
        Controls.Add(content);
        content.BringToFront();
        _emptyState.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _emptyState.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _emptyState.Appearance.Options.UseTextOptions = true;
        _sessionContext.ActiveProjectChanged += OnActiveProjectChanged;
        Disposed += (_, _) => _sessionContext.ActiveProjectChanged -= OnActiveProjectChanged;
        Load += async (_, _) => await SafeRefreshAsync();
    }

    /// <inheritdoc />
    public override async Task RefreshDataAsync()
    {
        if (_sessionContext.ActiveProjectId is not int projectId)
        {
            _cards.Controls.Clear();
            _taskChart.Series.Clear();
            _paymentChart.Series.Clear();
            _chartsLayout.Visible = false;
            _emptyState.Visible = true;
            return;
        }

        DashboardDto dashboard = await _dashboardService.GetDashboardAsync(projectId);
        _chartsLayout.Visible = true;
        _emptyState.Visible = false;
        SetCards(dashboard);
        SetTaskChart(dashboard.TaskStatuses);
        SetPaymentChart(dashboard.MonthlyProgressPayments);
    }

    private async void OnActiveProjectChanged(object? sender, EventArgs e) => await SafeRefreshAsync();

    private void ConfigureCharts()
    {
        _taskChart.Titles.Add(new ChartTitle { Text = "Görev Durumu" });
        _paymentChart.Titles.Add(new ChartTitle { Text = "Aylık Hakediş (TL)" });
        _taskChart.Legend.Visibility = DevExpress.Utils.DefaultBoolean.True;
        _paymentChart.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False;
    }

    private void ConfigureReportSelector()
    {
        _reportSelector.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _reportSelector.Properties.Items.AddRange(["Hakediş Özeti", "Stok Durumu", "Sözleşme Özeti"]);
        _reportSelector.SelectedIndex = 0;
    }

    private void SetCards(DashboardDto data)
    {
        _cards.Controls.Clear();
        AddCard("Aktif Personel", data.ActiveEmployeeCount.ToString("N0"));
        AddCard("Bu Ay Puantaj Günü", data.MonthlyAttendanceDays.ToString("N0"));
        AddCard("Geciken Görev", data.OverdueTaskCount.ToString("N0"));
        AddCard("Kritik Stok", data.CriticalStockCount.ToString("N0"));
        AddCard("Açık Sipariş", data.OpenPurchaseOrderCount.ToString("N0"));
        AddCard("Bu Ay Hakediş", $"{data.MonthlyProgressPaymentTotal:N2} TL");
    }

    private void AddCard(string title, string value)
    {
        var card = new PanelControl { Width = 188, Height = 100, Margin = new Padding(5) };
        var label = new LabelControl { Text = title, Dock = DockStyle.Top, Height = 30 };
        label.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        label.Appearance.Options.UseFont = true;
        var number = new LabelControl { Text = value, Dock = DockStyle.Fill };
        number.Appearance.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        number.Appearance.Options.UseFont = true;
        number.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        number.Appearance.Options.UseTextOptions = true;
        card.Controls.Add(number);
        card.Controls.Add(label);
        _cards.Controls.Add(card);
    }

    private void SetTaskChart(IReadOnlyList<TaskStatusSliceDto> items)
    {
        _taskChart.Series.Clear();
        var series = new Series("Görev Durumu", ViewType.Pie);
        foreach (var item in items) series.Points.Add(new SeriesPoint(item.Status, item.Count));
        _taskChart.Series.Add(series);
    }

    private void SetPaymentChart(IReadOnlyList<MonthlyProgressPaymentDto> items)
    {
        _paymentChart.Series.Clear();
        var series = new Series("Hakediş", ViewType.Bar);
        foreach (var item in items) series.Points.Add(new SeriesPoint(item.Month, item.Amount));
        _paymentChart.Series.Add(series);
    }

    private async Task ExportReportAsync(IReportExporter exporter)
    {
        if (_sessionContext.ActiveProjectId is not int projectId)
        {
            ShowWarning("Rapor dışa aktarmak için önce aktif bir şantiye seçiniz.");
            return;
        }
        var kind = _reportSelector.SelectedIndex switch
        {
            0 => ReportKind.ProgressPaymentSummary,
            1 => ReportKind.StockStatus,
            2 => ReportKind.ContractSummary,
            _ => throw new InvalidOperationException("Geçersiz rapor türü seçildi.")
        };
        try
        {
            var report = await _reportDataService.GetReportAsync(kind, projectId);
            using var dialog = new SaveFileDialog
            {
                Filter = $"{exporter.FormatName} dosyası (*{exporter.FileExtension})|*{exporter.FileExtension}",
                DefaultExt = exporter.FileExtension.TrimStart('.'),
                FileName = $"{report.Title.Replace(' ', '_')}{exporter.FileExtension}"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            exporter.Export(report, dialog.FileName);
            ShowInfo("Rapor dışa aktarıldı.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Rapor dışa aktarılırken hata oluştu.");
        }
    }
}
