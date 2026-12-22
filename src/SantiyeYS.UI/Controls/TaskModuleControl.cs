using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGantt;
using DevExpress.XtraTreeList.Columns;
using SantiyeYS.AI;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Services;

namespace SantiyeYS.UI.Controls;

/// <summary>
/// Şantiye görevleri (WBS) ve Gantt zaman çizelgesi modül kontrolü.
/// </summary>
public class TaskModuleControl : BaseModuleControl
{
    private readonly ITaskService _taskService;
    private readonly IEmployeeService _employeeService;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;
    private readonly IAiService _aiService;

    private readonly GanttControl _ganttControl;
    private readonly SimpleButton _riskButton;
    private readonly LabelControl _lblNoProject;
    private readonly RepositoryItemSpinEdit _repoSpinProgress;
    private IReadOnlyList<TaskDto> _currentTasks = Array.Empty<TaskDto>();
    private bool _isAllExpanded = true;

    /// <summary>
    /// Seçili görev değiştiğinde tetiklenir.
    /// </summary>
    public event EventHandler? SelectedTaskChanged;

    public TaskModuleControl(
        ITaskService taskService,
        IEmployeeService employeeService,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService,
        IAiService aiService)
    {
        _taskService = taskService ?? throw new ArgumentNullException(nameof(taskService));
        _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
        _aiService = aiService ?? throw new ArgumentNullException(nameof(aiService));

        ModuleTitle = "İş Programı & Gantt Çizelgesi";

        _lblNoProject = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "Lütfen yukarıdaki 'Aktif Şantiye' seçicisinden bir şantiye seçiniz.",
            Visible = false
        };
        _lblNoProject.Appearance.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        _lblNoProject.Appearance.ForeColor = Color.DimGray;
        _lblNoProject.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        _lblNoProject.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        _lblNoProject.Appearance.Options.UseFont = true;
        _lblNoProject.Appearance.Options.UseForeColor = true;
        _lblNoProject.Appearance.Options.UseTextOptions = true;

        _repoSpinProgress = new RepositoryItemSpinEdit
        {
            MinValue = 0,
            MaxValue = 100,
            IsFloatValue = false
        };

        _ganttControl = new GanttControl { Dock = DockStyle.Fill };
        _riskButton = new SimpleButton { Text = "AI ile gecikme riskini yorumla", Dock = DockStyle.Top, Height = 34 };
        _riskButton.Click += async (_, _) => await AnalyzeSelectedTaskRiskAsync();
        ConfigureGanttControl();

        Controls.Add(_lblNoProject);
        Controls.Add(_ganttControl);
        Controls.Add(_riskButton);
        _riskButton.BringToFront();

        _sessionContext.ActiveProjectChanged += OnActiveProjectChanged;
        Disposed += (_, _) => _sessionContext.ActiveProjectChanged -= OnActiveProjectChanged;
        Load += async (_, _) => await SafeRefreshAsync();
    }

    public bool CanManageCurrentTasks =>
        _sessionContext.CurrentRole.HasValue &&
        _authorizationService.CanManageTasks(_sessionContext.CurrentRole.Value);

    public TaskDto? SelectedTask => _ganttControl.GetFocusedRow() as TaskDto;

    private async Task AnalyzeSelectedTaskRiskAsync()
    {
        if (SelectedTask is not { } task)
        {
            ShowWarning("Risk yorumu için önce bir görev seçiniz.");
            return;
        }
        try
        {
            string risk = await _aiService.AnalyzeTaskRiskAsync(task.Title, task.StartDate, task.EndDate, task.ProgressPercentage);
            ShowInfo(risk, "Görev Gecikme Riski");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Görev risk yorumu alınırken hata oluştu.");
        }
    }

    private void ConfigureGanttControl()
    {
        _ganttControl.TreeListMappings.KeyFieldName = nameof(TaskDto.Id);
        _ganttControl.TreeListMappings.ParentFieldName = nameof(TaskDto.ParentId);

        _ganttControl.ChartMappings.TextFieldName = nameof(TaskDto.Title);
        _ganttControl.ChartMappings.StartDateFieldName = nameof(TaskDto.StartDate);
        _ganttControl.ChartMappings.FinishDateFieldName = nameof(TaskDto.EndDate);
        _ganttControl.ChartMappings.ProgressFieldName = nameof(TaskDto.ProgressPercentage);
        _ganttControl.ChartMappings.PredecessorsFieldName = nameof(TaskDto.PredecessorId);

        _ganttControl.OptionsBehavior.ReadOnly = false;
        _ganttControl.OptionsBehavior.Editable = true;
        _ganttControl.RepositoryItems.Add(_repoSpinProgress);

        _ganttControl.Columns.AddRange(new[]
        {
            new TreeListColumn { FieldName = nameof(TaskDto.Title), Caption = "Görev Adı", Width = 220, VisibleIndex = 0, OptionsColumn = { AllowEdit = false } },
            new TreeListColumn
            {
                FieldName = nameof(TaskDto.StartDate),
                Caption = "Başlangıç",
                Width = 90,
                VisibleIndex = 1,
                OptionsColumn = { AllowEdit = false },
                Format = { FormatType = DevExpress.Utils.FormatType.DateTime, FormatString = "dd.MM.yyyy" }
            },
            new TreeListColumn
            {
                FieldName = nameof(TaskDto.EndDate),
                Caption = "Bitiş",
                Width = 90,
                VisibleIndex = 2,
                OptionsColumn = { AllowEdit = false },
                Format = { FormatType = DevExpress.Utils.FormatType.DateTime, FormatString = "dd.MM.yyyy" }
            },
            new TreeListColumn { FieldName = nameof(TaskDto.DurationDays), Caption = "Süre (Gün)", Width = 75, VisibleIndex = 3, OptionsColumn = { AllowEdit = false } },
            new TreeListColumn
            {
                FieldName = nameof(TaskDto.ProgressPercentage),
                Caption = "İlerleme (%)",
                Width = 85,
                VisibleIndex = 4,
                ColumnEdit = _repoSpinProgress
            },
            new TreeListColumn { FieldName = nameof(TaskDto.ComputedStatus), Caption = "Durum", Width = 95, VisibleIndex = 5, OptionsColumn = { AllowEdit = false } },
            new TreeListColumn { FieldName = nameof(TaskDto.DelayDays), Caption = "Gecikme", Width = 70, VisibleIndex = 6, OptionsColumn = { AllowEdit = false } },
            new TreeListColumn { FieldName = nameof(TaskDto.AssignedEmployeeName), Caption = "Sorumlu", Width = 130, VisibleIndex = 7, OptionsColumn = { AllowEdit = false } }
        });

        _ganttControl.FocusedNodeChanged += (_, _) => SelectedTaskChanged?.Invoke(this, EventArgs.Empty);

        _ganttControl.ShowingEditor += (s, e) =>
        {
            if (!CanManageCurrentTasks || _ganttControl.FocusedColumn?.FieldName != nameof(TaskDto.ProgressPercentage))
            {
                e.Cancel = true;
                return;
            }

            if (SelectedTask is { HasChildren: true })
            {
                e.Cancel = true;
            }
        };

        _ganttControl.CellValueChanged += async (s, e) =>
        {
            if (e.Column?.FieldName != nameof(TaskDto.ProgressPercentage))
                return;

            if (_ganttControl.GetRow(e.Node.Id) is not TaskDto task)
                return;

            try
            {
                int newProgress = Convert.ToInt32(e.Value);
                await _taskService.UpdateTaskAsync(new UpdateTaskDto(
                    task.Id,
                    task.ProjectId,
                    task.Title,
                    task.Description,
                    task.StartDate,
                    task.EndDate,
                    newProgress,
                    task.AssignedEmployeeId,
                    task.ParentId,
                    task.PredecessorId));

                await SafeRefreshAsync();
            }
            catch (Exception ex)
            {
                HandleException(ex, "İlerleme güncellenirken hata oluştu.");
                await SafeRefreshAsync();
            }
        };

        _ganttControl.NodeCellStyle += (s, e) =>
        {
            if (e.Column?.FieldName != nameof(TaskDto.ComputedStatus))
                return;

            if (_ganttControl.GetRow(e.Node.Id) is not TaskDto task)
                return;

            if (task.ComputedStatus == "Gecikmiş")
            {
                e.Appearance.BackColor = Color.FromArgb(253, 237, 237);
                e.Appearance.ForeColor = Color.FromArgb(220, 53, 69);
                e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
                e.Appearance.Options.UseBackColor = true;
                e.Appearance.Options.UseForeColor = true;
                e.Appearance.Options.UseFont = true;
            }
            else if (task.ComputedStatus == "Tamamlandı")
            {
                e.Appearance.BackColor = Color.FromArgb(230, 247, 236);
                e.Appearance.ForeColor = Color.FromArgb(25, 135, 84);
                e.Appearance.Options.UseBackColor = true;
                e.Appearance.Options.UseForeColor = true;
            }
        };

        _ganttControl.CustomDrawTask += (s, e) =>
        {
            if (e.Node == null) return;
            if (_ganttControl.GetRow(e.Node.Id) is TaskDto task && task.ComputedStatus == "Gecikmiş")
            {
                e.Appearance.BackColor = Color.FromArgb(220, 53, 69);
                e.Appearance.ProgressColor = Color.FromArgb(165, 29, 42);
            }
        };

        _ganttControl.DoubleClick += async (_, _) =>
        {
            if (CanManageCurrentTasks && SelectedTask != null)
            {
                await EditSelectedTaskAsync();
            }
        };
    }

    private async void OnActiveProjectChanged(object? sender, EventArgs e)
    {
        await SafeRefreshAsync();
    }

    public override async Task RefreshDataAsync()
    {
        if (!_sessionContext.ActiveProjectId.HasValue || _sessionContext.ActiveProjectId.Value <= 0)
        {
            _currentTasks = Array.Empty<TaskDto>();
            _ganttControl.DataSource = null;
            _ganttControl.Visible = false;
            _riskButton.Enabled = false;
            _lblNoProject.Visible = true;
            SelectedTaskChanged?.Invoke(this, EventArgs.Empty);
            return;
        }

        _lblNoProject.Visible = false;
        _ganttControl.Visible = true;
        _riskButton.Enabled = true;

        _currentTasks = await _taskService.GetTasksByProjectAsync(_sessionContext.ActiveProjectId.Value);
        _ganttControl.DataSource = _currentTasks;
        _ganttControl.ExpandAll();
        _isAllExpanded = true;
        SelectedTaskChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task AddTaskAsync(bool asSubTask = false)
    {
        if (!CanManageCurrentTasks)
        {
            ShowWarning("Görev ekleme yetkiniz bulunmamaktadır.");
            return;
        }

        if (!_sessionContext.ActiveProjectId.HasValue || _sessionContext.ActiveProjectId.Value <= 0)
        {
            ShowWarning("Görev eklemek için lütfen önce 'Aktif Şantiye' seçiniz.");
            return;
        }

        int? parentId = asSubTask ? SelectedTask?.Id : null;
        if (asSubTask && !parentId.HasValue)
        {
            ShowWarning("Alt görev eklemek için lütfen önce bir üst görev seçiniz.");
            return;
        }

        using var form = new Forms.TaskEditForm(
            _taskService,
            _employeeService,
            _sessionContext.ActiveProjectId.Value,
            _currentTasks,
            existingTask: null,
            defaultParentId: parentId);

        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await SafeRefreshAsync();
            ShowInfo("Görev başarıyla oluşturuldu.");
        }
    }

    public async Task EditSelectedTaskAsync()
    {
        if (!CanManageCurrentTasks)
        {
            ShowWarning("Görev düzenleme yetkiniz bulunmamaktadır.");
            return;
        }

        var selected = SelectedTask;
        if (selected == null)
        {
            ShowWarning("Lütfen düzenlemek istediğiniz görevi seçiniz.");
            return;
        }

        using var form = new Forms.TaskEditForm(
            _taskService,
            _employeeService,
            selected.ProjectId,
            _currentTasks,
            existingTask: selected);

        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await SafeRefreshAsync();
            ShowInfo("Görev başarıyla güncellendi.");
        }
    }

    public async Task DeleteSelectedTaskAsync()
    {
        if (!CanManageCurrentTasks)
        {
            ShowWarning("Görev silme yetkiniz bulunmamaktadır.");
            return;
        }

        var selected = SelectedTask;
        if (selected == null)
        {
            ShowWarning("Lütfen silmek istediğiniz görevi seçiniz.");
            return;
        }

        string msg = selected.HasChildren
            ? $"'{selected.Title}' görevinin alt görevleri bulunmaktadır. Üst görevle birlikte tüm alt görevler de silinecektir.\n\nDevam etmek istiyor musunuz?"
            : $"'{selected.Title}' görevini silmek istediğinize emin misiniz?";

        if (!ConfirmAction(msg, "Görev Silme Onayı"))
        {
            return;
        }

        try
        {
            await _taskService.DeleteTaskAsync(selected.Id);
            await SafeRefreshAsync();
            ShowInfo("Görev başarıyla silindi.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Görev silinirken hata oluştu.");
        }
    }

    public void ToggleExpandCollapse()
    {
        if (_isAllExpanded)
        {
            _ganttControl.CollapseAll();
            _isAllExpanded = false;
        }
        else
        {
            _ganttControl.ExpandAll();
            _isAllExpanded = true;
        }
    }

    public void ZoomIn()
    {
        _ganttControl.ZoomIn();
    }

    public void ZoomOut()
    {
        _ganttControl.ZoomOut();
    }

    public void ExportToExcel()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Excel Dosyası Olarak Kaydet",
            Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
            FileName = $"Gorev_Listesi_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
        };

        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _ganttControl.ExportToXlsx(dialog.FileName);
            ShowInfo("Görev listesi Excel dosyasına başarıyla aktarıldı.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Excel dışa aktarma sırasında hata oluştu.");
        }
    }
}
