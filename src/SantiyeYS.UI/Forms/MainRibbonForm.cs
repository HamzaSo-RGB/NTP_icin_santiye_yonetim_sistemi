using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using SantiyeYS.Business.Services;

namespace SantiyeYS.UI.Forms;

/// <summary>
/// Şantiye Yönetim Sistemi ana RibbonForm penceresi.
/// DevExpress Ribbon menü iskeleti, modül başlıkları ve tema seçici içerir.
/// </summary>
public partial class MainRibbonForm : RibbonForm
{
    private readonly IProjectService _projectService;
    private readonly IEmployeeService _employeeService;
    private readonly IMaterialService _materialService;

    public MainRibbonForm(
        IProjectService projectService,
        IEmployeeService employeeService,
        IMaterialService materialService)
    {
        _projectService = projectService ?? throw new ArgumentNullException(nameof(projectService));
        _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));
        _materialService = materialService ?? throw new ArgumentNullException(nameof(materialService));

        InitializeComponent();
        RegisterEventHandlers();
    }

    private void RegisterEventHandlers()
    {
        this.Load += MainRibbonForm_Load;
        this.barBtnRefresh.ItemClick += async (s, e) => await LoadDashboardSummary();
        this.barBtnProjectList.ItemClick += (s, e) => ShowInfo("Şantiye Projeleri modülü seçildi.");
        this.barBtnNewProject.ItemClick += (s, e) => ShowInfo("Yeni Şantiye Ekleme formu açılıyor...");
        this.barBtnTasks.ItemClick += (s, e) => ShowInfo("İş Programı (WBS & Görevler) modülü seçildi.");
        this.barBtnDailyReports.ItemClick += (s, e) => ShowInfo("Günlük Şantiye Raporları modülü seçildi.");
        this.barBtnEmployees.ItemClick += (s, e) => ShowInfo("Personel Yönetimi modülü seçildi.");
        this.barBtnAttendance.ItemClick += (s, e) => ShowInfo("Günlük Puantaj modülü seçildi.");
        this.barBtnAdvances.ItemClick += (s, e) => ShowInfo("Personel Avans Takibi modülü seçildi.");
        this.barBtnSubcontractors.ItemClick += (s, e) => ShowInfo("Taşeron Firmalar modülü seçildi.");
        this.barBtnContracts.ItemClick += (s, e) => ShowInfo("Sözleşmeler modülü seçildi.");
        this.barBtnProgressPayments.ItemClick += (s, e) => ShowInfo("Hakediş modülü seçildi.");
        this.barBtnMaterials.ItemClick += (s, e) => ShowInfo("Malzeme Kataloğu modülü seçildi.");
        this.barBtnStockMovements.ItemClick += (s, e) => ShowInfo("Stok Hareketleri modülü seçildi.");
        this.barBtnWarehouses.ItemClick += (s, e) => ShowInfo("Şantiye Depoları modülü seçildi.");
        this.barBtnPurchaseRequests.ItemClick += (s, e) => ShowInfo("Satın Alma Talepleri modülü seçildi.");
        this.barBtnPurchaseOrders.ItemClick += (s, e) => ShowInfo("Satın Alma Siparişleri modülü seçildi.");
        this.barBtnEquipments.ItemClick += (s, e) => ShowInfo("İş Makineleri ve Ekipman Parkı modülü seçildi.");
        this.barBtnBudget.ItemClick += (s, e) => ShowInfo("Proje Bütçe ve Maliyet Kalemleri modülü seçildi.");
        this.barBtnExpenses.ItemClick += (s, e) => ShowInfo("Gider ve Harcama modülü seçildi.");
        this.barBtnIncidents.ItemClick += (s, e) => ShowInfo("İSG Olay & Kaza Bildirim modülü seçildi.");
        this.barBtnTrainings.ItemClick += (s, e) => ShowInfo("İSG Eğitimleri modülü seçildi.");
        this.barBtnPpe.ItemClick += (s, e) => ShowInfo("KKD Zimmet modülü seçildi.");
        this.barBtnInspections.ItemClick += (s, e) => ShowInfo("Kalite Denetimleri & Punch List modülü seçildi.");
        this.barBtnAiAssistant.ItemClick += (s, e) => ShowInfo("Yapay Zeka Şantiye Asistanı modülü seçildi.");
    }

    private async void MainRibbonForm_Load(object? sender, EventArgs e)
    {
        await LoadDashboardSummary();
    }

    private async Task LoadDashboardSummary()
    {
        try
        {
            var projects = await _projectService.GetAllProjectsAsync();
            var employees = await _employeeService.GetAllEmployeesAsync();
            var materials = await _materialService.GetAllMaterialsAsync();

            this.barStaticStatus.Caption = $"Veritabanı Bağlantısı Aktif | Toplam Proje: {projects.Count} | Personel: {employees.Count} | Malzeme: {materials.Count}";
        }
        catch (Exception ex)
        {
            this.barStaticStatus.Caption = "Veritabanı bağlantı hatası veya yerel DB hazırlanıyor.";
            XtraMessageBox.Show(
                $"Veriler yüklenirken bir hata oluştu: {ex.Message}",
                "Bağlantı Bilgisi",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    private void ShowInfo(string message)
    {
        XtraMessageBox.Show(message, "Şantiye Yönetim Sistemi", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
