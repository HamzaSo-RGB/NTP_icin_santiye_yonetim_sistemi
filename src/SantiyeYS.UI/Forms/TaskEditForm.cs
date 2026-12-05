using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Business.Services;
using SantiyeYS.UI.Helpers;

namespace SantiyeYS.UI.Forms;

/// <summary>
/// Şantiye görevi ekleme ve düzenleme formu.
/// LayoutControl ve DXValidationProvider ile arayüz doğrulaması yapar.
/// </summary>
public partial class TaskEditForm : XtraForm
{
    private readonly ITaskService _taskService;
    private readonly IEmployeeService _employeeService;
    private readonly int _projectId;
    private readonly TaskDto? _existingTask;
    private readonly int? _defaultParentId;
    private readonly IReadOnlyList<TaskDto> _projectTasks;

    public TaskEditForm(
        ITaskService taskService,
        IEmployeeService employeeService,
        int projectId,
        IReadOnlyList<TaskDto> projectTasks,
        TaskDto? existingTask = null,
        int? defaultParentId = null)
    {
        _taskService = taskService ?? throw new ArgumentNullException(nameof(taskService));
        _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));
        _projectId = projectId;
        _projectTasks = projectTasks ?? throw new ArgumentNullException(nameof(projectTasks));
        _existingTask = existingTask;
        _defaultParentId = defaultParentId;

        InitializeComponent();
        ConfigureValidationRules();
        ConfigureLookups();
        LoadTaskData();
        RegisterEvents();
    }

    private void ConfigureValidationRules()
    {
        var notEmptyRule = new ConditionValidationRule
        {
            ConditionOperator = ConditionOperator.IsNotBlank,
            ErrorText = "Bu alan boş bırakılamaz.",
            ErrorType = ErrorType.Critical
        };

        dxValidationProvider.SetValidationRule(txtTitle, notEmptyRule);
        dxValidationProvider.SetValidationRule(dtStartDate, notEmptyRule);
        dxValidationProvider.SetValidationRule(dtEndDate, notEmptyRule);
    }

    private void ConfigureLookups()
    {
        // Kendisi ve alt ağacı hariç üst görev adayları
        var excludedForParent = new HashSet<int>();
        if (_existingTask != null)
        {
            excludedForParent.Add(_existingTask.Id);
            CollectDescendants(_existingTask.Id, excludedForParent);
        }

        var parentItems = new List<LookupOption> { new(0, "(Yok - Ana Görev)") };
        parentItems.AddRange(_projectTasks
            .Where(t => !excludedForParent.Contains(t.Id))
            .Select(t => new LookupOption(t.Id, t.Title)));

        BindLookup(lueParent, parentItems, "Görev Adı");

        // Kendisi hariç öncül görev adayları
        var predItems = new List<LookupOption> { new(0, "(Yok)") };
        predItems.AddRange(_projectTasks
            .Where(t => _existingTask == null || t.Id != _existingTask.Id)
            .Select(t => new LookupOption(t.Id, t.Title)));

        BindLookup(luePredecessor, predItems, "Görev Adı");
    }

    private async Task LoadEmployeesAsync()
    {
        try
        {
            var employees = await _employeeService.GetAllEmployeesAsync();
            var items = new List<LookupOption> { new(0, "(Atanmadı)") };
            items.AddRange(employees.Select(e => new LookupOption(e.Id, $"{e.FullName} ({e.Title})")));
            BindLookup(lueEmployee, items, "Personel");
            lueEmployee.EditValue = _existingTask?.AssignedEmployeeId ?? 0;
        }
        catch (Exception ex)
        {
            ExceptionHandler.Handle(ex, "Personel listesi yüklenirken hata oluştu.");
        }
    }

    private static void BindLookup(LookUpEdit lookup, List<LookupOption> items, string columnCaption)
    {
        lookup.Properties.DataSource = items;
        lookup.Properties.DisplayMember = nameof(LookupOption.Name);
        lookup.Properties.ValueMember = nameof(LookupOption.Id);
        lookup.Properties.ShowHeader = false;
        lookup.Properties.Columns.Clear();
        lookup.Properties.Columns.Add(new LookUpColumnInfo(nameof(LookupOption.Name), columnCaption));
    }

    private void LoadTaskData()
    {
        if (_existingTask == null)
        {
            Text = _defaultParentId.HasValue ? "Yeni Alt Görev Ekle" : "Yeni Görev Ekle";
            dtStartDate.DateTime = DateTime.Today;
            dtEndDate.DateTime = DateTime.Today.AddDays(7);
            spinProgress.Value = 0;
            lueParent.EditValue = _defaultParentId ?? 0;
            luePredecessor.EditValue = 0;
            return;
        }

        Text = $"Görev Düzenle - {_existingTask.Title}";
        txtTitle.Text = _existingTask.Title;
        dtStartDate.DateTime = _existingTask.StartDate;
        dtEndDate.DateTime = _existingTask.EndDate;
        spinProgress.Value = _existingTask.ProgressPercentage;
        lueParent.EditValue = _existingTask.ParentId ?? 0;
        luePredecessor.EditValue = _existingTask.PredecessorId ?? 0;
        memoDescription.Text = _existingTask.Description ?? string.Empty;

        // Alt görevi olan görevin ilerlemesi ve tarihleri alt görevlerden türetilir
        if (_existingTask.HasChildren)
        {
            spinProgress.Properties.ReadOnly = true;
            lciProgress.Text = "İlerleme (%) (Otomatik)";
        }
    }

    private void RegisterEvents()
    {
        Load += async (_, _) => await LoadEmployeesAsync();
        btnSave.Click += async (_, _) => await SaveAsync();
        btnCancel.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };
    }

    private async Task SaveAsync()
    {
        if (!dxValidationProvider.Validate())
        {
            return;
        }

        btnSave.Enabled = false;
        Cursor = Cursors.WaitCursor;

        try
        {
            int? parentId = lueParent.EditValue is int pId && pId > 0 ? pId : null;
            int? predecessorId = luePredecessor.EditValue is int prId && prId > 0 ? prId : null;
            int? employeeId = lueEmployee.EditValue is int eId && eId > 0 ? eId : null;

            if (_existingTask != null)
            {
                await _taskService.UpdateTaskAsync(new UpdateTaskDto(
                    _existingTask.Id,
                    _projectId,
                    txtTitle.Text,
                    memoDescription.Text,
                    dtStartDate.DateTime,
                    dtEndDate.DateTime,
                    (int)spinProgress.Value,
                    employeeId,
                    parentId,
                    predecessorId));
            }
            else
            {
                await _taskService.CreateTaskAsync(new CreateTaskDto(
                    _projectId,
                    txtTitle.Text,
                    memoDescription.Text,
                    dtStartDate.DateTime,
                    dtEndDate.DateTime,
                    (int)spinProgress.Value,
                    employeeId,
                    parentId,
                    predecessorId));
            }

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (BusinessException ex)
        {
            XtraMessageBox.Show(ex.Message, "İş Kuralı Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            ExceptionHandler.Handle(ex, "Görev kaydedilirken hata oluştu.");
        }
        finally
        {
            Cursor = Cursors.Default;
            btnSave.Enabled = true;
        }
    }

    private void CollectDescendants(int parentId, HashSet<int> collected)
    {
        foreach (var child in _projectTasks.Where(t => t.ParentId == parentId))
        {
            if (collected.Add(child.Id))
            {
                CollectDescendants(child.Id, collected);
            }
        }
    }

    private sealed record LookupOption(int Id, string Name);
}
