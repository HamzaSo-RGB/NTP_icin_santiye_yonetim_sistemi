using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraLayout;

namespace SantiyeYS.UI.Forms;

partial class LoginForm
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
        this.lblHeader = new LabelControl();
        this.lblSubHeader = new LabelControl();
        this.txtUsername = new TextEdit();
        this.txtPassword = new ButtonEdit();
        this.lblError = new LabelControl();
        this.btnLogin = new SimpleButton();
        this.btnCancel = new SimpleButton();

        this.lciHeader = new LayoutControlItem();
        this.lciSubHeader = new LayoutControlItem();
        this.lciUsername = new LayoutControlItem();
        this.lciPassword = new LayoutControlItem();
        this.lciError = new LayoutControlItem();
        this.lciLogin = new LayoutControlItem();
        this.lciCancel = new LayoutControlItem();
        this.emptySpaceItem = new EmptySpaceItem();

        ((System.ComponentModel.ISupportInitialize)(this.layoutControl)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutControlGroup)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtUsername.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtPassword.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciHeader)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciSubHeader)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciUsername)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciPassword)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciError)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciLogin)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciCancel)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.emptySpaceItem)).BeginInit();
        this.SuspendLayout();

        // lblHeader
        this.lblHeader.Appearance.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
        this.lblHeader.Appearance.Options.UseFont = true;
        this.lblHeader.Text = "Şantiye Yönetim Sistemi";

        // lblSubHeader
        this.lblSubHeader.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
        this.lblSubHeader.Appearance.Options.UseFont = true;
        this.lblSubHeader.Text = "Devam etmek için kullanıcı bilgilerinizle oturum açın.";

        // txtUsername
        this.txtUsername.Properties.NullValuePrompt = "Kullanıcı adınızı giriniz";
        this.txtUsername.Properties.NullValuePromptShowForEmptyValue = true;

        // txtPassword
        this.txtPassword.Properties.NullValuePrompt = "Parolanızı giriniz";
        this.txtPassword.Properties.NullValuePromptShowForEmptyValue = true;
        this.txtPassword.Properties.UseSystemPasswordChar = true;
        this.txtPassword.Properties.Buttons.Clear();
        this.txtPassword.Properties.Buttons.Add(new EditorButton(ButtonPredefines.Glyph)
        {
            Caption = "Göster",
            ToolTip = "Parolayı göster / gizle"
        });

        // lblError
        this.lblError.Appearance.ForeColor = Color.Firebrick;
        this.lblError.Appearance.Options.UseForeColor = true;
        this.lblError.AutoSizeMode = LabelAutoSizeMode.Vertical;
        this.lblError.Text = string.Empty;
        this.lblError.Visible = false;

        // btnLogin
        this.btnLogin.Text = "Giriş Yap";
        this.btnLogin.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        this.btnLogin.Appearance.Options.UseFont = true;

        // btnCancel
        this.btnCancel.Text = "Çıkış";

        // layoutControl
        this.layoutControl.Dock = DockStyle.Fill;
        this.layoutControl.Root = this.layoutControlGroup;
        this.layoutControl.Controls.Add(this.lblHeader);
        this.layoutControl.Controls.Add(this.lblSubHeader);
        this.layoutControl.Controls.Add(this.txtUsername);
        this.layoutControl.Controls.Add(this.txtPassword);
        this.layoutControl.Controls.Add(this.lblError);
        this.layoutControl.Controls.Add(this.btnLogin);
        this.layoutControl.Controls.Add(this.btnCancel);

        // layoutControlGroup
        this.layoutControlGroup.EnableIndentsWithoutBorders = DevExpress.Utils.DefaultBoolean.True;
        this.layoutControlGroup.GroupBordersVisible = false;
        this.layoutControlGroup.Padding = new DevExpress.XtraLayout.Utils.Padding(18, 18, 18, 18);

        this.lciHeader.Control = this.lblHeader;
        this.lciHeader.TextVisible = false;

        this.lciSubHeader.Control = this.lblSubHeader;
        this.lciSubHeader.TextVisible = false;
        this.lciSubHeader.Padding = new DevExpress.XtraLayout.Utils.Padding(2, 2, 0, 12);

        this.lciUsername.Control = this.txtUsername;
        this.lciUsername.Text = "Kullanıcı Adı";
        this.lciUsername.TextLocation = DevExpress.Utils.Locations.Top;

        this.lciPassword.Control = this.txtPassword;
        this.lciPassword.Text = "Parola";
        this.lciPassword.TextLocation = DevExpress.Utils.Locations.Top;

        this.lciError.Control = this.lblError;
        this.lciError.TextVisible = false;

        this.lciLogin.Control = this.btnLogin;
        this.lciLogin.TextVisible = false;

        this.lciCancel.Control = this.btnCancel;
        this.lciCancel.TextVisible = false;

        this.layoutControlGroup.AddItem(this.lciHeader);
        this.layoutControlGroup.AddItem(this.lciSubHeader);
        this.layoutControlGroup.AddItem(this.lciUsername);
        this.layoutControlGroup.AddItem(this.lciPassword);
        this.layoutControlGroup.AddItem(this.lciError);
        this.layoutControlGroup.AddItem(this.emptySpaceItem);

        var btnGroup = this.layoutControlGroup.AddGroup();
        btnGroup.GroupBordersVisible = false;
        btnGroup.LayoutMode = DevExpress.XtraLayout.Utils.LayoutMode.Table;
        btnGroup.OptionsTableLayoutGroup.ColumnDefinitions.Add(new ColumnDefinition { SizeType = SizeType.Percent, Width = 50 });
        btnGroup.OptionsTableLayoutGroup.ColumnDefinitions.Add(new ColumnDefinition { SizeType = SizeType.Percent, Width = 50 });
        btnGroup.OptionsTableLayoutGroup.RowDefinitions.Add(new RowDefinition { SizeType = SizeType.AutoSize });
        this.lciLogin.OptionsTableLayoutItem.ColumnIndex = 0;
        this.lciCancel.OptionsTableLayoutItem.ColumnIndex = 1;
        btnGroup.Add(this.lciLogin);
        btnGroup.Add(this.lciCancel);

        // LoginForm
        this.AcceptButton = this.btnLogin;
        this.CancelButton = this.btnCancel;
        this.ClientSize = new Size(420, 340);
        this.Controls.Add(this.layoutControl);
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "LoginForm";
        this.StartPosition = FormStartPosition.CenterScreen;
        this.Text = "SantiyeYS - Kullanıcı Girişi";

        ((System.ComponentModel.ISupportInitialize)(this.layoutControl)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutControlGroup)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtUsername.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtPassword.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciHeader)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciSubHeader)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciUsername)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciPassword)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciError)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciLogin)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciCancel)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.emptySpaceItem)).EndInit();
        this.ResumeLayout(false);
    }

    private LayoutControl layoutControl = null!;
    private LayoutControlGroup layoutControlGroup = null!;
    private LabelControl lblHeader = null!;
    private LabelControl lblSubHeader = null!;
    private TextEdit txtUsername = null!;
    private ButtonEdit txtPassword = null!;
    private LabelControl lblError = null!;
    private SimpleButton btnLogin = null!;
    private SimpleButton btnCancel = null!;
    private LayoutControlItem lciHeader = null!;
    private LayoutControlItem lciSubHeader = null!;
    private LayoutControlItem lciUsername = null!;
    private LayoutControlItem lciPassword = null!;
    private LayoutControlItem lciError = null!;
    private LayoutControlItem lciLogin = null!;
    private LayoutControlItem lciCancel = null!;
    private EmptySpaceItem emptySpaceItem = null!;
}
