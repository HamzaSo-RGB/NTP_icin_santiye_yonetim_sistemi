using System.IO;
using DevExpress.XtraEditors;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Services;
using SantiyeYS.UI.Helpers;

namespace SantiyeYS.UI.Forms;

/// <summary>
/// Günlük şantiye raporunu düzenleme ve fotoğraf ekleme penceresi.
/// </summary>
public sealed class DailyReportEditForm : XtraForm
{
    private readonly IDailyReportService _dailyReportService;
    private readonly int _projectId;
    private readonly DailyReportDto? _report;
    private readonly DateEdit _date = new() { EditValue = DateTime.Today };
    private readonly TextEdit _weather = new();
    private readonly SpinEdit _temperature = new() { Properties = { MinValue = -50, MaxValue = 60, IsFloatValue = true, Increment = 0.5m } };
    private readonly SpinEdit _workers = new() { Properties = { MinValue = 0, MaxValue = 10000, IsFloatValue = false } };
    private readonly MemoEdit _work = new() { Height = 90 };
    private readonly MemoEdit _issues = new() { Height = 65 };
    private readonly MemoEdit _safety = new() { Height = 65 };
    private readonly ListBoxControl _photoList = new() { Height = 80 };
    private readonly PictureEdit _preview = new() { Height = 150, Properties = { SizeMode = DevExpress.XtraEditors.Controls.PictureSizeMode.Zoom } };
    private readonly List<string> _photoPaths = [];

    public DailyReportEditForm(IDailyReportService dailyReportService, int projectId, DailyReportDto? report = null)
    {
        _dailyReportService = dailyReportService ?? throw new ArgumentNullException(nameof(dailyReportService));
        _projectId = projectId;
        _report = report;
        Text = report == null ? "Günlük Rapor Ekle" : "Günlük Raporu Düzenle";
        Width = 760;
        Height = 760;
        StartPosition = FormStartPosition.CenterParent;
        BuildLayout();
        LoadReport();
    }

    private void BuildLayout()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 9, Padding = new Padding(12), AutoScroll = true };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddRow(layout, 0, "Rapor Tarihi", _date);
        AddRow(layout, 1, "Hava Durumu", _weather);
        AddRow(layout, 2, "Sıcaklık (°C)", _temperature);
        AddRow(layout, 3, "İşçi Sayısı", _workers);
        AddRow(layout, 4, "Yapılan İş", _work);
        AddRow(layout, 5, "Sorunlar", _issues);
        AddRow(layout, 6, "İSG Notları", _safety);

        var photoPanel = new PanelControl { Dock = DockStyle.Fill };
        var addPhoto = new SimpleButton { Text = "Fotoğraf Ekle", Dock = DockStyle.Top, Height = 34 };
        addPhoto.Click += (_, _) => SelectPhotos();
        _photoList.Dock = DockStyle.Top;
        _preview.Dock = DockStyle.Fill;
        photoPanel.Controls.Add(_preview);
        photoPanel.Controls.Add(_photoList);
        photoPanel.Controls.Add(addPhoto);
        AddRow(layout, 7, "Fotoğraflar", photoPanel);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var save = new SimpleButton { Text = "Kaydet", Width = 110 };
        var cancel = new SimpleButton { Text = "Vazgeç", Width = 110 };
        save.Click += async (_, _) => await SaveAsync();
        cancel.Click += (_, _) => DialogResult = DialogResult.Cancel;
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);
        AddRow(layout, 8, string.Empty, buttons);
        Controls.Add(layout);
        _photoList.SelectedIndexChanged += (_, _) => PreviewSelectedPhoto();
    }

    private static void AddRow(TableLayoutPanel layout, int row, string label, Control control)
    {
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new LabelControl { Text = label, Dock = DockStyle.Top, Padding = new Padding(0, 7, 0, 0) }, 0, row);
        control.Dock = DockStyle.Top;
        layout.Controls.Add(control, 1, row);
    }

    private void LoadReport()
    {
        if (_report == null) return;
        _date.EditValue = _report.ReportDate;
        _weather.Text = _report.WeatherCondition;
        _temperature.EditValue = _report.Temperature;
        _workers.EditValue = _report.TotalWorkersCount;
        _work.Text = _report.WorkDoneSummary;
        _issues.Text = _report.IssuesAndBlockers;
        _safety.Text = _report.SafetyNotes;
        foreach (var photo in _report.Photos)
            _photoList.Items.Add($"Mevcut: {photo.Caption ?? Path.GetFileName(photo.FilePath)}");
    }

    private void SelectPhotos()
    {
        using var dialog = new OpenFileDialog { Filter = "Fotoğraflar (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png", Multiselect = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        foreach (string path in dialog.FileNames)
        {
            if (_photoPaths.Contains(path, StringComparer.OrdinalIgnoreCase)) continue;
            _photoPaths.Add(path);
            _photoList.Items.Add(Path.GetFileName(path));
        }
        if (_photoList.ItemCount > 0) _photoList.SelectedIndex = _photoList.ItemCount - 1;
    }

    private void PreviewSelectedPhoto()
    {
        int index = _photoList.SelectedIndex;
        if (index < 0 || index >= _photoPaths.Count)
        {
            _preview.Image = null;
            return;
        }
        using var image = Image.FromFile(_photoPaths[index]);
        _preview.Image = new Bitmap(image);
    }

    private async Task SaveAsync()
    {
        try
        {
            DateTime reportDate = _date.DateTime.Date;
            if (_report == null)
            {
                await _dailyReportService.CreateReportAsync(new CreateDailyReportDto(
                    _projectId, reportDate, _weather.Text, _temperature.Value, decimal.ToInt32(_workers.Value),
                    _work.Text, _issues.Text, _safety.Text, _photoPaths));
            }
            else
            {
                await _dailyReportService.UpdateReportAsync(new UpdateDailyReportDto(
                    _report.Id, reportDate, _weather.Text, _temperature.Value, decimal.ToInt32(_workers.Value),
                    _work.Text, _issues.Text, _safety.Text, _photoPaths));
            }
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            ExceptionHandler.Handle(ex, "Günlük rapor kaydedilirken hata oluştu.");
        }
    }
}
