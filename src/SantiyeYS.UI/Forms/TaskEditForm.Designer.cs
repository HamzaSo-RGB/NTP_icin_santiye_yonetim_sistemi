using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;

namespace SantiyeYS.UI.Forms;

partial class TaskEditForm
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

        this.txtTitle = new TextEdit();
        this.lueParent = new LookUpEdit();
        this.luePredecessor = new LookUpEdit();
        this.dtStartDate = new DateEdit();
        this.dtEndDate = new DateEdit();
        this.spinProgress = new SpinEdit();
        this.lueEmployee = new LookUpEdit();
        this.memoDescription = new MemoEdit();
        this.btnSave = new SimpleButton();
        this.btnCancel = new SimpleButton();

        this.lciTitle = new LayoutControlItem();
        this.lciParent = new LayoutControlItem();
        this.lciPredecessor = new LayoutControlItem();
        this.lciStartDate = new LayoutControlItem();
        this.lciEndDate = new LayoutControlItem();
        this.lciProgress = new LayoutControlItem();
        this.lciEmployee = new LayoutControlItem();
        this.lciDescription = new LayoutControlItem();
        this.lciSave = new LayoutControlItem();
        this.lciCancel = new LayoutControlItem();

        ((System.ComponentModel.ISupportInitialize)(this.layoutControl)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutControlGroup)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.dxValidationProvider)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtTitle.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lueParent.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.luePredecessor.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.dtStartDate.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.dtEndDate.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.spinProgress.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lueEmployee.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.memoDescription.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciTitle)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciParent)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciPredecessor)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciStartDate)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciEndDate)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciProgress)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciEmployee)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciDescription)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciSave)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciCancel)).BeginInit();
        this.SuspendLayout();

        this.txtTitle.Properties.MaxLength = 200;
        this.memoDescription.Properties.MaxLength = 1000;

        this.dtStartDate.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
        this.dtStartDate.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        this.dtStartDate.Properties.EditFormat.FormatString = "dd.MM.yyyy";
        this.dtStartDate.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.DateTime;

        this.dtEndDate.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
        this.dtEndDate.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        this.dtEndDate.Properties.EditFormat.FormatString = "dd.MM.yyyy";
        this.dtEndDate.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.DateTime;

        this.spinProgress.Properties.MinValue = 0;
        this.spinProgress.Properties.MaxValue = 100;
        this.spinProgress.Properties.IsFloatValue = false;

        this.btnSave.Text = "Kaydet";
        this.btnSave.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        this.btnSave.Appearance.Options.UseFont = true;
        this.btnCancel.Text = "İptal";

        this.layoutControl.Dock = DockStyle.Fill;
        this.layoutControl.Root = this.layoutControlGroup;
        this.layoutControl.Controls.AddRange(new Control[]
        {
            this.txtTitle, this.lueParent, this.luePredecessor,
            this.dtStartDate, this.dtEndDate, this.spinProgress,
            this.lueEmployee, this.memoDescription, this.btnSave, this.btnCancel
        });

        this.layoutControlGroup.EnableIndentsWithoutBorders = DevExpress.Utils.DefaultBoolean.True;
        this.layoutControlGroup.GroupBordersVisible = false;
        this.layoutControlGroup.Padding = new DevExpress.XtraLayout.Utils.Padding(14, 14, 14, 14);

        this.lciTitle.Control = this.txtTitle;
        this.lciTitle.Text = "Görev Adı *";
        this.lciParent.Control = this.lueParent;
        this.lciParent.Text = "Üst Görev";
        this.lciPredecessor.Control = this.luePredecessor;
        this.lciPredecessor.Text = "Öncül Görev";
        this.lciStartDate.Control = this.dtStartDate;
        this.lciStartDate.Text = "Başlangıç Tarihi *";
        this.lciEndDate.Control = this.dtEndDate;
        this.lciEndDate.Text = "Bitiş Tarihi *";
        this.lciProgress.Control = this.spinProgress;
        this.lciProgress.Text = "İlerleme (%)";
        this.lciEmployee.Control = this.lueEmployee;
        this.lciEmployee.Text = "Sorumlu Personel";
        this.lciDescription.Control = this.memoDescription;
        this.lciDescription.Text = "Açıklama";
        this.lciDescription.SizeConstraintsType = SizeConstraintsType.Custom;
        this.lciDescription.MinSize = new Size(100, 70);
        this.lciDescription.MaxSize = new Size(0, 90);

        this.lciSave.Control = this.btnSave;
        this.lciSave.TextVisible = false;
        this.lciCancel.Control = this.btnCancel;
        this.lciCancel.TextVisible = false;

        this.layoutControlGroup.AddItem(this.lciTitle);
        this.layoutControlGroup.AddItem(this.lciParent);
        this.layoutControlGroup.AddItem(this.lciPredecessor);
        this.layoutControlGroup.AddItem(this.lciStartDate);
        this.layoutControlGroup.AddItem(this.lciEndDate);
        this.layoutControlGroup.AddItem(this.lciProgress);
        this.layoutControlGroup.AddItem(this.lciEmployee);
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

        this.dxValidationProvider.ValidationMode = ValidationMode.Manual;

        this.AcceptButton = this.btnSave;
        this.CancelButton = this.btnCancel;
        this.ClientSize = new Size(560, 490);
        this.Controls.Add(this.layoutControl);
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "TaskEditForm";
        this.StartPosition = FormStartPosition.CenterParent;
        this.Text = "Görev Kartı";

        ((System.ComponentModel.ISupportInitialize)(this.layoutControl)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutControlGroup)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.dxValidationProvider)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtTitle.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lueParent.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.luePredecessor.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.dtStartDate.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.dtEndDate.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.spinProgress.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lueEmployee.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.memoDescription.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciTitle)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciParent)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciPredecessor)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciStartDate)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciEndDate)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciProgress)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciEmployee)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciDescription)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciSave)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.lciCancel)).EndInit();
        this.ResumeLayout(false);
    }

    private LayoutControl layoutControl = null!;
    private LayoutControlGroup layoutControlGroup = null!;
    private DXValidationProvider dxValidationProvider = null!;
    private TextEdit txtTitle = null!;
    private LookUpEdit lueParent = null!;
    private LookUpEdit luePredecessor = null!;
    private DateEdit dtStartDate = null!;
    private DateEdit dtEndDate = null!;
    private SpinEdit spinProgress = null!;
    private LookUpEdit lueEmployee = null!;
    private MemoEdit memoDescription = null!;
    private SimpleButton btnSave = null!;
    private SimpleButton btnCancel = null!;
    private LayoutControlItem lciTitle = null!;
    private LayoutControlItem lciParent = null!;
    private LayoutControlItem lciPredecessor = null!;
    private LayoutControlItem lciStartDate = null!;
    private LayoutControlItem lciEndDate = null!;
    private LayoutControlItem lciProgress = null!;
    private LayoutControlItem lciEmployee = null!;
    private LayoutControlItem lciDescription = null!;
    private LayoutControlItem lciSave = null!;
    private LayoutControlItem lciCancel = null!;
}
