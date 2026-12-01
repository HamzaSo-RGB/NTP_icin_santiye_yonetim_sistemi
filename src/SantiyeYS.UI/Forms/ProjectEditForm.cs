using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Business.Services;
using SantiyeYS.Core.Enums;
using SantiyeYS.UI.Helpers;

namespace SantiyeYS.UI.Forms;

/// <summary>
/// Şantiye / Proje ekleme ve düzenleme formu.
/// LayoutControl ve DXValidationProvider ile arayüz doğrulaması yapar; iş kurallarını Business katmanına delege eder.
/// </summary>
public partial class ProjectEditForm : XtraForm
{
    private readonly IProjectService _projectService;
    private readonly int? _projectId;

    public ProjectEditForm(IProjectService projectService, ProjectDto? existingProject = null)
    {
        _projectService = projectService ?? throw new ArgumentNullException(nameof(projectService));
        _projectId = existingProject?.Id;

        InitializeComponent();
        ConfigureStatusLookup();
        ConfigureValidationRules();
        LoadProjectData(existingProject);
        RegisterEvents();
    }

    private void ConfigureStatusLookup()
    {
        var statusItems = new[]
        {
            new { Value = ProjectStatus.Planlama, Text = "Planlama" },
            new { Value = ProjectStatus.DevamEdiyor, Text = "Devam Ediyor" },
            new { Value = ProjectStatus.Askida, Text = "Askıda" },
            new { Value = ProjectStatus.Tamamlandi, Text = "Tamamlandı" },
            new { Value = ProjectStatus.Iptal, Text = "İptal" }
        };

        lueStatus.Properties.DataSource = statusItems;
        lueStatus.Properties.DisplayMember = "Text";
        lueStatus.Properties.ValueMember = "Value";
        lueStatus.Properties.ShowHeader = false;
        lueStatus.Properties.Columns.Clear();
        lueStatus.Properties.Columns.Add(new LookUpColumnInfo("Text", "Durum"));
    }

    private void ConfigureValidationRules()
    {
        var notEmptyRule = new ConditionValidationRule
        {
            ConditionOperator = ConditionOperator.IsNotBlank,
            ErrorText = "Bu alan boş bırakılamaz.",
            ErrorType = ErrorType.Critical
        };

        dxValidationProvider.SetValidationRule(txtName, notEmptyRule);
        dxValidationProvider.SetValidationRule(txtProjectCode, notEmptyRule);
        dxValidationProvider.SetValidationRule(dtStartDate, notEmptyRule);
        dxValidationProvider.SetValidationRule(lueStatus, notEmptyRule);
    }

    private void LoadProjectData(ProjectDto? project)
    {
        if (project == null)
        {
            Text = "Yeni Şantiye / Proje Ekle";
            dtStartDate.DateTime = DateTime.Today;
            dtEndDate.EditValue = null;
            spinBudget.Value = 0;
            lueStatus.EditValue = ProjectStatus.Planlama;
            return;
        }

        Text = $"Şantiye Düzenle - {project.Name}";
        txtName.Text = project.Name;
        txtProjectCode.Text = project.ProjectCode;
        txtCity.Text = project.City;
        memoAddress.Text = project.Address;
        dtStartDate.DateTime = project.StartDate;
        dtEndDate.EditValue = project.EndDate;
        spinBudget.Value = project.Budget;
        lueStatus.EditValue = project.Status;
        memoDescription.Text = project.Description ?? string.Empty;
    }

    private void RegisterEvents()
    {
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
            var status = lueStatus.EditValue is ProjectStatus s ? s : ProjectStatus.Planlama;
            DateTime? endDate = dtEndDate.EditValue is DateTime dt ? dt : null;

            if (_projectId.HasValue)
            {
                var updateDto = new UpdateProjectDto(
                    _projectId.Value,
                    txtName.Text,
                    txtProjectCode.Text,
                    memoAddress.Text,
                    txtCity.Text,
                    dtStartDate.DateTime,
                    endDate,
                    spinBudget.Value,
                    status,
                    memoDescription.Text
                );
                await _projectService.UpdateProjectAsync(updateDto);
            }
            else
            {
                var createDto = new CreateProjectDto(
                    txtName.Text,
                    txtProjectCode.Text,
                    memoAddress.Text,
                    txtCity.Text,
                    dtStartDate.DateTime,
                    endDate,
                    spinBudget.Value,
                    status,
                    memoDescription.Text
                );
                await _projectService.CreateProjectAsync(createDto);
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
            ExceptionHandler.Handle(ex, "Şantiye kaydedilirken hata oluştu.");
        }
        finally
        {
            Cursor = Cursors.Default;
            btnSave.Enabled = true;
        }
    }
}
