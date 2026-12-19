using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Services;
using SantiyeYS.UI.Helpers;

namespace SantiyeYS.UI.Forms;

/// <summary>
/// Yeni avans kaydı formu. Servis, brüt kazanç aşımında onay ister; kullanıcı onaylarsa kayıt tekrarlanır.
/// </summary>
public class AdvanceEditForm : XtraForm
{
    private readonly IAdvanceService _advanceService;
    private readonly System.ComponentModel.IContainer _components = new System.ComponentModel.Container();
    private readonly DXValidationProvider _validationProvider;

    private readonly LookUpEdit _lueEmployee = new();
    private readonly SpinEdit _spinAmount = new();
    private readonly DateEdit _dtDate = new();
    private readonly MemoEdit _memoDescription = new();
    private readonly SimpleButton _btnSave = new() { Text = "Kaydet" };
    private readonly SimpleButton _btnCancel = new() { Text = "İptal" };

    public AdvanceEditForm(IAdvanceService advanceService, IEnumerable<EmployeeDto> employees)
    {
        _advanceService = advanceService ?? throw new ArgumentNullException(nameof(advanceService));
        _validationProvider = new DXValidationProvider(_components);

        BuildLayout();
        ConfigureEditors(employees ?? throw new ArgumentNullException(nameof(employees)));
        ConfigureValidation();

        _btnSave.Click += async (_, _) => await SaveAsync();
        _btnCancel.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void BuildLayout()
    {
        Text = "Yeni Avans Kaydı";
        ClientSize = new Size(460, 330);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AcceptButton = _btnSave;
        CancelButton = _btnCancel;

        var layout = new DevExpress.XtraLayout.LayoutControl { Dock = DockStyle.Fill };
        layout.AddItem("Personel *", _lueEmployee);
        layout.AddItem("Avans Tutarı (TL) *", _spinAmount);
        layout.AddItem("Tarih *", _dtDate);

        var descriptionItem = layout.AddItem("Açıklama", _memoDescription);
        descriptionItem.SizeConstraintsType = DevExpress.XtraLayout.SizeConstraintsType.Custom;
        descriptionItem.MinSize = new Size(100, 70);
        descriptionItem.MaxSize = new Size(0, 90);

        _btnSave.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _btnSave.Appearance.Options.UseFont = true;
        _btnSave.Location = new Point(250, 8);
        _btnSave.Size = new Size(90, 30);
        _btnCancel.Location = new Point(350, 8);
        _btnCancel.Size = new Size(90, 30);

        var buttonPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 46 };
        buttonPanel.Controls.Add(_btnSave);
        buttonPanel.Controls.Add(_btnCancel);

        Controls.Add(layout);
        Controls.Add(buttonPanel);
    }

    private void ConfigureEditors(IEnumerable<EmployeeDto> employees)
    {
        var items = employees
            .Where(e => e.IsActive)
            .Select(e => new LookupItem(e.Id, $"{e.FullName} ({e.Title})"))
            .ToList();

        _lueEmployee.Properties.DataSource = items;
        _lueEmployee.Properties.DisplayMember = nameof(LookupItem.Name);
        _lueEmployee.Properties.ValueMember = nameof(LookupItem.Id);
        _lueEmployee.Properties.ShowHeader = false;
        _lueEmployee.Properties.Columns.Clear();
        _lueEmployee.Properties.Columns.Add(new LookUpColumnInfo(nameof(LookupItem.Name), "Personel"));
        _lueEmployee.Properties.NullText = "Personel seçiniz";
        _lueEmployee.EditValue = null;

        _spinAmount.Properties.MinValue = 0m;
        _spinAmount.Properties.MaxValue = 10000000m;
        _spinAmount.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _spinAmount.Properties.DisplayFormat.FormatString = "N2";
        _spinAmount.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _spinAmount.Properties.EditFormat.FormatString = "N2";
        _spinAmount.Value = 0m;

        _dtDate.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        _dtDate.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
        _dtDate.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        _dtDate.Properties.EditFormat.FormatString = "dd.MM.yyyy";
        _dtDate.Properties.MaxValue = DateTime.Today;
        _dtDate.DateTime = DateTime.Today;

        _memoDescription.Properties.MaxLength = 300;
    }

    private void ConfigureValidation()
    {
        var notEmptyRule = new ConditionValidationRule
        {
            ConditionOperator = ConditionOperator.IsNotBlank,
            ErrorText = "Bu alan boş bırakılamaz.",
            ErrorType = ErrorType.Critical
        };

        _validationProvider.SetValidationRule(_lueEmployee, notEmptyRule);
        _validationProvider.SetValidationRule(_dtDate, notEmptyRule);
    }

    private async Task SaveAsync()
    {
        if (!_validationProvider.Validate() || _lueEmployee.EditValue is not int employeeId)
        {
            return;
        }

        _btnSave.Enabled = false;
        Cursor = Cursors.WaitCursor;

        try
        {
            var dto = new CreateAdvanceDto(employeeId, _spinAmount.Value, _dtDate.DateTime, _memoDescription.Text);
            var result = await _advanceService.CreateAdvanceAsync(dto);

            if (!result.Saved && result.RequiresConfirmation)
            {
                var answer = XtraMessageBox.Show(
                    this,
                    $"{result.WarningMessage ?? "Avans tutarı brüt kazancı aşıyor."}\n\nYine de kaydetmek istiyor musunuz?",
                    "Avans Uyarısı",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (answer != DialogResult.Yes)
                {
                    return;
                }

                result = await _advanceService.CreateAdvanceAsync(dto with { ConfirmIfExceedsGross = true });
            }

            if (result.Saved)
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        }
        catch (Exception ex)
        {
            ExceptionHandler.Handle(ex, "Avans kaydedilirken hata oluştu.");
        }
        finally
        {
            Cursor = Cursors.Default;
            _btnSave.Enabled = true;
        }
    }

    private sealed record LookupItem(int Id, string Name);
}