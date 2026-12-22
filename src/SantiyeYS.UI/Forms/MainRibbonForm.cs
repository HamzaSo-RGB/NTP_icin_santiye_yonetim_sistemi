using DevExpress.XtraBars.Docking2010.Views.Tabbed;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Microsoft.Extensions.DependencyInjection;
using SantiyeYS.Business.Services;
using SantiyeYS.Core.Enums;
using SantiyeYS.UI.Controls;
using SantiyeYS.UI.Helpers;

namespace SantiyeYS.UI.Forms;

/// <summary>
/// Şantiye Yönetim Sistemi ana RibbonForm penceresi.
/// Rol bazlı yetkilendirme, sekmeli modül yönetimi, aktif şantiye seçimi ve tema seçici içerir.
/// </summary>
public partial class MainRibbonForm : RibbonForm
{
    private readonly IProjectService _projectService;
    private readonly IEmployeeService _employeeService;
    private readonly IMaterialService _materialService;
    private readonly IAuthService _authService;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Kullanıcı çıkış yap butonuna basarak pencereyi kapattıysa true olur.
    /// </summary>
    public bool IsLogoutRequested { get; private set; }

    public MainRibbonForm(
        IProjectService projectService,
        IEmployeeService employeeService,
        IMaterialService materialService,
        IAuthService authService,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService,
        IServiceProvider serviceProvider)
    {
        _projectService = projectService ?? throw new ArgumentNullException(nameof(projectService));
        _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));
        _materialService = materialService ?? throw new ArgumentNullException(nameof(materialService));
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));

        InitializeComponent();
        ConfigureActiveProjectLookup();
        RegisterEventHandlers();
        ConfigureUnavailableModuleButtons();
    }

    private void ConfigureUnavailableModuleButtons()
    {
        var unavailableButtons = new DevExpress.XtraBars.BarButtonItem[]
        {
            barBtnEquipments,
            barBtnEquipmentAssignments,
            barBtnEquipmentMaintenances,
            barBtnBudget,
            barBtnExpenses,
            barBtnIncidents,
            barBtnTrainings,
            barBtnPpe,
            barBtnInspections,
            barBtnUsers
        };
        foreach (var button in unavailableButtons)
        {
            button.Caption = $"{button.Caption} (Yakında)";
            button.Enabled = false;
        }
    }

    private void ConfigureActiveProjectLookup()
    {
        repoLookUpActiveProject.DisplayMember = "Name";
        repoLookUpActiveProject.ValueMember = "Id";
        repoLookUpActiveProject.Columns.Clear();
        repoLookUpActiveProject.Columns.Add(new LookUpColumnInfo("Name", "Şantiye Adı"));
    }

    private void RegisterEventHandlers()
    {
        Load += MainRibbonForm_Load;

        barBtnRefresh.ItemClick += async (_, _) =>
        {
            await LoadDashboardAndProjectsAsync();
            await OpenDashboardModule().RefreshDataAsync();
        };

        // Proje / Şantiye modülü ve CRUD düğmeleri
        barBtnProjectList.ItemClick += (_, _) => OpenProjectModule();
        barBtnNewProject.ItemClick += async (_, _) =>
        {
            var ctrl = OpenProjectModule();
            await ctrl.AddProjectAsync();
        };
        barBtnEditProject.ItemClick += async (_, _) =>
        {
            var ctrl = OpenProjectModule();
            await ctrl.EditSelectedProjectAsync();
        };
        barBtnDeleteProject.ItemClick += async (_, _) =>
        {
            var ctrl = OpenProjectModule();
            await ctrl.DeleteSelectedProjectAsync();
        };
        barBtnRefreshProjects.ItemClick += async (_, _) =>
        {
            var ctrl = OpenProjectModule();
            await ctrl.RefreshDataAsync();
        };
        barBtnExportProjects.ItemClick += (_, _) =>
        {
            var ctrl = OpenProjectModule();
            ctrl.ExportToExcel();
        };

        // Diğer modül sekmeleri
        barBtnTasks.ItemClick += (_, _) => OpenTaskModule();
        barBtnNewTask.ItemClick += async (_, _) =>
        {
            var ctrl = OpenTaskModule();
            await ctrl.AddTaskAsync(asSubTask: false);
        };
        barBtnNewSubTask.ItemClick += async (_, _) =>
        {
            var ctrl = OpenTaskModule();
            await ctrl.AddTaskAsync(asSubTask: true);
        };
        barBtnEditTask.ItemClick += async (_, _) =>
        {
            var ctrl = OpenTaskModule();
            await ctrl.EditSelectedTaskAsync();
        };
        barBtnDeleteTask.ItemClick += async (_, _) =>
        {
            var ctrl = OpenTaskModule();
            await ctrl.DeleteSelectedTaskAsync();
        };
        barBtnRefreshTasks.ItemClick += async (_, _) =>
        {
            var ctrl = OpenTaskModule();
            await ctrl.RefreshDataAsync();
        };
        barBtnToggleExpandTasks.ItemClick += (_, _) =>
        {
            var ctrl = OpenTaskModule();
            ctrl.ToggleExpandCollapse();
        };
        barBtnZoomInTasks.ItemClick += (_, _) =>
        {
            var ctrl = OpenTaskModule();
            ctrl.ZoomIn();
        };
        barBtnZoomOutTasks.ItemClick += (_, _) =>
        {
            var ctrl = OpenTaskModule();
            ctrl.ZoomOut();
        };
        barBtnExportTasks.ItemClick += (_, _) =>
        {
            var ctrl = OpenTaskModule();
            ctrl.ExportToExcel();
        };
        barBtnDailyReports.ItemClick += (_, _) => OpenDailyReportModule();
        barBtnEmployees.ItemClick += (_, _) => OpenEmployeeModule();
        barBtnNewEmployee.ItemClick += async (_, _) =>
        {
            var ctrl = OpenEmployeeModule();
            await ctrl.AddEmployeeAsync();
        };
        barBtnEditEmployee.ItemClick += async (_, _) =>
        {
            var ctrl = OpenEmployeeModule();
            await ctrl.EditSelectedEmployeeAsync();
        };
        barBtnDeleteEmployee.ItemClick += async (_, _) =>
        {
            var ctrl = OpenEmployeeModule();
            await ctrl.DeleteSelectedEmployeeAsync();
        };
        barBtnRefreshEmployees.ItemClick += async (_, _) =>
        {
            var ctrl = OpenEmployeeModule();
            await ctrl.RefreshDataAsync();
        };
        barBtnExportEmployees.ItemClick += (_, _) =>
        {
            var ctrl = OpenEmployeeModule();
            ctrl.ExportToExcel();
        };
        barBtnAttendance.ItemClick += (_, _) => OpenAttendanceModule();
        barBtnAdvances.ItemClick += (_, _) => OpenAdvanceModule();
        barBtnPayrollSummary.ItemClick += (_, _) => OpenPayrollSummaryModule();
        barBtnSubcontractors.ItemClick += (_, _) => OpenSubcontractorModule();
        barBtnContracts.ItemClick += (_, _) => OpenContractModule();
        barBtnProgressPayments.ItemClick += (_, _) => OpenProgressPaymentModule();
        barBtnMaterials.ItemClick += (_, _) => OpenMaterialModule();
        barBtnStockMovements.ItemClick += (_, _) => OpenStockModule();
        barBtnWarehouses.ItemClick += (_, _) => OpenWarehouseModule();
        barBtnPurchaseRequests.ItemClick += (_, _) => OpenPurchaseRequestModule();
        barBtnPurchaseOrders.ItemClick += (_, _) => OpenPurchaseOrderModule();
        barBtnEquipments.ItemClick += (_, _) => OpenPlaceholderModule(AppModule.Equipment, "İş Makineleri & Ekipman", "Makine parkı ve saatlik maliyet bilgileri.");
        barBtnEquipmentAssignments.ItemClick += (_, _) => OpenPlaceholderModule(AppModule.Equipment, "Saha Zimmetleri", "Ekipmanların şantiye ve operatör atamaları.");
        barBtnEquipmentMaintenances.ItemClick += (_, _) => OpenPlaceholderModule(AppModule.Equipment, "Bakım & Onarım Takibi", "Periyodik bakım ve arıza kayıtları.");
        barBtnBudget.ItemClick += (_, _) => OpenPlaceholderModule(AppModule.Finance, "Proje Bütçe Kalemleri", "Planlanan bütçe ve maliyet merkezleri.");
        barBtnExpenses.ItemClick += (_, _) => OpenPlaceholderModule(AppModule.Finance, "Giderler & Masraflar", "Gerçekleşen şantiye harcamaları.");
        barBtnIncidents.ItemClick += (_, _) => OpenPlaceholderModule(AppModule.SafetyAndQuality, "İSG Olay & Kaza Bildirimi", "İş kazası ve ramak kala kayıtları.");
        barBtnTrainings.ItemClick += (_, _) => OpenPlaceholderModule(AppModule.SafetyAndQuality, "İSG Eğitimleri", "Saha çalışanları eğitim ve sertifika takibi.");
        barBtnPpe.ItemClick += (_, _) => OpenPlaceholderModule(AppModule.SafetyAndQuality, "KKD Zimmet Takibi", "Kişisel koruyucu donanım zimmetleri.");
        barBtnInspections.ItemClick += (_, _) => OpenPlaceholderModule(AppModule.SafetyAndQuality, "Kalite Denetimi & Punch List", "Saha kalite kontrol tutanakları ve eksik listesi.");
        barBtnAiAssistant.ItemClick += (_, _) => OpenAiAssistantModule();
        barBtnUsers.ItemClick += (_, _) => OpenPlaceholderModule(AppModule.SystemSettings, "Kullanıcı Yönetimi", "Sistem kullanıcıları ve rol tanımlamaları.");

        // Aktif şantiye seçimi
        barEditActiveProject.EditValueChanged += BarEditActiveProject_EditValueChanged;

        // Çıkış yap
        barBtnLogout.ItemClick += BarBtnLogout_ItemClick;
    }

    private async void MainRibbonForm_Load(object? sender, EventArgs e)
    {
        ApplyAuthorization();
        await LoadDashboardAndProjectsAsync();

        // Varsayılan olarak Şantiye Listesi sekmesini aç
        if (_sessionContext.CurrentRole.HasValue &&
            _authorizationService.HasModuleAccess(_sessionContext.CurrentRole.Value, AppModule.Projects))
        {
            OpenProjectModule();
        }
        if (_sessionContext.CurrentRole.HasValue &&
            _authorizationService.HasModuleAccess(_sessionContext.CurrentRole.Value, AppModule.Home))
        {
            OpenDashboardModule();
        }
    }

    private void ApplyAuthorization()
    {
        var user = _sessionContext.CurrentUser;
        if (user == null)
        {
            return;
        }

        barStaticUser.Caption = $"Kullanıcı: {user.FullName} ({user.RoleName})";
        var role = user.RoleType;

        pageHome.Visible = _authorizationService.HasModuleAccess(role, AppModule.Home);
        pageProjects.Visible = _authorizationService.HasModuleAccess(role, AppModule.Projects)
                               || _authorizationService.HasModuleAccess(role, AppModule.TasksAndReports);
        pageHR.Visible = _authorizationService.HasModuleAccess(role, AppModule.HumanResources);
        pageSubcontractor.Visible = _authorizationService.HasModuleAccess(role, AppModule.Subcontractors);
        pageInventory.Visible = _authorizationService.HasModuleAccess(role, AppModule.InventoryAndProcurement);
        pageEquipment.Visible = _authorizationService.HasModuleAccess(role, AppModule.Equipment);
        pageSafetyQuality.Visible = _authorizationService.HasModuleAccess(role, AppModule.SafetyAndQuality);
        pageFinance.Visible = _authorizationService.HasModuleAccess(role, AppModule.Finance);
        // Görünüm & Sistem sekmesi tema seçici nedeniyle herkese açık, ancak Kullanıcı Yönetimi sadece Admin'e açık
        barBtnUsers.Visibility = _authorizationService.HasModuleAccess(role, AppModule.SystemSettings)
            ? DevExpress.XtraBars.BarItemVisibility.Always
            : DevExpress.XtraBars.BarItemVisibility.Never;

        // Şantiye Şefi sadece Proje sekmesini görüyorsa altındaki İş Programı & Günlük Raporlar görünür, diğerleri gizlenir
        groupTasks.Visible = _authorizationService.HasModuleAccess(role, AppModule.TasksAndReports);
        barBtnDailyReports.Visibility = _authorizationService.HasModuleAccess(role, AppModule.TasksAndReports)
            ? DevExpress.XtraBars.BarItemVisibility.Always
            : DevExpress.XtraBars.BarItemVisibility.Never;
        barBtnAiAssistant.Visibility = _authorizationService.HasModuleAccess(role, AppModule.AiAssistant)
            ? DevExpress.XtraBars.BarItemVisibility.Always
            : DevExpress.XtraBars.BarItemVisibility.Never;

        // Proje CRUD yetkisi (Sadece Admin ve Proje Müdürü)
        bool canManageProjects = _authorizationService.CanManageProjects(role);
        barBtnNewProject.Enabled = canManageProjects;
        barBtnEditProject.Enabled = canManageProjects;
        barBtnDeleteProject.Enabled = canManageProjects;

        // Görev CRUD yetkisi (Admin, Proje Müdürü, Şantiye Şefi)
        bool canManageTasks = _authorizationService.CanManageTasks(role);
        barBtnNewTask.Enabled = canManageTasks;
        barBtnNewSubTask.Enabled = false;
        barBtnEditTask.Enabled = false;
        barBtnDeleteTask.Enabled = false;

        // Personel CRUD yetkisi (Admin ve Proje Müdürü)
        bool canManageEmployees = _authorizationService.CanManageEmployeesAndAdvances(role);
        barBtnNewEmployee.Enabled = canManageEmployees;
        barBtnEditEmployee.Enabled = false;
        barBtnDeleteEmployee.Enabled = false;
    }

    private async Task LoadDashboardAndProjectsAsync()
    {
        try
        {
            var projects = await _projectService.GetAllProjectsAsync();
            var employees = await _employeeService.GetAllEmployeesAsync();
            var materials = await _materialService.GetAllMaterialsAsync();

            var lookupList = new List<ActiveProjectLookupItem>
            {
                new(0, "Tümü (Tüm Şantiyeler)")
            };
            lookupList.AddRange(projects.Select(p => new ActiveProjectLookupItem(p.Id, $"{p.ProjectCode} - {p.Name}")));

            repoLookUpActiveProject.DataSource = lookupList;
            if (barEditActiveProject.EditValue == null)
            {
                barEditActiveProject.EditValue = 0;
            }

            barStaticStatus.Caption = $"Bağlantı Aktif | Şantiye: {projects.Count} | Personel: {employees.Count} | Malzeme: {materials.Count}";
        }
        catch (Exception ex)
        {
            barStaticStatus.Caption = "Veritabanı bağlantısı kurulamadı.";
            ExceptionHandler.Handle(ex, "Başlangıç verileri yüklenirken hata oluştu.");
        }
    }

    private void BarEditActiveProject_EditValueChanged(object? sender, EventArgs e)
    {
        int selectedId = barEditActiveProject.EditValue is int id ? id : 0;
        if (selectedId <= 0)
        {
            _sessionContext.SetActiveProject(null, "Tümü");
            barStaticProject.Caption = "Aktif Şantiye: Tümü";
            return;
        }

        if (repoLookUpActiveProject.DataSource is IEnumerable<ActiveProjectLookupItem> items)
        {
            var match = items.FirstOrDefault(x => x.Id == selectedId);
            if (match != null)
            {
                _sessionContext.SetActiveProject(match.Id, match.Name);
                barStaticProject.Caption = $"Aktif Şantiye: {match.Name}";
            }
        }
    }

    private ProjectListControl OpenProjectModule()
    {
        const string key = "Module_Projects";
        var existingDoc = tabbedView.Documents.FirstOrDefault(d => Equals(d.Tag, key));
        if (existingDoc != null)
        {
            tabbedView.Controller.Activate(existingDoc);
            return (ProjectListControl)existingDoc.Control;
        }

        var control = _serviceProvider.GetRequiredService<ProjectListControl>();
        control.ProjectsChanged += async (_, _) => await LoadDashboardAndProjectsAsync();

        var doc = tabbedView.AddDocument(control);
        doc.Caption = control.ModuleTitle;
        doc.Tag = key;
        tabbedView.Controller.Activate(doc);
        return control;
    }

    private TaskModuleControl OpenTaskModule()
    {
        const string key = "Module_Tasks";
        var existingDoc = tabbedView.Documents.FirstOrDefault(d => Equals(d.Tag, key));
        if (existingDoc != null)
        {
            tabbedView.Controller.Activate(existingDoc);
            var existingCtrl = (TaskModuleControl)existingDoc.Control;
            UpdateTaskActionButtons(existingCtrl);
            return existingCtrl;
        }

        var control = _serviceProvider.GetRequiredService<TaskModuleControl>();
        control.SelectedTaskChanged += (_, _) => UpdateTaskActionButtons(control);

        var doc = tabbedView.AddDocument(control);
        doc.Caption = control.ModuleTitle;
        doc.Tag = key;
        tabbedView.Controller.Activate(doc);
        UpdateTaskActionButtons(control);
        return control;
    }

    private void UpdateTaskActionButtons(TaskModuleControl? ctrl)
    {
        bool canManage = _sessionContext.CurrentRole.HasValue &&
                         _authorizationService.CanManageTasks(_sessionContext.CurrentRole.Value);
        bool hasSelection = ctrl?.SelectedTask != null;

        barBtnNewTask.Enabled = canManage;
        barBtnNewSubTask.Enabled = canManage && hasSelection;
        barBtnEditTask.Enabled = canManage && hasSelection;
        barBtnDeleteTask.Enabled = canManage && hasSelection;
    }

    private EmployeeListControl OpenEmployeeModule()
    {
        const string key = "Module_Employees";
        var existingDoc = tabbedView.Documents.FirstOrDefault(d => Equals(d.Tag, key));
        if (existingDoc != null)
        {
            tabbedView.Controller.Activate(existingDoc);
            var existingCtrl = (EmployeeListControl)existingDoc.Control;
            UpdateEmployeeActionButtons(existingCtrl);
            return existingCtrl;
        }

        var control = _serviceProvider.GetRequiredService<EmployeeListControl>();
        control.SelectedEmployeeChanged += (_, _) => UpdateEmployeeActionButtons(control);

        var doc = tabbedView.AddDocument(control);
        doc.Caption = control.ModuleTitle;
        doc.Tag = key;
        tabbedView.Controller.Activate(doc);
        UpdateEmployeeActionButtons(control);
        return control;
    }

    private void UpdateEmployeeActionButtons(EmployeeListControl? ctrl)
    {
        bool canManage = _sessionContext.CurrentRole.HasValue &&
                         _authorizationService.CanManageEmployeesAndAdvances(_sessionContext.CurrentRole.Value);
        bool hasSelection = ctrl?.SelectedEmployee != null;

        barBtnNewEmployee.Enabled = canManage;
        barBtnEditEmployee.Enabled = canManage && hasSelection;
        barBtnDeleteEmployee.Enabled = canManage && hasSelection;
    }

    private DashboardModuleControl OpenDashboardModule()
    {
        const string key = "Module_Dashboard";
        var existingDoc = tabbedView.Documents.FirstOrDefault(document => Equals(document.Tag, key));
        if (existingDoc != null)
        {
            tabbedView.Controller.Activate(existingDoc);
            return (DashboardModuleControl)existingDoc.Control;
        }

        var control = _serviceProvider.GetRequiredService<DashboardModuleControl>();
        var document = tabbedView.AddDocument(control);
        document.Caption = control.ModuleTitle;
        document.Tag = key;
        tabbedView.Controller.Activate(document);
        return control;
    }

    private DailyReportModuleControl OpenDailyReportModule()
    {
        const string key = "Module_DailyReports";
        var existingDoc = tabbedView.Documents.FirstOrDefault(document => Equals(document.Tag, key));
        if (existingDoc != null)
        {
            tabbedView.Controller.Activate(existingDoc);
            return (DailyReportModuleControl)existingDoc.Control;
        }

        var control = _serviceProvider.GetRequiredService<DailyReportModuleControl>();
        var document = tabbedView.AddDocument(control);
        document.Caption = control.ModuleTitle;
        document.Tag = key;
        tabbedView.Controller.Activate(document);
        return control;
    }

    private AiAssistantModuleControl OpenAiAssistantModule()
    {
        const string key = "Module_AiAssistant";
        var existingDoc = tabbedView.Documents.FirstOrDefault(document => Equals(document.Tag, key));
        if (existingDoc != null)
        {
            tabbedView.Controller.Activate(existingDoc);
            return (AiAssistantModuleControl)existingDoc.Control;
        }

        var control = _serviceProvider.GetRequiredService<AiAssistantModuleControl>();
        var document = tabbedView.AddDocument(control);
        document.Caption = control.ModuleTitle;
        document.Tag = key;
        tabbedView.Controller.Activate(document);
        return control;
    }

    private AttendanceModuleControl OpenAttendanceModule()
    {
        const string key = "Module_Attendance";
        var existingDoc = tabbedView.Documents.FirstOrDefault(document => Equals(document.Tag, key));
        if (existingDoc != null)
        {
            tabbedView.Controller.Activate(existingDoc);
            return (AttendanceModuleControl)existingDoc.Control;
        }

        var control = _serviceProvider.GetRequiredService<AttendanceModuleControl>();
        var document = tabbedView.AddDocument(control);
        document.Caption = control.ModuleTitle;
        document.Tag = key;
        tabbedView.Controller.Activate(document);
        return control;
    }

    private AdvanceControl OpenAdvanceModule()
    {
        const string key = "Module_Advances";
        var existingDoc = tabbedView.Documents.FirstOrDefault(document => Equals(document.Tag, key));
        if (existingDoc != null)
        {
            tabbedView.Controller.Activate(existingDoc);
            return (AdvanceControl)existingDoc.Control;
        }

        var control = _serviceProvider.GetRequiredService<AdvanceControl>();
        var document = tabbedView.AddDocument(control);
        document.Caption = control.ModuleTitle;
        document.Tag = key;
        tabbedView.Controller.Activate(document);
        return control;
    }

    private PayrollSummaryControl OpenPayrollSummaryModule()
    {
        const string key = "Module_PayrollSummary";
        var existingDoc = tabbedView.Documents.FirstOrDefault(document => Equals(document.Tag, key));
        if (existingDoc != null)
        {
            tabbedView.Controller.Activate(existingDoc);
            return (PayrollSummaryControl)existingDoc.Control;
        }

        var control = _serviceProvider.GetRequiredService<PayrollSummaryControl>();
        var document = tabbedView.AddDocument(control);
        document.Caption = control.ModuleTitle;
        document.Tag = key;
        tabbedView.Controller.Activate(document);
        return control;
    }

    private SubcontractorModuleControl OpenSubcontractorModule()
    {
        const string key = "Module_Subcontractors";
        var existingDoc = tabbedView.Documents.FirstOrDefault(document => Equals(document.Tag, key));
        if (existingDoc != null)
        {
            tabbedView.Controller.Activate(existingDoc);
            return (SubcontractorModuleControl)existingDoc.Control;
        }

        var control = _serviceProvider.GetRequiredService<SubcontractorModuleControl>();
        var document = tabbedView.AddDocument(control);
        document.Caption = control.ModuleTitle;
        document.Tag = key;
        tabbedView.Controller.Activate(document);
        return control;
    }

    private ContractModuleControl OpenContractModule()
    {
        const string key = "Module_Contracts";
        var existingDoc = tabbedView.Documents.FirstOrDefault(document => Equals(document.Tag, key));
        if (existingDoc != null)
        {
            tabbedView.Controller.Activate(existingDoc);
            return (ContractModuleControl)existingDoc.Control;
        }

        var control = _serviceProvider.GetRequiredService<ContractModuleControl>();
        var document = tabbedView.AddDocument(control);
        document.Caption = control.ModuleTitle;
        document.Tag = key;
        tabbedView.Controller.Activate(document);
        return control;
    }

    private ProgressPaymentModuleControl OpenProgressPaymentModule()
    {
        const string key = "Module_ProgressPayments";
        var existingDoc = tabbedView.Documents.FirstOrDefault(document => Equals(document.Tag, key));
        if (existingDoc != null)
        {
            tabbedView.Controller.Activate(existingDoc);
            return (ProgressPaymentModuleControl)existingDoc.Control;
        }

        var control = _serviceProvider.GetRequiredService<ProgressPaymentModuleControl>();
        var document = tabbedView.AddDocument(control);
        document.Caption = control.ModuleTitle;
        document.Tag = key;
        tabbedView.Controller.Activate(document);
        return control;
    }

    private MaterialModuleControl OpenMaterialModule()
    {
        const string key = "Module_Materials";
        var existingDoc = tabbedView.Documents.FirstOrDefault(document => Equals(document.Tag, key));
        if (existingDoc != null)
        {
            tabbedView.Controller.Activate(existingDoc);
            return (MaterialModuleControl)existingDoc.Control;
        }

        var control = _serviceProvider.GetRequiredService<MaterialModuleControl>();
        var document = tabbedView.AddDocument(control);
        document.Caption = control.ModuleTitle;
        document.Tag = key;
        tabbedView.Controller.Activate(document);
        return control;
    }

    private WarehouseModuleControl OpenWarehouseModule()
    {
        const string key = "Module_Warehouses";
        var existingDoc = tabbedView.Documents.FirstOrDefault(document => Equals(document.Tag, key));
        if (existingDoc != null)
        {
            tabbedView.Controller.Activate(existingDoc);
            return (WarehouseModuleControl)existingDoc.Control;
        }

        var control = _serviceProvider.GetRequiredService<WarehouseModuleControl>();
        var document = tabbedView.AddDocument(control);
        document.Caption = control.ModuleTitle;
        document.Tag = key;
        tabbedView.Controller.Activate(document);
        return control;
    }

    private StockModuleControl OpenStockModule()
    {
        const string key = "Module_Stock";
        var existingDoc = tabbedView.Documents.FirstOrDefault(document => Equals(document.Tag, key));
        if (existingDoc != null)
        {
            tabbedView.Controller.Activate(existingDoc);
            return (StockModuleControl)existingDoc.Control;
        }

        var control = _serviceProvider.GetRequiredService<StockModuleControl>();
        var document = tabbedView.AddDocument(control);
        document.Caption = control.ModuleTitle;
        document.Tag = key;
        tabbedView.Controller.Activate(document);
        return control;
    }

    private PurchaseRequestModuleControl OpenPurchaseRequestModule()
    {
        const string key = "Module_PurchaseRequests";
        var existingDoc = tabbedView.Documents.FirstOrDefault(document => Equals(document.Tag, key));
        if (existingDoc != null)
        {
            tabbedView.Controller.Activate(existingDoc);
            return (PurchaseRequestModuleControl)existingDoc.Control;
        }

        var control = _serviceProvider.GetRequiredService<PurchaseRequestModuleControl>();
        var document = tabbedView.AddDocument(control);
        document.Caption = control.ModuleTitle;
        document.Tag = key;
        tabbedView.Controller.Activate(document);
        return control;
    }

    private PurchaseOrderModuleControl OpenPurchaseOrderModule()
    {
        const string key = "Module_PurchaseOrders";
        var existingDoc = tabbedView.Documents.FirstOrDefault(document => Equals(document.Tag, key));
        if (existingDoc != null)
        {
            tabbedView.Controller.Activate(existingDoc);
            return (PurchaseOrderModuleControl)existingDoc.Control;
        }

        var control = _serviceProvider.GetRequiredService<PurchaseOrderModuleControl>();
        var document = tabbedView.AddDocument(control);
        document.Caption = control.ModuleTitle;
        document.Tag = key;
        tabbedView.Controller.Activate(document);
        return control;
    }

    private void OpenPlaceholderModule(AppModule module, string title, string description)
    {
        string key = $"Placeholder_{module}_{title}";
        var existingDoc = tabbedView.Documents.FirstOrDefault(d => Equals(d.Tag, key));
        if (existingDoc != null)
        {
            tabbedView.Controller.Activate(existingDoc);
            return;
        }

        var control = new ModulePlaceholderControl(module, title, description);
        var doc = tabbedView.AddDocument(control);
        doc.Caption = control.ModuleTitle;
        doc.Tag = key;
        tabbedView.Controller.Activate(doc);
    }

    private void BarBtnLogout_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
    {
        var result = XtraMessageBox.Show(
            "Oturumu kapatıp giriş ekranına dönmek istiyor musunuz?",
            "Çıkış Onayı",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (result != DialogResult.Yes)
        {
            return;
        }

        IsLogoutRequested = true;
        _authService.Logout();
        Close();
    }

    private sealed record ActiveProjectLookupItem(int Id, string Name);
}
