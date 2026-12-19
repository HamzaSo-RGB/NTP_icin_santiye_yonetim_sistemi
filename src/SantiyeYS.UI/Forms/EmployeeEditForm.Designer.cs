using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;

namespace SantiyeYS.UI.Forms;

partial class EmployeeEditForm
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

        this.txtFirstName = new TextEdit();
        this.txtLastName = new TextEdit();
        this.txtIdentityNumber = new TextEdit();
        this.txtPhoneNumber = new TextEdit();
        this.txtEmail = new TextEdit();
        this.txtTitle = new TextEdit();
        this.spinDailyWage = new SpinEdit();
        this.txtTeam = new TextEdit();
        this.lueProject = new LookUpEdit();
        this.dtHireDate = new DateEdit();
        this.dtTerminationDate = new DateEdit();
        this.memoAddress = new MemoEdit();
        this.btnSave = new SimpleButton();
        this.btnCancel = new SimpleButton();

        this.lciFirstName = new LayoutControlItem();
        this.lciLastName = new LayoutControlItem();
        this.lciIdentityNumber = new LayoutControlItem();
        this.lciPhoneNumber = new LayoutControlItem();
        this.lciEmail = new LayoutControlItem();
        this.lciTitle = new LayoutControlItem();
        this.lciDailyWage = new LayoutControlItem();
        this.lciTeam = new LayoutControlItem();
        this.lciProject = new LayoutControlItem();
        this.lciHireDate = new LayoutControlItem();
        this.lciTerminationDate = new LayoutControlItem();
        this.lciAddress = new LayoutControlItem();
        this.lciSave = new LayoutControlItem();
        this.lciCancel = new LayoutControlItem();

        ((System.ComponentModel.ISupportInitialize)(this.layoutControl)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutControlGroup)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.dxValidationProvider)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtFirstName.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtLastName.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtIdentityNumber.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtPhoneNumber.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtEmail.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtTitle.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.spinDailyWage.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtTeam.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lueProject.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.dtHireDate.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.dtTerminationDate.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.memoAddress.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciFirstName)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciLastName)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciIdentityNumber)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciPhoneNumber)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciEmail)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciTitle)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciDailyWage)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciTeam)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciProject)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciHireDate)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciTerminationDate)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciAddress)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciSave)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciCancel)).BeginInit();
        this.SuspendLayout();

        this.txtFirstName.Properties.MaxLength = 50;
        this.txtLastName.Properties.MaxLength = 50;
        this.txtIdentityNumber.Properties.MaxLength = 11;
        this.txtPhoneNumber.Properties.MaxLength = 20;
        this.txtEmail.Properties.MaxLength = 100;
        this.txtTitle.Properties.MaxLength = 100;
        this.txtTeam.Properties.MaxLength = 100;
        this.memoAddress.Properties.MaxLength = 300;

        this.spinDailyWage.Properties.DisplayFormat.FormatString = "N2";
        this.spinDailyWage.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        this.spinDailyWage.Properties.EditFormat.FormatString = "N2";
        this.spinDailyWage.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        this.spinDailyWage.Properties.MinValue = 0m;
        this.spinDailyWage.Properties.MaxValue = 999999m;

        this.dtHireDate.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
        this.dtHireDate.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        this.dtHireDate.Properties.EditFormat.FormatString = "dd.MM.yyyy";
        this.dtHireDate.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.DateTime;

        this.dtTerminationDate.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        this.dtTerminationDate.Properties.NullText = "Aktif (Çıkış Yok)";
        this.dtTerminationDate.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
        this.dtTerminationDate.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        this.dtTerminationDate.Properties.EditFormat.FormatString = "dd.MM.yyyy";
        this.dtTerminationDate.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.DateTime;

        this.btnSave.Text = "Kaydet";
        this.btnSave.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        this.btnSave.Appearance.Options.UseFont = true;
        this.btnCancel.Text = "İptal";

        this.layoutControl.Dock = DockStyle.Fill;
        this.layoutControl.Root = this.layoutControlGroup;
        this.layoutControl.Controls.AddRange(new Control[]
        {
            this.txtFirstName, this.txtLastName, this.txtIdentityNumber, this.txtPhoneNumber,
            this.txtEmail, this.txtTitle, this.spinDailyWage, this.txtTeam,
            this.lueProject, this.dtHireDate, this.dtTerminationDate, this.memoAddress,
            this.btnSave, this.btnCancel
        });

        this.layoutControlGroup.EnableIndentsWithoutBorders = DevExpress.Utils.DefaultBoolean.True;
        this.layoutControlGroup.GroupBordersVisible = false;
        this.layoutControlGroup.Padding = new DevExpress.XtraLayout.Utils.Padding(14, 14, 14, 14);

        this.lciFirstName.Control = this.txtFirstName;
        this.lciFirstName.Text = "Ad *";
        this.lciLastName.Control = this.txtLastName;
        this.lciLastName.Text = "Soyad *";
        this.lciIdentityNumber.Control = this.txtIdentityNumber;
        this.lciIdentityNumber.Text = "T.C. Kimlik No *";
        this.lciPhoneNumber.Control = this.txtPhoneNumber;
        this.lciPhoneNumber.Text = "Telefon *";
        this.lciEmail.Control = this.txtEmail;
        this.lciEmail.Text = "E-posta";
        this.lciTitle.Control = this.txtTitle;
        this.lciTitle.Text = "Unvan *";
        this.lciDailyWage.Control = this.spinDailyWage;
        this.lciDailyWage.Text = "Günlük Yevmiye (TL) *";
        this.lciTeam.Control = this.txtTeam;
        this.lciTeam.Text = "Ekip / Posta";
        this.lciProject.Control = this.lueProject;
        this.lciProject.Text = "Bağlı Şantiye";
        this.lciHireDate.Control = this.dtHireDate;
        this.lciHireDate.Text = "İşe Giriş Tarihi *";
        this.lciTerminationDate.Control = this.dtTerminationDate;
        this.lciTerminationDate.Text = "İşten Çıkış Tarihi";
        this.lciAddress.Control = this.memoAddress;
        this.lciAddress.Text = "Adres";
        this.lciAddress.SizeConstraintsType = SizeConstraintsType.Custom;
        this.lciAddress.MinSize = new Size(100, 55);
        this.lciAddress.MaxSize = new Size(0, 70);

        this.lciSave.Control = this.btnSave;
        this.lciSave.TextVisible = false;
        this.lciCancel.Control = this.btnCancel;
        this.lciCancel.TextVisible = false;

        this.layoutControlGroup.AddItem(this.lciFirstName);
        this.layoutControlGroup.AddItem(this.lciLastName);
        this.layoutControlGroup.AddItem(this.lciIdentityNumber);
        this.layoutControlGroup.AddItem(this.lciPhoneNumber);
        this.layoutControlGroup.AddItem(this.lciEmail);
        this.layoutControlGroup.AddItem(this.lciTitle);
        this.layoutControlGroup.AddItem(this.lciDailyWage);
        this.layoutControlGroup.AddItem(this.lciTeam);
        this.layoutControlGroup.AddItem(this.lciProject);
        this.layoutControlGroup.AddItem(this.lciHireDate);
        this.layoutControlGroup.AddItem(this.lciTerminationDate);
        this.layoutControlGroup.AddItem(this.lciAddress);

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

        this.dxValidationProvider.ValidationMode = ValidationMode.Manual;

        this.AcceptButton = this.btnSave;
        this.CancelButton = this.btnCancel;
        this.ClientSize = new Size(560, 580);
        this.Controls.Add(this.layoutControl);
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "EmployeeEditForm";
        this.StartPosition = FormStartPosition.CenterParent;
        this.Text = "Personel Kartı";

        ((System.ComponentModel.ISupportInitialize)(this.layoutControl)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutControlGroup)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.dxValidationProvider)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtFirstName.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtLastName.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtIdentityNumber.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtPhoneNumber.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtEmail.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtTitle.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.spinDailyWage.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtTeam.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lueProject.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.dtHireDate.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.dtTerminationDate.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.memoAddress.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciFirstName)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciLastName)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciIdentityNumber)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciPhoneNumber)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciEmail)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciTitle)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciDailyWage)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciTeam)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciProject)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciHireDate)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciTerminationDate)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciAddress)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciSave)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciCancel)).EndInit();
        this.ResumeLayout(false);
    }

    private LayoutControl layoutControl = null!;
    private LayoutControlGroup layoutControlGroup = null!;
    private DXValidationProvider dxValidationProvider = null!;
    private TextEdit txtFirstName = null!;
    private TextEdit txtLastName = null!;
    private TextEdit txtIdentityNumber = null!;
    private TextEdit txtPhoneNumber = null!;
    private TextEdit txtEmail = null!;
    private TextEdit txtTitle = null!;
    private SpinEdit spinDailyWage = null!;
    private TextEdit txtTeam = null!;
    private LookUpEdit lueProject = null!;
    private DateEdit dtHireDate = null!;
    private DateEdit dtTerminationDate = null!;
    private MemoEdit memoAddress = null!;
    private SimpleButton btnSave = null!;
    private SimpleButton btnCancel = null!;
    private LayoutControlItem lciFirstName = null!;
    private LayoutControlItem lciLastName = null!;
    private LayoutControlItem lciIdentityNumber = null!;
    private LayoutControlItem lciPhoneNumber = null!;
    private LayoutControlItem lciEmail = null!;
    private LayoutControlItem lciTitle = null!;
    private LayoutControlItem lciDailyWage = null!;
    private LayoutControlItem lciTeam = null!;
    private LayoutControlItem lciProject = null!;
    private LayoutControlItem lciHireDate = null!;
    private LayoutControlItem lciTerminationDate = null!;
    private LayoutControlItem lciAddress = null!;
    private LayoutControlItem lciSave = null!;
    private LayoutControlItem lciCancel = null!;
}
