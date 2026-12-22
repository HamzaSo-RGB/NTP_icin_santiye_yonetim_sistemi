using System.IO;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using SantiyeYS.AI;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Services;
using SantiyeYS.UI.Forms;

namespace SantiyeYS.UI.Controls;

/// <summary>
/// Aktif şantiyenin günlük raporlarını listeleyip düzenleyen ekran.
/// </summary>
public sealed class DailyReportModuleControl : BaseModuleControl
{
    private readonly IDailyReportService _reportService;
    private readonly IAiService _aiService;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;
    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };
    private readonly GridView _view;
    private readonly PictureEdit _preview = new() { Dock = DockStyle.Fill, Properties = { SizeMode = DevExpress.XtraEditors.Controls.PictureSizeMode.Zoom } };

    public DailyReportModuleControl(IDailyReportService reportService, IAiService aiService, ISessionContext sessionContext, IAuthorizationService authorizationService)
    {
        _reportService = reportService ?? throw new ArgumentNullException(nameof(reportService));
        _aiService = aiService ?? throw new ArgumentNullException(nameof(aiService));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
        ModuleTitle = "Günlük Şantiye Raporları";
        _view = new GridView(_grid);
        _grid.MainView = _view;
        ConfigureGrid();

        var split = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = false, SplitterPosition = 690 };
        split.Panel1.Controls.Add(_grid);
        split.Panel2.Controls.Add(_preview);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(4) };
        var add = new SimpleButton { Text = "Yeni Rapor", Width = 105 };
        var edit = new SimpleButton { Text = "Düzenle", Width = 90 };
        var delete = new SimpleButton { Text = "Sil", Width = 70 };
        var export = new SimpleButton { Text = "Excel'e Aktar", Width = 120 };
        add.Click += async (_, _) => await AddReportAsync();
        edit.Click += async (_, _) => await EditSelectedAsync();
        delete.Click += async (_, _) => await DeleteSelectedAsync();
        export.Click += (_, _) => ExportToExcel();
        actions.Controls.AddRange([add, edit, delete, export]);
        Controls.Add(split);
        Controls.Add(actions);
        actions.BringToFront();
        _sessionContext.ActiveProjectChanged += OnActiveProjectChanged;
        Disposed += (_, _) => _sessionContext.ActiveProjectChanged -= OnActiveProjectChanged;
        Load += async (_, _) => await SafeRefreshAsync();
    }

    private DailyReportDto? SelectedReport => _view.GetFocusedRow() as DailyReportDto;
    private bool CanWrite => _sessionContext.CurrentRole is { } role && _authorizationService.CanManageDailyReports(role);

    private void ConfigureGrid()
    {
        _view.OptionsBehavior.Editable = false;
        _view.OptionsBehavior.ReadOnly = true;
        _view.OptionsView.ShowAutoFilterRow = true;
        _view.OptionsView.ShowGroupPanel = true;
        _view.OptionsView.ColumnAutoWidth = false;
        _view.OptionsFind.AlwaysVisible = true;
        _view.OptionsFind.FindNullPrompt = "Tarih, hava durumu veya yapılan işi ara...";
        _view.Columns.AddRange([
            new GridColumn { FieldName = nameof(DailyReportDto.ReportDate), Caption = "Tarih", Visible = true, Width = 100, DisplayFormat = { FormatType = DevExpress.Utils.FormatType.DateTime, FormatString = "dd.MM.yyyy" } },
            new GridColumn { FieldName = nameof(DailyReportDto.WeatherCondition), Caption = "Hava Durumu", Visible = true, Width = 120 },
            new GridColumn { FieldName = nameof(DailyReportDto.Temperature), Caption = "Sıcaklık (°C)", Visible = true, Width = 100 },
            new GridColumn { FieldName = nameof(DailyReportDto.TotalWorkersCount), Caption = "İşçi Sayısı", Visible = true, Width = 90 },
            new GridColumn { FieldName = nameof(DailyReportDto.WorkDoneSummary), Caption = "Yapılan İş", Visible = true, Width = 330 },
            new GridColumn { FieldName = nameof(DailyReportDto.IssuesAndBlockers), Caption = "Sorunlar", Visible = true, Width = 250 },
            new GridColumn { FieldName = nameof(DailyReportDto.PreparedByName), Caption = "Hazırlayan", Visible = true, Width = 150 },
            new GridColumn { FieldName = nameof(DailyReportDto.Photos), Caption = "Fotoğraf", Visible = true, Width = 80 }
        ]);
        _view.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == nameof(DailyReportDto.Photos) && e.Value is IReadOnlyCollection<DailyReportPhotoDto> photos)
                e.DisplayText = photos.Count.ToString();
        };
        _view.FocusedRowChanged += (_, _) => PreviewFirstPhoto();
    }

    private async void OnActiveProjectChanged(object? sender, EventArgs e) => await SafeRefreshAsync();

    public override async Task RefreshDataAsync()
    {
        if (_sessionContext.ActiveProjectId is not int projectId)
        {
            _grid.DataSource = null;
            _preview.Image = null;
            ShowInfo("Günlük raporları görüntülemek için önce aktif bir şantiye seçiniz.");
            return;
        }
        _grid.DataSource = await _reportService.GetReportsAsync(projectId);
        _view.BestFitColumns();
        PreviewFirstPhoto();
    }

    private async Task AddReportAsync()
    {
        if (!CanWrite) { ShowWarning("Günlük rapor oluşturma yetkiniz bulunmamaktadır."); return; }
        if (_sessionContext.ActiveProjectId is not int projectId) { ShowWarning("Önce aktif bir şantiye seçiniz."); return; }
        using var form = new DailyReportEditForm(_reportService, _aiService, projectId);
        if (form.ShowDialog(FindForm()) == DialogResult.OK) await SafeRefreshAsync();
    }

    private async Task EditSelectedAsync()
    {
        if (!CanWrite) { ShowWarning("Günlük rapor düzenleme yetkiniz bulunmamaktadır."); return; }
        if (SelectedReport is not { } report) { ShowWarning("Düzenlemek için bir günlük rapor seçiniz."); return; }
        using var form = new DailyReportEditForm(_reportService, _aiService, report.ProjectId, report);
        if (form.ShowDialog(FindForm()) == DialogResult.OK) await SafeRefreshAsync();
    }

    private async Task DeleteSelectedAsync()
    {
        if (!CanWrite) { ShowWarning("Günlük rapor silme yetkiniz bulunmamaktadır."); return; }
        if (SelectedReport is not { } report) { ShowWarning("Silmek için bir günlük rapor seçiniz."); return; }
        if (!ConfirmAction($"{report.ReportDate:dd.MM.yyyy} tarihli rapor silinsin mi?")) return;
        try { await _reportService.DeleteReportAsync(report.Id); await SafeRefreshAsync(); }
        catch (Exception ex) { HandleException(ex, "Günlük rapor silinirken hata oluştu."); }
    }

    private void PreviewFirstPhoto()
    {
        var photo = SelectedReport?.Photos.FirstOrDefault();
        string? path = photo == null ? null : Path.Combine(AppContext.BaseDirectory, photo.FilePath);
        if (path == null || !File.Exists(path)) { _preview.Image = null; return; }
        using var image = Image.FromFile(path);
        _preview.Image = new Bitmap(image);
    }

    private void ExportToExcel()
    {
        if (_view.RowCount == 0) { ShowInfo("Dışa aktarılacak günlük rapor bulunmuyor."); return; }
        using var dialog = new SaveFileDialog { Filter = "Excel dosyası (*.xlsx)|*.xlsx", FileName = "Gunluk_Raporlar.xlsx" };
        if (dialog.ShowDialog(this) == DialogResult.OK) _grid.ExportToXlsx(dialog.FileName);
    }
}
