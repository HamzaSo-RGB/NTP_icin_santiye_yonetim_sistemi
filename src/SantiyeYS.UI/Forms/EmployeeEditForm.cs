using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Business.Services;
using SantiyeYS.UI.Helpers;

namespace SantiyeYS.UI.Forms;

/// <summary>
/// Personel ekleme ve düzenleme formu.
/// LayoutControl ve DXValidationProvider ile arayüz doğrulaması yapar; iş kurallarını EmployeeService'e delege eder.
/// </summary>
public partial class EmployeeEditForm : XtraForm
{
    private readonly IEmployeeService _employeeService;
    private readonly IProjectService _projectService;
    private readonly EmployeeDto? _existingEmployee;

    public EmployeeEditForm(
        IEmployeeService employeeService,
        IProjectService projectService,
        EmployeeDto? existingEmployee = null)
    {
        _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));
        _projectService = projectService ?? throw new ArgumentNullException(nameof(projectService));
        _existingEmployee = existingEmployee;

        InitializeComponent();
        ConfigureValidationRules();
        LoadEmployeeData();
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

        dxValidationProvider.SetValidationRule(txtFirstName, notEmptyRule);
        dxValidationProvider.SetValidationRule(txtLastName, notEmptyRule);
        dxValidationProvider.SetValidationRule(txtIdentityNumber, notEmptyRule);
        dxValidationProvider.SetValidationRule(txtPhoneNumber, notEmptyRule);
        dxValidationProvider.SetValidationRule(txtTitle, notEmptyRule);
        dxValidationProvider.SetValidationRule(dtHireDate, notEmptyRule);
    }

    private void LoadEmployeeData()
    {
        if (_existingEmployee == null)
        {
            Text = "Yeni Personel Ekle";
            dtHireDate.DateTime = DateTime.Today;
            dtTerminationDate.EditValue = null;
            lciTerminationDate.Visibility = DevExpress.XtraLayout.Utils.LayoutVisibility.Never;
            spinDailyWage.Value = 1500m;
            return;
        }

        Text = $"Personel Düzenle - {_existingEmployee.FullName}";
        txtFirstName.Text = _existingEmployee.FirstName;
        txtLastName.Text = _existingEmployee.LastName;
        txtIdentityNumber.Text = _existingEmployee.IdentityNumber;
        txtPhoneNumber.Text = _existingEmployee.PhoneNumber;
        txtEmail.Text = _existingEmployee.Email ?? string.Empty;
        txtTitle.Text = _existingEmployee.Title;
        spinDailyWage.Value = _existingEmployee.DailyWage;
        txtTeam.Text = _existingEmployee.Team ?? string.Empty;
        dtHireDate.DateTime = _existingEmployee.HireDate;
        dtTerminationDate.EditValue = _existingEmployee.TerminationDate;
        memoAddress.Text = _existingEmployee.Address ?? string.Empty;
    }

    private async Task LoadProjectsAsync()
    {
        try
        {
            var projects = await _projectService.GetAllProjectsAsync();
            var items = new List<LookupItem> { new(0, "(Şantiye Seçilmedi)") };
            items.AddRange(projects.Select(p => new LookupItem(p.Id, $"{p.ProjectCode} - {p.Name}")));

            lueProject.Properties.DataSource = items;
            lueProject.Properties.DisplayMember = nameof(LookupItem.Name);
            lueProject.Properties.ValueMember = nameof(LookupItem.Id);
            lueProject.Properties.ShowHeader = false;
            lueProject.Properties.Columns.Clear();
            lueProject.Properties.Columns.Add(new LookUpColumnInfo(nameof(LookupItem.Name), "Şantiye"));
            lueProject.EditValue = _existingEmployee?.ProjectId ?? 0;
        }
        catch (Exception ex)
        {
            ExceptionHandler.Handle(ex, "Şantiye listesi yüklenirken hata oluştu.");
        }
    }

    private void RegisterEvents()
    {
        Load += async (_, _) => await LoadProjectsAsync();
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
            int? projectId = lueProject.EditValue is int pId && pId > 0 ? pId : null;
            DateTime? terminationDate = dtTerminationDate.EditValue is DateTime dt ? dt : null;

            if (_existingEmployee != null)
            {
                await _employeeService.UpdateEmployeeAsync(new UpdateEmployeeDto(
                    _existingEmployee.Id,
                    txtFirstName.Text,
                    txtLastName.Text,
                    txtIdentityNumber.Text,
                    txtPhoneNumber.Text,
                    txtEmail.Text,
                    memoAddress.Text,
                    txtTitle.Text,
                    spinDailyWage.Value,
                    txtTeam.Text,
                    projectId,
                    _existingEmployee.SubcontractorId,
                    dtHireDate.DateTime,
                    terminationDate));
            }
            else
            {
                await _employeeService.CreateEmployeeAsync(new CreateEmployeeDto(
                    txtFirstName.Text,
                    txtLastName.Text,
                    txtIdentityNumber.Text,
                    txtPhoneNumber.Text,
                    txtEmail.Text,
                    memoAddress.Text,
                    txtTitle.Text,
                    spinDailyWage.Value,
                    txtTeam.Text,
                    projectId,
                    null,
                    dtHireDate.DateTime));
            }

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (BusinessException ex)
        {
            XtraMessageBox.Show(ex.Message, "Doğrulama / İş Kuralı Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            ExceptionHandler.Handle(ex, "Personel kaydedilirken hata oluştu.");
        }
        finally
        {
            Cursor = Cursors.Default;
            btnSave.Enabled = true;
        }
    }

    private sealed record LookupItem(int Id, string Name);
}
