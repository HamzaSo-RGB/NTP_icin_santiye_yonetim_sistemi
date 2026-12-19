namespace SantiyeYS.UI.Forms;

partial class MainRibbonForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        this.ribbonControl = new DevExpress.XtraBars.Ribbon.RibbonControl();
        this.skinDropDownButtonItem = new DevExpress.XtraBars.SkinDropDownButtonItem();
        this.skinPaletteDropDownButtonItem = new DevExpress.XtraBars.SkinPaletteDropDownButtonItem();
        this.barBtnRefresh = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnProjectList = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnNewProject = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnTasks = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnDailyReports = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnEmployees = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnAttendance = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnAdvances = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnPayrollSummary = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnSubcontractors = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnContracts = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnProgressPayments = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnMaterials = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnStockMovements = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnWarehouses = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnPurchaseRequests = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnPurchaseOrders = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnEquipments = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnEquipmentAssignments = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnEquipmentMaintenances = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnBudget = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnExpenses = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnIncidents = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnTrainings = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnPpe = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnInspections = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnAiAssistant = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnUsers = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnEditProject = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnDeleteProject = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnRefreshProjects = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnExportProjects = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnLogout = new DevExpress.XtraBars.BarButtonItem();
        this.barEditActiveProject = new DevExpress.XtraBars.BarEditItem();
        this.repoLookUpActiveProject = new DevExpress.XtraEditors.Repository.RepositoryItemLookUpEdit();
        this.barBtnNewTask = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnNewSubTask = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnEditTask = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnDeleteTask = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnRefreshTasks = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnToggleExpandTasks = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnZoomInTasks = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnZoomOutTasks = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnExportTasks = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnNewEmployee = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnEditEmployee = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnDeleteEmployee = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnRefreshEmployees = new DevExpress.XtraBars.BarButtonItem();
        this.barBtnExportEmployees = new DevExpress.XtraBars.BarButtonItem();
        this.documentManager = new DevExpress.XtraBars.Docking2010.DocumentManager();
        this.tabbedView = new DevExpress.XtraBars.Docking2010.Views.Tabbed.TabbedView();

        this.barStaticUser = new DevExpress.XtraBars.BarStaticItem();
        this.barStaticProject = new DevExpress.XtraBars.BarStaticItem();
        this.barStaticStatus = new DevExpress.XtraBars.BarStaticItem();

        // Ribbon Sayfaları
        this.pageHome = new DevExpress.XtraBars.Ribbon.RibbonPage();
        this.pageProjects = new DevExpress.XtraBars.Ribbon.RibbonPage();
        this.pageHR = new DevExpress.XtraBars.Ribbon.RibbonPage();
        this.pageSubcontractor = new DevExpress.XtraBars.Ribbon.RibbonPage();
        this.pageInventory = new DevExpress.XtraBars.Ribbon.RibbonPage();
        this.pageEquipment = new DevExpress.XtraBars.Ribbon.RibbonPage();
        this.pageSafetyQuality = new DevExpress.XtraBars.Ribbon.RibbonPage();
        this.pageFinance = new DevExpress.XtraBars.Ribbon.RibbonPage();
        this.pageSettings = new DevExpress.XtraBars.Ribbon.RibbonPage();

        // Gruplar
        this.groupQuickActions = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
        this.groupProjects = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
        this.groupTasks = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
        this.groupEmployees = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
        this.groupAttendance = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
        this.groupSubcontractors = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
        this.groupPayments = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
        this.groupMaterials = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
        this.groupStock = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
        this.groupEquipment = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
        this.groupSafety = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
        this.groupQuality = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
        this.groupFinance = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
        this.groupTheme = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
        this.groupSystem = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();

        this.ribbonStatusBar = new DevExpress.XtraBars.Ribbon.RibbonStatusBar();
        this.panelContent = new DevExpress.XtraEditors.PanelControl();

        ((System.ComponentModel.ISupportInitialize)(this.ribbonControl)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.panelContent)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.repoLookUpActiveProject)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.documentManager)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.tabbedView)).BeginInit();
        this.SuspendLayout();

        // ribbonControl
        this.ribbonControl.ExpandCollapseItem.Id = 0;
        this.ribbonControl.Items.AddRange(new DevExpress.XtraBars.BarItem[] {
            this.ribbonControl.ExpandCollapseItem,
            this.skinDropDownButtonItem,
            this.skinPaletteDropDownButtonItem,
            this.barBtnRefresh,
            this.barBtnProjectList,
            this.barBtnNewProject,
            this.barBtnTasks,
            this.barBtnDailyReports,
            this.barBtnEmployees,
            this.barBtnAttendance,
            this.barBtnAdvances,
            this.barBtnPayrollSummary,
            this.barBtnSubcontractors,
            this.barBtnContracts,
            this.barBtnProgressPayments,
            this.barBtnMaterials,
            this.barBtnStockMovements,
            this.barBtnWarehouses,
            this.barBtnPurchaseRequests,
            this.barBtnPurchaseOrders,
            this.barBtnEquipments,
            this.barBtnEquipmentAssignments,
            this.barBtnEquipmentMaintenances,
            this.barBtnBudget,
            this.barBtnExpenses,
            this.barBtnIncidents,
            this.barBtnTrainings,
            this.barBtnPpe,
            this.barBtnInspections,
            this.barBtnAiAssistant,
            this.barBtnUsers,
            this.barBtnEditProject,
            this.barBtnDeleteProject,
            this.barBtnRefreshProjects,
            this.barBtnExportProjects,
            this.barBtnLogout,
            this.barEditActiveProject,
            this.barBtnNewTask,
            this.barBtnNewSubTask,
            this.barBtnEditTask,
            this.barBtnDeleteTask,
            this.barBtnRefreshTasks,
            this.barBtnToggleExpandTasks,
            this.barBtnZoomInTasks,
            this.barBtnZoomOutTasks,
            this.barBtnExportTasks,
            this.barBtnNewEmployee,
            this.barBtnEditEmployee,
            this.barBtnDeleteEmployee,
            this.barBtnRefreshEmployees,
            this.barBtnExportEmployees,
            this.barStaticUser,
            this.barStaticProject,
            this.barStaticStatus
        });
        this.ribbonControl.MaxItemId = 55;
        this.ribbonControl.RepositoryItems.Add(this.repoLookUpActiveProject);
        this.ribbonControl.PageHeaderItemLinks.Add(this.barEditActiveProject);
        this.ribbonControl.PageHeaderItemLinks.Add(this.barBtnLogout);
        this.ribbonControl.Pages.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPage[] {
            this.pageHome,
            this.pageProjects,
            this.pageHR,
            this.pageSubcontractor,
            this.pageInventory,
            this.pageEquipment,
            this.pageSafetyQuality,
            this.pageFinance,
            this.pageSettings
        });
        this.ribbonControl.RibbonStyle = DevExpress.XtraBars.Ribbon.RibbonControlStyle.Office2019;
        this.ribbonControl.StatusBar = this.ribbonStatusBar;
        this.ribbonControl.Size = new System.Drawing.Size(1264, 158);

        // Bar Buton İsimleri ve Başlıkları
        this.barBtnRefresh.Caption = "Yenile";
        this.barBtnRefresh.Id = 1;

        this.barBtnProjectList.Caption = "Şantiye Listesi";
        this.barBtnProjectList.Id = 2;

        this.barBtnNewProject.Caption = "Yeni Şantiye Ekle";
        this.barBtnNewProject.Id = 3;

        this.barBtnTasks.Caption = "İş Programı (WBS)";
        this.barBtnTasks.Id = 4;

        this.barBtnDailyReports.Caption = "Günlük Şantiye Raporları";
        this.barBtnDailyReports.Id = 5;

        this.barBtnEmployees.Caption = "Personel Listesi";
        this.barBtnEmployees.Id = 6;

        this.barBtnAttendance.Caption = "Günlük Puantaj";
        this.barBtnAttendance.Id = 7;

        this.barBtnAdvances.Caption = "Avans Talepleri";
        this.barBtnAdvances.Id = 8;

        this.barBtnPayrollSummary.Caption = "Hakediş Özeti";
        this.barBtnPayrollSummary.Id = 48;

        this.barBtnSubcontractors.Caption = "Taşeron Firmalar";
        this.barBtnSubcontractors.Id = 9;

        this.barBtnContracts.Caption = "Taşeron Sözleşmeleri";
        this.barBtnContracts.Id = 10;

        this.barBtnProgressPayments.Caption = "Hakediş Yönetimi";
        this.barBtnProgressPayments.Id = 11;

        this.barBtnMaterials.Caption = "Malzeme Kataloğu";
        this.barBtnMaterials.Id = 12;

        this.barBtnStockMovements.Caption = "Stok Hareketleri";
        this.barBtnStockMovements.Id = 13;

        this.barBtnWarehouses.Caption = "Depolar";
        this.barBtnWarehouses.Id = 14;

        this.barBtnPurchaseRequests.Caption = "Satın Alma Talepleri";
        this.barBtnPurchaseRequests.Id = 15;

        this.barBtnPurchaseOrders.Caption = "Satın Alma Siparişleri";
        this.barBtnPurchaseOrders.Id = 16;

        this.barBtnEquipments.Caption = "İş Makineleri & Ekipman";
        this.barBtnEquipments.Id = 17;

        this.barBtnEquipmentAssignments.Caption = "Saha Zimmetleri";
        this.barBtnEquipmentAssignments.Id = 18;

        this.barBtnEquipmentMaintenances.Caption = "Bakım & Onarım Takibi";
        this.barBtnEquipmentMaintenances.Id = 19;

        this.barBtnBudget.Caption = "Proje Bütçe Kalemleri";
        this.barBtnBudget.Id = 20;

        this.barBtnExpenses.Caption = "Giderler & Masraflar";
        this.barBtnExpenses.Id = 21;

        this.barBtnIncidents.Caption = "İSG Olay & Kaza Bildirimi";
        this.barBtnIncidents.Id = 22;

        this.barBtnTrainings.Caption = "İSG Eğitimleri";
        this.barBtnTrainings.Id = 23;

        this.barBtnPpe.Caption = "KKD Zimmet Takibi";
        this.barBtnPpe.Id = 24;

        this.barBtnInspections.Caption = "Kalite Denetimi & Punch List";
        this.barBtnInspections.Id = 25;

        this.barBtnAiAssistant.Caption = "Yapay Zeka Şantiye Asistanı";
        this.barBtnAiAssistant.Id = 26;

        this.barBtnUsers.Caption = "Kullanıcı Yönetimi";
        this.barBtnUsers.Id = 27;

        this.barBtnEditProject.Caption = "Düzenle";
        this.barBtnEditProject.Id = 28;

        this.barBtnDeleteProject.Caption = "Sil";
        this.barBtnDeleteProject.Id = 29;

        this.barBtnRefreshProjects.Caption = "Yenile";
        this.barBtnRefreshProjects.Id = 30;

        this.barBtnExportProjects.Caption = "Excel'e Aktar";
        this.barBtnExportProjects.Id = 31;

        this.barBtnLogout.Caption = "Çıkış Yap";
        this.barBtnLogout.Id = 32;

        this.barEditActiveProject.Caption = "Aktif Şantiye:";
        this.barEditActiveProject.Edit = this.repoLookUpActiveProject;
        this.barEditActiveProject.EditWidth = 210;
        this.barEditActiveProject.Id = 33;

        this.barBtnNewTask.Caption = "Yeni Görev";
        this.barBtnNewTask.Id = 34;

        this.barBtnNewSubTask.Caption = "Alt Görev Ekle";
        this.barBtnNewSubTask.Id = 35;

        this.barBtnEditTask.Caption = "Düzenle";
        this.barBtnEditTask.Id = 36;

        this.barBtnDeleteTask.Caption = "Sil";
        this.barBtnDeleteTask.Id = 37;

        this.barBtnRefreshTasks.Caption = "Yenile";
        this.barBtnRefreshTasks.Id = 38;

        this.barBtnToggleExpandTasks.Caption = "Tümünü Aç/Kapat";
        this.barBtnToggleExpandTasks.Id = 39;

        this.barBtnZoomInTasks.Caption = "Yakınlaştır";
        this.barBtnZoomInTasks.Id = 40;

        this.barBtnZoomOutTasks.Caption = "Uzaklaştır";
        this.barBtnZoomOutTasks.Id = 41;

        this.barBtnExportTasks.Caption = "Excel'e Aktar";
        this.barBtnExportTasks.Id = 42;

        this.barBtnNewEmployee.Caption = "Ekle";
        this.barBtnNewEmployee.Id = 43;

        this.barBtnEditEmployee.Caption = "Düzenle";
        this.barBtnEditEmployee.Id = 44;

        this.barBtnDeleteEmployee.Caption = "Sil";
        this.barBtnDeleteEmployee.Id = 45;

        this.barBtnRefreshEmployees.Caption = "Yenile";
        this.barBtnRefreshEmployees.Id = 46;

        this.barBtnExportEmployees.Caption = "Excel'e Aktar";
        this.barBtnExportEmployees.Id = 47;

        this.repoLookUpActiveProject.NullText = "Tümü (Tüm Şantiyeler)";
        this.repoLookUpActiveProject.ShowHeader = false;

        this.barBtnNewProject.Caption = "Ekle";

        // Sayfa 1: Ana Sayfa
        this.pageHome.Groups.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPageGroup[] {
            this.groupQuickActions
        });
        this.pageHome.Text = "Ana Sayfa";

        this.groupQuickActions.ItemLinks.Add(this.barBtnRefresh);
        this.groupQuickActions.ItemLinks.Add(this.barBtnProjectList);
        this.groupQuickActions.ItemLinks.Add(this.barBtnDailyReports);
        this.groupQuickActions.ItemLinks.Add(this.barBtnAiAssistant);
        this.groupQuickActions.Text = "Hızlı İşlemler";

        // Sayfa 2: Şantiye & Proje
        this.pageProjects.Groups.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPageGroup[] {
            this.groupProjects,
            this.groupTasks
        });
        this.pageProjects.Text = "Şantiye & Projeler";

        this.groupProjects.ItemLinks.Add(this.barBtnProjectList);
        this.groupProjects.ItemLinks.Add(this.barBtnNewProject);
        this.groupProjects.ItemLinks.Add(this.barBtnEditProject);
        this.groupProjects.ItemLinks.Add(this.barBtnDeleteProject);
        this.groupProjects.ItemLinks.Add(this.barBtnRefreshProjects);
        this.groupProjects.ItemLinks.Add(this.barBtnExportProjects);
        this.groupProjects.Text = "Şantiyeler";

        this.groupTasks.ItemLinks.Add(this.barBtnTasks);
        this.groupTasks.ItemLinks.Add(this.barBtnNewTask);
        this.groupTasks.ItemLinks.Add(this.barBtnNewSubTask);
        this.groupTasks.ItemLinks.Add(this.barBtnEditTask);
        this.groupTasks.ItemLinks.Add(this.barBtnDeleteTask);
        this.groupTasks.ItemLinks.Add(this.barBtnRefreshTasks);
        this.groupTasks.ItemLinks.Add(this.barBtnToggleExpandTasks);
        this.groupTasks.ItemLinks.Add(this.barBtnZoomInTasks);
        this.groupTasks.ItemLinks.Add(this.barBtnZoomOutTasks);
        this.groupTasks.ItemLinks.Add(this.barBtnExportTasks);
        this.groupTasks.ItemLinks.Add(this.barBtnDailyReports);
        this.groupTasks.Text = "İş Programı & Raporlar";

        // Sayfa 3: İnsan Kaynakları & Puantaj
        this.pageHR.Groups.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPageGroup[] {
            this.groupEmployees,
            this.groupAttendance
        });
        this.pageHR.Text = "İnsan Kaynakları";

        this.groupEmployees.ItemLinks.Add(this.barBtnEmployees);
        this.groupEmployees.ItemLinks.Add(this.barBtnNewEmployee);
        this.groupEmployees.ItemLinks.Add(this.barBtnEditEmployee);
        this.groupEmployees.ItemLinks.Add(this.barBtnDeleteEmployee);
        this.groupEmployees.ItemLinks.Add(this.barBtnRefreshEmployees);
        this.groupEmployees.ItemLinks.Add(this.barBtnExportEmployees);
        this.groupEmployees.Text = "Personel";

        this.groupAttendance.ItemLinks.Add(this.barBtnAttendance);
        this.groupAttendance.ItemLinks.Add(this.barBtnAdvances);
        this.groupAttendance.ItemLinks.Add(this.barBtnPayrollSummary);
        this.groupAttendance.Text = "Puantaj, Avans & Hakediş";

        // Sayfa 4: Taşeron & Hakediş
        this.pageSubcontractor.Groups.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPageGroup[] {
            this.groupSubcontractors,
            this.groupPayments
        });
        this.pageSubcontractor.Text = "Taşeron & Hakediş";

        this.groupSubcontractors.ItemLinks.Add(this.barBtnSubcontractors);
        this.groupSubcontractors.ItemLinks.Add(this.barBtnContracts);
        this.groupSubcontractors.Text = "Taşeron Yönetimi";

        this.groupPayments.ItemLinks.Add(this.barBtnProgressPayments);
        this.groupPayments.Text = "Hakedişler";

        // Sayfa 5: Depo & Satın Alma
        this.pageInventory.Groups.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPageGroup[] {
            this.groupMaterials,
            this.groupStock
        });
        this.pageInventory.Text = "Depo & Satın Alma";

        this.groupMaterials.ItemLinks.Add(this.barBtnMaterials);
        this.groupMaterials.ItemLinks.Add(this.barBtnWarehouses);
        this.groupMaterials.ItemLinks.Add(this.barBtnStockMovements);
        this.groupMaterials.Text = "Stok & Depo";

        this.groupStock.ItemLinks.Add(this.barBtnPurchaseRequests);
        this.groupStock.ItemLinks.Add(this.barBtnPurchaseOrders);
        this.groupStock.Text = "Satın Alma";

        // Sayfa 6: Makine & Ekipman
        this.pageEquipment.Groups.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPageGroup[] {
            this.groupEquipment
        });
        this.pageEquipment.Text = "Makine & Ekipman";

        this.groupEquipment.ItemLinks.Add(this.barBtnEquipments);
        this.groupEquipment.ItemLinks.Add(this.barBtnEquipmentAssignments);
        this.groupEquipment.ItemLinks.Add(this.barBtnEquipmentMaintenances);
        this.groupEquipment.Text = "Ekipman Parkı";

        // Sayfa 7: İSG & Kalite
        this.pageSafetyQuality.Groups.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPageGroup[] {
            this.groupSafety,
            this.groupQuality
        });
        this.pageSafetyQuality.Text = "İSG & Kalite";

        this.groupSafety.ItemLinks.Add(this.barBtnIncidents);
        this.groupSafety.ItemLinks.Add(this.barBtnTrainings);
        this.groupSafety.ItemLinks.Add(this.barBtnPpe);
        this.groupSafety.Text = "İş Sağlığı ve Güvenliği";

        this.groupQuality.ItemLinks.Add(this.barBtnInspections);
        this.groupQuality.Text = "Kalite Kontrol";

        // Sayfa 8: Finans & Maliyet
        this.pageFinance.Groups.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPageGroup[] {
            this.groupFinance
        });
        this.pageFinance.Text = "Finans & Bütçe";

        this.groupFinance.ItemLinks.Add(this.barBtnBudget);
        this.groupFinance.ItemLinks.Add(this.barBtnExpenses);
        this.groupFinance.Text = "Maliyet Takibi";

        // Sayfa 9: Ayarlar & Temalar
        this.pageSettings.Groups.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPageGroup[] {
            this.groupTheme,
            this.groupSystem
        });
        this.pageSettings.Text = "Görünüm & Sistem";

        this.groupTheme.ItemLinks.Add(this.skinDropDownButtonItem);
        this.groupTheme.ItemLinks.Add(this.skinPaletteDropDownButtonItem);
        this.groupTheme.Text = "Tema ve Renk Paleti";

        this.groupSystem.ItemLinks.Add(this.barBtnUsers);
        this.groupSystem.Text = "Sistem";

        // RibbonStatusBar
        this.ribbonStatusBar.ItemLinks.Add(this.barStaticStatus);
        this.ribbonStatusBar.ItemLinks.Add(this.barStaticProject);
        this.ribbonStatusBar.ItemLinks.Add(this.barStaticUser);
        this.ribbonStatusBar.Location = new System.Drawing.Point(0, 725);
        this.ribbonStatusBar.Ribbon = this.ribbonControl;
        this.ribbonStatusBar.Size = new System.Drawing.Size(1264, 25);

        this.barStaticStatus.Caption = "Sistem Hazır (.NET 10 | DevExpress 26.1)";
        this.barStaticProject.Caption = "Aktif Şantiye: Tümü";
        this.barStaticUser.Caption = "Kullanıcı: Sistem Yöneticisi";

        // panelContent
        this.panelContent.Dock = System.Windows.Forms.DockStyle.Fill;
        this.panelContent.Location = new System.Drawing.Point(0, 158);
        this.panelContent.Size = new System.Drawing.Size(1264, 567);

        // documentManager & tabbedView
        this.documentManager.ContainerControl = this;
        this.documentManager.RibbonAndBarsMergeStyle = DevExpress.XtraBars.Docking2010.Views.RibbonAndBarsMergeStyle.Always;
        this.documentManager.View = this.tabbedView;
        this.documentManager.ViewCollection.AddRange(new DevExpress.XtraBars.Docking2010.Views.BaseView[] {
            this.tabbedView
        });

        // MainRibbonForm
        this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 16F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.ClientSize = new System.Drawing.Size(1264, 750);
        this.Controls.Add(this.ribbonStatusBar);
        this.Controls.Add(this.ribbonControl);
        this.Name = "MainRibbonForm";
        this.Ribbon = this.ribbonControl;
        this.StatusBar = this.ribbonStatusBar;
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
        this.Text = "Şantiye Yönetim Sistemi (SantiyeYS) - Ana Pencere";
        this.WindowState = System.Windows.Forms.FormWindowState.Maximized;

        ((System.ComponentModel.ISupportInitialize)(this.ribbonControl)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.panelContent)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.repoLookUpActiveProject)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.documentManager)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.tabbedView)).EndInit();
        this.ResumeLayout(false);
        this.PerformLayout();
    }

    private DevExpress.XtraBars.Ribbon.RibbonControl ribbonControl;
    private DevExpress.XtraBars.Ribbon.RibbonStatusBar ribbonStatusBar;
    private DevExpress.XtraEditors.PanelControl panelContent;

    private DevExpress.XtraBars.SkinDropDownButtonItem skinDropDownButtonItem;
    private DevExpress.XtraBars.SkinPaletteDropDownButtonItem skinPaletteDropDownButtonItem;

    private DevExpress.XtraBars.BarButtonItem barBtnRefresh;
    private DevExpress.XtraBars.BarButtonItem barBtnProjectList;
    private DevExpress.XtraBars.BarButtonItem barBtnNewProject;
    private DevExpress.XtraBars.BarButtonItem barBtnTasks;
    private DevExpress.XtraBars.BarButtonItem barBtnDailyReports;
    private DevExpress.XtraBars.BarButtonItem barBtnEmployees;
    private DevExpress.XtraBars.BarButtonItem barBtnAttendance;
    private DevExpress.XtraBars.BarButtonItem barBtnAdvances;
    private DevExpress.XtraBars.BarButtonItem barBtnPayrollSummary;
    private DevExpress.XtraBars.BarButtonItem barBtnSubcontractors;
    private DevExpress.XtraBars.BarButtonItem barBtnContracts;
    private DevExpress.XtraBars.BarButtonItem barBtnProgressPayments;
    private DevExpress.XtraBars.BarButtonItem barBtnMaterials;
    private DevExpress.XtraBars.BarButtonItem barBtnStockMovements;
    private DevExpress.XtraBars.BarButtonItem barBtnWarehouses;
    private DevExpress.XtraBars.BarButtonItem barBtnPurchaseRequests;
    private DevExpress.XtraBars.BarButtonItem barBtnPurchaseOrders;
    private DevExpress.XtraBars.BarButtonItem barBtnEquipments;
    private DevExpress.XtraBars.BarButtonItem barBtnEquipmentAssignments;
    private DevExpress.XtraBars.BarButtonItem barBtnEquipmentMaintenances;
    private DevExpress.XtraBars.BarButtonItem barBtnBudget;
    private DevExpress.XtraBars.BarButtonItem barBtnExpenses;
    private DevExpress.XtraBars.BarButtonItem barBtnIncidents;
    private DevExpress.XtraBars.BarButtonItem barBtnTrainings;
    private DevExpress.XtraBars.BarButtonItem barBtnPpe;
    private DevExpress.XtraBars.BarButtonItem barBtnInspections;
    private DevExpress.XtraBars.BarButtonItem barBtnAiAssistant;
    private DevExpress.XtraBars.BarButtonItem barBtnUsers;
    private DevExpress.XtraBars.BarButtonItem barBtnEditProject;
    private DevExpress.XtraBars.BarButtonItem barBtnDeleteProject;
    private DevExpress.XtraBars.BarButtonItem barBtnRefreshProjects;
    private DevExpress.XtraBars.BarButtonItem barBtnExportProjects;
    private DevExpress.XtraBars.BarButtonItem barBtnLogout;
    private DevExpress.XtraBars.BarEditItem barEditActiveProject;
    private DevExpress.XtraEditors.Repository.RepositoryItemLookUpEdit repoLookUpActiveProject;
    private DevExpress.XtraBars.BarButtonItem barBtnNewTask;
    private DevExpress.XtraBars.BarButtonItem barBtnNewSubTask;
    private DevExpress.XtraBars.BarButtonItem barBtnEditTask;
    private DevExpress.XtraBars.BarButtonItem barBtnDeleteTask;
    private DevExpress.XtraBars.BarButtonItem barBtnRefreshTasks;
    private DevExpress.XtraBars.BarButtonItem barBtnToggleExpandTasks;
    private DevExpress.XtraBars.BarButtonItem barBtnZoomInTasks;
    private DevExpress.XtraBars.BarButtonItem barBtnZoomOutTasks;
    private DevExpress.XtraBars.BarButtonItem barBtnExportTasks;
    private DevExpress.XtraBars.BarButtonItem barBtnNewEmployee;
    private DevExpress.XtraBars.BarButtonItem barBtnEditEmployee;
    private DevExpress.XtraBars.BarButtonItem barBtnDeleteEmployee;
    private DevExpress.XtraBars.BarButtonItem barBtnRefreshEmployees;
    private DevExpress.XtraBars.BarButtonItem barBtnExportEmployees;
    private DevExpress.XtraBars.Docking2010.DocumentManager documentManager;
    private DevExpress.XtraBars.Docking2010.Views.Tabbed.TabbedView tabbedView;

    private DevExpress.XtraBars.BarStaticItem barStaticUser;
    private DevExpress.XtraBars.BarStaticItem barStaticProject;
    private DevExpress.XtraBars.BarStaticItem barStaticStatus;

    private DevExpress.XtraBars.Ribbon.RibbonPage pageHome;
    private DevExpress.XtraBars.Ribbon.RibbonPage pageProjects;
    private DevExpress.XtraBars.Ribbon.RibbonPage pageHR;
    private DevExpress.XtraBars.Ribbon.RibbonPage pageSubcontractor;
    private DevExpress.XtraBars.Ribbon.RibbonPage pageInventory;
    private DevExpress.XtraBars.Ribbon.RibbonPage pageEquipment;
    private DevExpress.XtraBars.Ribbon.RibbonPage pageSafetyQuality;
    private DevExpress.XtraBars.Ribbon.RibbonPage pageFinance;
    private DevExpress.XtraBars.Ribbon.RibbonPage pageSettings;

    private DevExpress.XtraBars.Ribbon.RibbonPageGroup groupQuickActions;
    private DevExpress.XtraBars.Ribbon.RibbonPageGroup groupProjects;
    private DevExpress.XtraBars.Ribbon.RibbonPageGroup groupTasks;
    private DevExpress.XtraBars.Ribbon.RibbonPageGroup groupEmployees;
    private DevExpress.XtraBars.Ribbon.RibbonPageGroup groupAttendance;
    private DevExpress.XtraBars.Ribbon.RibbonPageGroup groupSubcontractors;
    private DevExpress.XtraBars.Ribbon.RibbonPageGroup groupPayments;
    private DevExpress.XtraBars.Ribbon.RibbonPageGroup groupMaterials;
    private DevExpress.XtraBars.Ribbon.RibbonPageGroup groupStock;
    private DevExpress.XtraBars.Ribbon.RibbonPageGroup groupEquipment;
    private DevExpress.XtraBars.Ribbon.RibbonPageGroup groupSafety;
    private DevExpress.XtraBars.Ribbon.RibbonPageGroup groupQuality;
    private DevExpress.XtraBars.Ribbon.RibbonPageGroup groupFinance;
    private DevExpress.XtraBars.Ribbon.RibbonPageGroup groupTheme;
    private DevExpress.XtraBars.Ribbon.RibbonPageGroup groupSystem;
}
