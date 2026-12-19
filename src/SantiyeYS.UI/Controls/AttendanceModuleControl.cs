using System.Data;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Services;
using SantiyeYS.Core.Enums;

namespace SantiyeYS.UI.Controls;

/// <summary>
/// Aylık personel puantaj matrisini görüntüler ve yetkili kullanıcıların kayıtları düzenlemesini sağlar.
/// </summary>
public class AttendanceModuleControl : BaseModuleControl
{
    private readonly IAttendanceService _attendanceService;
    private readonly IProjectService _projectService;
    private readonly IPayrollService _payrollService;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;
    private readonly LookUpEdit _projectLookup = new();
    private readonly SpinEdit _yearSpin = new();
    private readonly SpinEdit _monthSpin = new();
    private readonly SpinEdit _daySpin = new();
    private readonly SimpleButton _fillDayButton = new() { Text = "Günü Toplu Doldur" };
    private readonly SimpleButton _exportButton = new() { Text = "Excel'e Aktar" };
    private readonly LabelControl _messageLabel = new();
    private readonly GridControl _gridControl = new();
    private readonly GridView _gridView;
    private readonly Dictionary<(int EmployeeId, int Day), AttendanceStatus> _cellStatuses = new();
    private IReadOnlyList<ProjectDto> _projects = Array.Empty<ProjectDto>();
    private bool _suppressProjectChanged;

    public AttendanceModuleControl(
        IAttendanceService attendanceService,
        IProjectService projectService,
        IPayrollService payrollService,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService)
    {
        _attendanceService = attendanceService ?? throw new ArgumentNullException(nameof(attendanceService));
        _projectService = projectService ?? throw new ArgumentNullException(nameof(projectService));
        _payrollService = payrollService ?? throw new ArgumentNullException(nameof(payrollService));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
        _gridView = new GridView(_gridControl);

        ModuleTitle = "Aylık Puantaj";
        ConfigureFilters();
        ConfigureGrid();

        var filterPanel = BuildFilterPanel();
        _gridControl.Dock = DockStyle.Fill;
        Controls.Add(_gridControl);
        Controls.Add(filterPanel);
        _gridControl.BringToFront();

        _projectLookup.EditValueChanged += async (_, _) =>
        {
            if (!_suppressProjectChanged)
            {
                await SafeRefreshAsync();
            }
        };
        _yearSpin.EditValueChanged += async (_, _) =>
        {
            UpdateDayLimit();
            await SafeRefreshAsync();
        };
        _monthSpin.EditValueChanged += async (_, _) =>
        {
            UpdateDayLimit();
            await SafeRefreshAsync();
        };
        _daySpin.EditValueChanged += (_, _) => _fillDayButton.Enabled = CanManageDate(SelectedDate());
        _fillDayButton.Click += async (_, _) => await FillDayAsync();
        _exportButton.Click += (_, _) => ExportToExcel();

        _sessionContext.ActiveProjectChanged += OnActiveProjectChanged;
        Disposed += (_, _) => _sessionContext.ActiveProjectChanged -= OnActiveProjectChanged;
        Load += async (_, _) => await SafeRefreshAsync();
    }

    public bool CanManageAttendance =>
        _sessionContext.CurrentRole.HasValue &&
        _authorizationService.CanManageAttendance(_sessionContext.CurrentRole.Value);

    private void ConfigureFilters()
    {
        _projectLookup.Properties.DisplayMember = nameof(ProjectOption.Name);
        _projectLookup.Properties.ValueMember = nameof(ProjectOption.Id);
        _projectLookup.Properties.ShowHeader = false;
        _projectLookup.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(nameof(ProjectOption.Name), "Şantiye"));
        _projectLookup.Properties.NullText = "Şantiye seçiniz";
        _projectLookup.Width = 250;

        ConfigureIntegerSpin(_yearSpin, 2020, 2100, DateTime.Today.Year, 80);
        ConfigureIntegerSpin(_monthSpin, 1, 12, DateTime.Today.Month, 60);
        ConfigureIntegerSpin(_daySpin, 1, DateTime.DaysInMonth(DateTime.Today.Year, DateTime.Today.Month), DateTime.Today.Day, 60);

        _fillDayButton.Width = 150;
        _fillDayButton.Enabled = CanManageDate(SelectedDate());
        _exportButton.Width = 120;
        _messageLabel.AutoSizeMode = LabelAutoSizeMode.None;
        _messageLabel.Width = 430;
    }

    private static void ConfigureIntegerSpin(SpinEdit spin, decimal minimum, decimal maximum, decimal value, int width)
    {
        spin.Properties.MinValue = minimum;
        spin.Properties.MaxValue = maximum;
        spin.Properties.IsFloatValue = false;
        spin.Properties.Mask.EditMask = "d";
        spin.Properties.Mask.UseMaskAsDisplayFormat = true;
        spin.Value = value;
        spin.Width = width;
    }

    private Control BuildFilterPanel()
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(8, 8, 8, 0),
            WrapContents = false,
            AutoScroll = true
        };

        panel.Controls.Add(new LabelControl { Text = "Şantiye:", Margin = new Padding(0, 6, 4, 0) });
        panel.Controls.Add(_projectLookup);
        panel.Controls.Add(new LabelControl { Text = "Yıl:", Margin = new Padding(12, 6, 4, 0) });
        panel.Controls.Add(_yearSpin);
        panel.Controls.Add(new LabelControl { Text = "Ay:", Margin = new Padding(12, 6, 4, 0) });
        panel.Controls.Add(_monthSpin);
        panel.Controls.Add(new LabelControl { Text = "Gün:", Margin = new Padding(12, 6, 4, 0) });
        panel.Controls.Add(_daySpin);
        panel.Controls.Add(_fillDayButton);
        panel.Controls.Add(_exportButton);
        panel.Controls.Add(_messageLabel);
        return panel;
    }

    private void ConfigureGrid()
    {
        _gridControl.MainView = _gridView;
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
        _gridView.RowCellStyle += GridView_RowCellStyle;
        _gridView.DoubleClick += async (_, _) => await EditFocusedDayAsync();
    }

    private void GridView_RowCellStyle(object? sender, RowCellStyleEventArgs e)
    {
        if (!TryGetDay(e.Column.FieldName, out int day) ||
            _gridView.GetRowCellValue(e.RowHandle, "EmployeeId") is not int employeeId ||
            !_cellStatuses.TryGetValue((employeeId, day), out var status))
        {
            return;
        }

        e.Appearance.Options.UseBackColor = true;
        e.Appearance.Options.UseForeColor = true;
        e.Appearance.Options.UseFont = true;
        e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);

        (e.Appearance.BackColor, e.Appearance.ForeColor) = status switch
        {
            AttendanceStatus.Geldi => (Color.FromArgb(230, 247, 236), Color.FromArgb(25, 135, 84)),
            AttendanceStatus.Gelmedi => (Color.FromArgb(253, 237, 237), Color.FromArgb(220, 53, 69)),
            AttendanceStatus.YarimGun => (Color.FromArgb(255, 237, 213), Color.FromArgb(194, 104, 0)),
            AttendanceStatus.HaftaTatili or AttendanceStatus.ResmiTatil => (Color.FromArgb(232, 234, 237), Color.FromArgb(90, 98, 104)),
            _ => (Color.FromArgb(255, 248, 214), Color.FromArgb(133, 100, 4))
        };
    }

    private async void OnActiveProjectChanged(object? sender, EventArgs e)
    {
        _suppressProjectChanged = true;
        _projectLookup.EditValue = _sessionContext.ActiveProjectId;
        _suppressProjectChanged = false;
        await SafeRefreshAsync();
    }

    public override async Task RefreshDataAsync()
    {
        if (_projects.Count == 0)
        {
            _projects = await _projectService.GetAllProjectsAsync();
            _projectLookup.Properties.DataSource = _projects
                .Select(project => new ProjectOption(project.Id, $"{project.ProjectCode} - {project.Name}"))
                .ToList();

            if (_sessionContext.ActiveProjectId.HasValue)
            {
                _suppressProjectChanged = true;
                _projectLookup.EditValue = _sessionContext.ActiveProjectId.Value;
                _suppressProjectChanged = false;
            }
        }

        if (_projectLookup.EditValue is not int projectId || projectId <= 0)
        {
            _gridControl.DataSource = null;
            _cellStatuses.Clear();
            _messageLabel.Text = "Puantajı görüntülemek için şantiye seçiniz.";
            _fillDayButton.Enabled = false;
            UpdateDayLimit();
            return;
        }

        int year = (int)_yearSpin.Value;
        int month = (int)_monthSpin.Value;
        var matrix = await _attendanceService.GetMonthlyMatrixAsync(projectId, year, month);
        var dailyPayroll = await _payrollService.CalculateMonthlyPayrollAsync(projectId, year, month);
        var payrollByEmployee = dailyPayroll.ToDictionary(row => row.EmployeeId);

        _cellStatuses.Clear();
        var table = new DataTable();
        table.Columns.Add("EmployeeId", typeof(int));
        table.Columns.Add("EmployeeName", typeof(string));
        table.Columns.Add("Title", typeof(string));
        for (int day = 1; day <= matrix.DaysInMonth; day++)
        {
            table.Columns.Add(DayField(day), typeof(string));
        }
        table.Columns.Add("WorkedDays", typeof(decimal));
        table.Columns.Add("OvertimeHours", typeof(decimal));

        foreach (var employee in matrix.Rows)
        {
            var payroll = payrollByEmployee.GetValueOrDefault(employee.EmployeeId);
            var row = table.NewRow();
            row["EmployeeId"] = employee.EmployeeId;
            row["EmployeeName"] = employee.EmployeeName;
            row["Title"] = employee.Title;
            row["WorkedDays"] = payroll?.WorkedDays ?? 0m;
            row["OvertimeHours"] = employee.TotalOvertimeHours;

            for (int day = 1; day <= matrix.DaysInMonth; day++)
            {
                if (employee.DailyStatuses.TryGetValue(day, out var status))
                {
                    _cellStatuses[(employee.EmployeeId, day)] = status;
                    row[DayField(day)] = GetStatusAbbreviation(status);
                }
                else if (IsWeekend(year, month, day))
                {
                    _cellStatuses[(employee.EmployeeId, day)] = AttendanceStatus.HaftaTatili;
                    row[DayField(day)] = GetStatusAbbreviation(AttendanceStatus.HaftaTatili);
                }
                else
                {
                    row[DayField(day)] = string.Empty;
                }
            }

            table.Rows.Add(row);
        }

        _gridView.Columns.Clear();
        AddTextColumn("EmployeeId", "Personel No", 80, isFixed: false).Visible = false;
        AddTextColumn("EmployeeName", "Personel", 180, isFixed: true);
        AddTextColumn("Title", "Unvan", 130, isFixed: true);
        for (int day = 1; day <= matrix.DaysInMonth; day++)
        {
            var date = new DateTime(year, month, day);
            AddTextColumn(DayField(day), $"{day:00}\n{GetDayName(date)}", 48, isFixed: false);
        }
        AddSummaryColumn("WorkedDays", "Toplam Gün", "N1");
        AddSummaryColumn("OvertimeHours", "Mesai (saat)", "N1");

        _gridControl.DataSource = table;
        _gridView.BestFitColumns();
        _gridView.Columns["EmployeeId"].Visible = false;
        UpdatePermissionState();
        UpdateDayLimit();
    }

    private GridColumn AddTextColumn(string fieldName, string caption, int width, bool isFixed)
    {
        var column = new GridColumn
        {
            FieldName = fieldName,
            Caption = caption,
            Width = width,
            Visible = true,
            Fixed = isFixed ? DevExpress.XtraGrid.Columns.FixedStyle.Left : DevExpress.XtraGrid.Columns.FixedStyle.None
        };
        _gridView.Columns.Add(column);
        return column;
    }

    private void AddSummaryColumn(string fieldName, string caption, string format)
    {
        var column = new GridColumn
        {
            FieldName = fieldName,
            Caption = caption,
            Width = 105,
            Visible = true,
            DisplayFormat = { FormatType = DevExpress.Utils.FormatType.Numeric, FormatString = format }
        };
        column.Summary.Add(DevExpress.Data.SummaryItemType.Sum, fieldName, $"{{0:{format}}}");
        _gridView.Columns.Add(column);
    }

    private async Task FillDayAsync()
    {
        if (_projectLookup.EditValue is not int projectId || projectId <= 0)
        {
            ShowWarning("Toplu puantaj girişi için önce şantiye seçiniz.");
            return;
        }

        int day = (int)_daySpin.Value;
        var date = new DateTime((int)_yearSpin.Value, (int)_monthSpin.Value, day);
        if (!CanManageDate(date))
        {
            ShowWarning("Seçilen tarih için puantaj girişi yetkiniz bulunmamaktadır.");
            return;
        }

        if (!ConfirmAction($"{date:dd.MM.yyyy} günü için eksik personel kayıtları 'Geldi' olarak doldurulacaktır. Devam edilsin mi?", "Toplu Puantaj Onayı"))
        {
            return;
        }

        try
        {
            int count = await _attendanceService.CreateDefaultDailyAttendanceAsync(projectId, date);
            await SafeRefreshAsync();
            ShowInfo($"{count} personel için puantaj kaydı oluşturuldu.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Günlük puantaj toplu doldurulurken hata oluştu.");
        }
    }

    private async Task EditFocusedDayAsync()
    {
        if (!TryGetDay(_gridView.FocusedColumn?.FieldName, out int day))
        {
            return;
        }

        if (_projectLookup.EditValue is not int projectId ||
            _gridView.GetFocusedRowCellValue("EmployeeId") is not int employeeId)
        {
            return;
        }

        int year = (int)_yearSpin.Value;
        int month = (int)_monthSpin.Value;
        var date = new DateTime(year, month, day);
        if (!CanManageDate(date))
        {
            ShowWarning("Seçilen tarih salt okunurdur veya bu tarih için puantaj giriş yetkiniz bulunmamaktadır.");
            return;
        }

        try
        {
            var existing = (await _attendanceService.GetDailyAttendanceAsync(projectId, date))
                .FirstOrDefault(record => record.EmployeeId == employeeId);
            var employeeName = Convert.ToString(_gridView.GetFocusedRowCellValue("EmployeeName")) ?? "Personel";
            using var dialog = new AttendanceEditDialog(
                employeeName,
                date,
                existing?.Status ?? AttendanceStatus.Geldi,
                existing?.OvertimeHours ?? 0m);

            if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return;
            }

            await _attendanceService.UpsertAttendanceAsync(new UpsertAttendanceDto(
                employeeId,
                projectId,
                date,
                dialog.SelectedStatus,
                dialog.OvertimeHours));
            await SafeRefreshAsync();
        }
        catch (Exception ex)
        {
            HandleException(ex, "Puantaj kaydı güncellenirken hata oluştu.");
        }
    }

    private void UpdatePermissionState()
    {
        _fillDayButton.Enabled = CanManageDate(SelectedDate());
        _messageLabel.Text = CanManageSelectedPeriod
            ? "Yetkili tarihlerde hücreye çift tıklayarak puantaj ve mesaiyi düzenleyebilirsiniz."
            : "Bu dönem salt okunur; puantaj düzenleme yetkiniz bulunmuyor.";
    }

    private bool CanManageSelectedPeriod
    {
        get
        {
            if (!CanManageAttendance)
            {
                return false;
            }

            var today = DateTime.Today;
            var selectedMonth = new DateTime((int)_yearSpin.Value, (int)_monthSpin.Value, 1);
            var currentMonth = new DateTime(today.Year, today.Month, 1);
            if (selectedMonth > currentMonth)
            {
                return false;
            }

            return selectedMonth == currentMonth || _sessionContext.CurrentRole is RoleType.Admin or RoleType.ProjeMuduru;
        }
    }

    private bool CanManageDate(DateTime date)
    {
        if (!CanManageAttendance || date.Date > DateTime.Today)
        {
            return false;
        }

        bool isPastMonth = date.Year < DateTime.Today.Year ||
                           (date.Year == DateTime.Today.Year && date.Month < DateTime.Today.Month);
        return !isPastMonth || _sessionContext.CurrentRole is RoleType.Admin or RoleType.ProjeMuduru;
    }

    private DateTime SelectedDate() => new((int)_yearSpin.Value, (int)_monthSpin.Value, (int)_daySpin.Value);

    private void UpdateDayLimit()
    {
        int days = DateTime.DaysInMonth((int)_yearSpin.Value, (int)_monthSpin.Value);
        _daySpin.Properties.MaxValue = days;
        if (_daySpin.Value > days)
        {
            _daySpin.Value = days;
        }
    }

    private void ExportToExcel()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Excel Dosyası Olarak Kaydet",
            Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
            FileName = $"Puantaj_{_yearSpin.Value}_{_monthSpin.Value:00}.xlsx"
        };

        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _gridView.ExportToXlsx(dialog.FileName);
            ShowInfo("Puantaj tablosu Excel dosyasına aktarıldı.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Puantaj Excel'e aktarılırken hata oluştu.");
        }
    }

    private static string DayField(int day) => $"Day_{day}";

    private static bool TryGetDay(string? fieldName, out int day)
    {
        day = 0;
        return fieldName?.StartsWith("Day_", StringComparison.Ordinal) == true &&
               int.TryParse(fieldName.AsSpan(4), out day);
    }

    private static bool IsWeekend(int year, int month, int day)
    {
        var dayOfWeek = new DateTime(year, month, day).DayOfWeek;
        return dayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
    }

    private static string GetDayName(DateTime date) => date.DayOfWeek switch
    {
        DayOfWeek.Monday => "Pzt",
        DayOfWeek.Tuesday => "Sal",
        DayOfWeek.Wednesday => "Çar",
        DayOfWeek.Thursday => "Per",
        DayOfWeek.Friday => "Cum",
        DayOfWeek.Saturday => "Cmt",
        _ => "Paz"
    };

    private static string GetStatusAbbreviation(AttendanceStatus status) => status switch
    {
        AttendanceStatus.Geldi => "G",
        AttendanceStatus.Gelmedi => "Y",
        AttendanceStatus.Mazeretli => "M",
        AttendanceStatus.YillikIzin => "Yİ",
        AttendanceStatus.Raporlu => "R",
        AttendanceStatus.HaftaTatili => "T",
        AttendanceStatus.YarimGun => "YG",
        AttendanceStatus.Izinli => "İZ",
        AttendanceStatus.ResmiTatil => "RT",
        _ => status.ToString()
    };

    private sealed record ProjectOption(int Id, string Name);

    private sealed class AttendanceEditDialog : XtraForm
    {
        private static readonly (AttendanceStatus Status, string Name)[] StatusOptions =
        {
            (AttendanceStatus.Geldi, "Geldi"),
            (AttendanceStatus.Gelmedi, "Gelmedi"),
            (AttendanceStatus.Mazeretli, "Mazeretli"),
            (AttendanceStatus.YillikIzin, "Yıllık İzin"),
            (AttendanceStatus.Raporlu, "Raporlu"),
            (AttendanceStatus.HaftaTatili, "Hafta Tatili"),
            (AttendanceStatus.YarimGun, "Yarım Gün"),
            (AttendanceStatus.Izinli, "İzinli"),
            (AttendanceStatus.ResmiTatil, "Resmi Tatil")
        };

        private readonly LookUpEdit _statusLookup = new();
        private readonly SpinEdit _overtimeSpin = new();

        public AttendanceEditDialog(string employeeName, DateTime date, AttendanceStatus status, decimal overtimeHours)
        {
            Text = "Puantaj Düzenle";
            ClientSize = new Size(420, 190);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;

            _statusLookup.Properties.DataSource = StatusOptions
                .Select(option => new StatusOption((int)option.Status, option.Name))
                .ToList();
            _statusLookup.Properties.DisplayMember = nameof(StatusOption.Name);
            _statusLookup.Properties.ValueMember = nameof(StatusOption.Id);
            _statusLookup.Properties.ShowHeader = false;
            _statusLookup.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(nameof(StatusOption.Name), "Durum"));
            _statusLookup.EditValue = (int)status;

            _overtimeSpin.Properties.MinValue = 0m;
            _overtimeSpin.Properties.MaxValue = 12m;
            _overtimeSpin.Properties.Increment = 0.5m;
            _overtimeSpin.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            _overtimeSpin.Properties.DisplayFormat.FormatString = "N1";
            _overtimeSpin.Value = overtimeHours;

            var layout = new DevExpress.XtraLayout.LayoutControl { Dock = DockStyle.Fill };
            layout.AddItem("Personel", new LabelControl { Text = employeeName });
            layout.AddItem("Tarih", new LabelControl { Text = date.ToString("dd.MM.yyyy") });
            layout.AddItem("Durum", _statusLookup);
            layout.AddItem("Fazla Mesai (saat)", _overtimeSpin);

            var saveButton = new SimpleButton { Text = "Kaydet", DialogResult = DialogResult.OK, Dock = DockStyle.Right, Width = 90 };
            var cancelButton = new SimpleButton { Text = "İptal", DialogResult = DialogResult.Cancel, Dock = DockStyle.Right, Width = 90 };
            var buttonPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 42 };
            buttonPanel.Controls.Add(cancelButton);
            buttonPanel.Controls.Add(saveButton);

            Controls.Add(layout);
            Controls.Add(buttonPanel);
            AcceptButton = saveButton;
            CancelButton = cancelButton;
        }

        public AttendanceStatus SelectedStatus => (AttendanceStatus)(int)_statusLookup.EditValue;
        public decimal OvertimeHours => _overtimeSpin.Value;

        private sealed record StatusOption(int Id, string Name);
    }
}
