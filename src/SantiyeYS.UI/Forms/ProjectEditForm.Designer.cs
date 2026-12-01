using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;

namespace SantiyeYS.UI.Forms;

partial class ProjectEditForm
{
    private System.ComponentModel.IContainer components = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        this.components = new System.ComponentModel.Container();
        this.layoutControl = new LayoutControl();
        this.layoutControlGroup = new LayoutControlGroup();
        this.dxValidationProvider = new DXValidationProvider(this.components);

        this.txtName = new TextEdit();
        this.txtProjectCode = new TextEdit();
        this.txtCity = new TextEdit();
        this.memoAddress = new MemoEdit();
        this.dtStartDate = new DateEdit();
        this.dtEndDate = new DateEdit();
        this.spinBudget = new SpinEdit();
        this.lueStatus = new LookUpEdit();
        this.memoDescription = new MemoEdit();
        this.btnSave = new SimpleButton();
        this.btnCancel = new SimpleButton();

        this.lciName = new LayoutControlItem();
        this.lciProjectCode = new LayoutControlItem();
        this.lciCity = new LayoutControlItem();
        this.lciAddress = new LayoutControlItem();
        this.lciStartDate = new LayoutControlItem();
        this.lciEndDate = new LayoutControlItem();
        this.lciBudget = new LayoutControlItem();
        this.lciStatus = new LayoutControlItem();
        this.lciDescription = new LayoutControlItem();
        this.lciSave = new LayoutControlItem();
        this.lciCancel = new LayoutControlItem();

        ((System.ComponentModel.ISupportInitialize)(this.layoutControl)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutControlGroup)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.dxValidationProvider)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtName.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtProjectCode.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtCity.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.memoAddress.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.dtStartDate.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.dtEndDate.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.spinBudget.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lueStatus.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.memoDescription.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciName)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciProjectCode)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciCity)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciAddress)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciStartDate)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciEndDate)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciBudget)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciStatus)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciDescription)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciSave)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciCancel)).BeginInit();
        this.SuspendLayout();

        // Controls
        this.txtName.Properties.MaxLength = 150;
        this.txtProjectCode.Properties.MaxLength = 30;
        this.txtProjectCode.Properties.CharacterCasing = CharacterCasing.Upper;
        this.txtCity.Properties.MaxLength = 50;
        this.memoAddress.Properties.MaxLength = 300;
        this.memoDescription.Properties.MaxLength = 1000;

        this.dtStartDate.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
        this.dtStartDate.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        this.dtStartDate.Properties.EditFormat.FormatString = "dd.MM.yyyy";
        this.dtStartDate.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.DateTime;

        this.dtEndDate.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        this.dtEndDate.Properties.NullText = "Belirtilmedi";
        this.dtEndDate.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
        this.dtEndDate.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        this.dtEndDate.Properties.EditFormat.FormatString = "dd.MM.yyyy";
        this.dtEndDate.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.DateTime;

        this.spinBudget.Properties.DisplayFormat.FormatString = "N2";
        this.spinBudget.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        this.spinBudget.Properties.EditFormat.FormatString = "N2";
        this.spinBudget.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        this.spinBudget.Properties.MaxValue = 999999999999m;
        this.spinBudget.Properties.MinValue = 0m;

        this.lueStatus.Properties.NullText = "Durum seçiniz";

        this.btnSave.Text = "Kaydet";
        this.btnSave.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        this.btnSave.Appearance.Options.UseFont = true;
        this.btnCancel.Text = "İptal";

        // LayoutControl
        this.layoutControl.Dock = DockStyle.Fill;
        this.layoutControl.Root = this.layoutControlGroup;
        this.layoutControl.Controls.AddRange(new Control[]
        {
            this.txtName, this.txtProjectCode, this.txtCity, this.memoAddress,
            this.dtStartDate, this.dtEndDate, this.spinBudget, this.lueStatus,
            this.memoDescription, this.btnSave, this.btnCancel
        });

        this.layoutControlGroup.EnableIndentsWithoutBorders = DevExpress.Utils.DefaultBoolean.True;
        this.layoutControlGroup.GroupBordersVisible = false;
        this.layoutControlGroup.Padding = new DevExpress.XtraLayout.Utils.Padding(14, 14, 14, 14);

        this.lciName.Control = this.txtName;
        this.lciName.Text = "Şantiye / Proje Adı *";
        this.lciProjectCode.Control = this.txtProjectCode;
        this.lciProjectCode.Text = "Proje Kodu *";
        this.lciCity.Control = this.txtCity;
        this.lciCity.Text = "Şehir / İlçe";
        this.lciAddress.Control = this.memoAddress;
        this.lciAddress.Text = "Açık Adres";
        this.lciAddress.SizeConstraintsType = SizeConstraintsType.Custom;
        this.lciAddress.MinSize = new Size(100, 60);
        this.lciAddress.MaxSize = new Size(0, 70);

        this.lciStartDate.Control = this.dtStartDate;
        this.lciStartDate.Text = "Başlangıç Tarihi *";
        this.lciEndDate.Control = this.dtEndDate;
        this.lciEndDate.Text = "Bitiş Tarihi";
        this.lciBudget.Control = this.spinBudget;
        this.lciBudget.Text = "Bütçe (TL) *";
        this.lciStatus.Control = this.lueStatus;
        this.lciStatus.Text = "Proje Durumu *";
        this.lciDescription.Control = this.memoDescription;
        this.lciDescription.Text = "Açıklama";
        this.lciDescription.SizeConstraintsType = SizeConstraintsType.Custom;
        this.lciDescription.MinSize = new Size(100, 75);
        this.lciDescription.MaxSize = new Size(0, 90);

        this.lciSave.Control = this.btnSave;
        this.lciSave.TextVisible = false;
        this.lciCancel.Control = this.btnCancel;
        this.lciCancel.TextVisible = false;

        this.layoutControlGroup.AddItem(this.lciName);
        this.layoutControlGroup.AddItem(this.lciProjectCode);
        this.layoutControlGroup.AddItem(this.lciCity);
        this.layoutControlGroup.AddItem(this.lciAddress);
        this.layoutControlGroup.AddItem(this.lciStartDate);
        this.layoutControlGroup.AddItem(this.lciEndDate);
        this.layoutControlGroup.AddItem(this.lciBudget);
        this.layoutControlGroup.AddItem(this.lciStatus);
        this.layoutControlGroup.AddItem(this.lciDescription);

        var btnGroup = this.layoutControlGroup.AddGroup();
        btnGroup.GroupBordersVisible = false;
        btnGroup.LayoutMode = DevExpress.XtraLayout.Utils.LayoutMode.Table;
        btnGroup.OptionsTableLayoutGroup.ColumnDefinitions.Add(new ColumnDefinition { SizeType = SizeType.Percent, Width = 50 });
        btnGroup.OptionsTableLayoutGroup.ColumnDefinitions.Add(new ColumnDefinition { SizeType = SizeType.Percent, Width = 50 });
        btnGroup.OptionsTableLayoutGroup.RowDefinitions.Add(new RowDefinition { SizeType = SizeType.AutoSize });
        this.lciSave.OptionsTableLayoutItem.ColumnIndex = 0;
        this.lciCancel.OptionsTableLayoutItem.ColumnIndex = 1;
        btnGroup.Add(this.lciSave);
        btnGroup.Add(this.lciCancel);

        // DXValidationProvider
        this.dxValidationProvider.ValidationMode = ValidationMode.Manual;

        // Form
        this.AcceptButton = this.btnSave;
        this.CancelButton = this.btnCancel;
        this.ClientSize = new Size(560, 520);
        this.Controls.Add(this.layoutControl);
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "ProjectEditForm";
        this.StartPosition = FormStartPosition.CenterParent;
        this.Text = "Şantiye / Proje Kartı";

        ((System.ComponentModel.ISupportInitialize)(this.layoutControl)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutControlGroup)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.dxValidationProvider)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtName.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtProjectCode.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtCity.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.memoAddress.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.dtStartDate.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.dtEndDate.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.spinBudget.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lueStatus.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.memoDescription.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciName)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciProjectCode)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciCity)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciAddress)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciStartDate)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciEndDate)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciBudget)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciStatus)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciDescription)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciSave)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciCancel)).EndInit();
        this.ResumeLayout(false);
    }

    private LayoutControl layoutControl = null!;
    private LayoutControlGroup layoutControlGroup = null!;
    private DXValidationProvider dxValidationProvider = null!;
    private TextEdit txtName = null!;
    private TextEdit txtProjectCode = null!;
    private TextEdit txtCity = null!;
    private MemoEdit memoAddress = null!;
    private DateEdit dtStartDate = null!;
    private DateEdit dtEndDate = null!;
    private SpinEdit spinBudget = null!;
    private LookUpEdit lueStatus = null!;
    private MemoEdit memoDescription = null!;
    private SimpleButton btnSave = null!;
    private SimpleButton btnCancel = null!;
    private LayoutControlItem lciName = null!;
    private LayoutControlItem lciProjectCode = null!;
    private LayoutControlItem lciCity = null!;
    private LayoutControlItem lciAddress = null!;
    private LayoutControlItem lciStartDate = null!;
    private LayoutControlItem lciEndDate = null!;
    private LayoutControlItem lciBudget = null!;
    private LayoutControlItem lciStatus = null!;
    private LayoutControlItem lciDescription = null!;
    private LayoutControlItem lciSave = null!;
    private LayoutControlItem lciCancel = null!;
}
