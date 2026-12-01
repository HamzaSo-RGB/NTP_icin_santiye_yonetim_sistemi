using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Services;
using SantiyeYS.Core.Enums;
using SantiyeYS.UI.Forms;

namespace SantiyeYS.UI.Controls;

/// <summary>
/// Şantiye / Proje listeleme, filtreleme, gruplama ve CRUD işlemlerini yöneten modül kontrolü.
/// </summary>
public class ProjectListControl : BaseModuleControl
{
    private readonly IProjectService _projectService;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;

    private readonly GridControl _gridControl;
    private readonly GridView _gridView;

    /// <summary>
    /// Proje listesinde ekleme/güncelleme/silme yapıldığında tetiklenir.
    /// </summary>
    public event EventHandler? ProjectsChanged;

    public ProjectListControl(
        IProjectService projectService,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService)
    {
        _projectService = projectService ?? throw new ArgumentNullException(nameof(projectService));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));

        ModuleTitle = "Şantiye / Proje Yönetimi";

        _gridControl = new GridControl { Dock = DockStyle.Fill };
        _gridView = new GridView(_gridControl);
        _gridControl.MainView = _gridView;

        ConfigureGridView();

        Controls.Add(_gridControl);
        _gridControl.BringToFront();

        Load += async (_, _) => await SafeRefreshAsync();
    }

    public bool CanManageCurrentProjects =>
        _sessionContext.CurrentRole.HasValue &&
        _authorizationService.CanManageProjects(_sessionContext.CurrentRole.Value);

    private void ConfigureGridView()
    {
        _gridView.OptionsBehavior.Editable = false;
        _gridView.OptionsBehavior.ReadOnly = true;
        _gridView.OptionsView.ShowAutoFilterRow = true;
        _gridView.OptionsView.ShowGroupPanel = true;
        _gridView.OptionsView.ColumnAutoWidth = false;
        _gridView.OptionsView.EnableAppearanceEvenRow = true;
        _gridView.OptionsFind.AlwaysVisible = true;
        _gridView.OptionsFind.FindNullPrompt = "Şantiye adı, kodu, şehir veya adres ara...";
        _gridView.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";

        _gridView.Columns.AddRange(new[]
        {
            new GridColumn { FieldName = nameof(ProjectDto.ProjectCode), Caption = "Proje Kodu", Width = 110, Visible = true },
            new GridColumn { FieldName = nameof(ProjectDto.Name), Caption = "Şantiye / Proje Adı", Width = 230, Visible = true },
            new GridColumn { FieldName = nameof(ProjectDto.City), Caption = "Şehir", Width = 110, Visible = true },
            new GridColumn { FieldName = nameof(ProjectDto.Address), Caption = "Adres", Width = 240, Visible = true },
            new GridColumn
            {
                FieldName = nameof(ProjectDto.StartDate),
                Caption = "Başlangıç",
                Width = 105,
                Visible = true,
                DisplayFormat = { FormatType = DevExpress.Utils.FormatType.DateTime, FormatString = "dd.MM.yyyy" }
            },
            new GridColumn
            {
                FieldName = nameof(ProjectDto.EndDate),
                Caption = "Bitiş",
                Width = 105,
                Visible = true,
                DisplayFormat = { FormatType = DevExpress.Utils.FormatType.DateTime, FormatString = "dd.MM.yyyy" }
            },
            new GridColumn
            {
                FieldName = nameof(ProjectDto.Budget),
                Caption = "Bütçe (TL)",
                Width = 140,
                Visible = true,
                DisplayFormat = { FormatType = DevExpress.Utils.FormatType.Numeric, FormatString = "N2" }
            },
            new GridColumn { FieldName = nameof(ProjectDto.Status), Caption = "Durum", Width = 120, Visible = true },
            new GridColumn { FieldName = nameof(ProjectDto.TaskCount), Caption = "Görev Sayısı", Width = 100, Visible = true },
            new GridColumn
            {
                FieldName = nameof(ProjectDto.TotalExpense),
                Caption = "Toplam Harcama (TL)",
                Width = 145,
                Visible = true,
                DisplayFormat = { FormatType = DevExpress.Utils.FormatType.Numeric, FormatString = "N2" }
            },
            new GridColumn { FieldName = nameof(ProjectDto.Description), Caption = "Açıklama", Width = 240, Visible = true }
        });

        _gridView.CustomColumnDisplayText += (s, e) =>
        {
            if (e.Column.FieldName == nameof(ProjectDto.Status) && e.Value is ProjectStatus status)
            {
                e.DisplayText = GetStatusText(status);
            }
        };

        _gridView.RowCellStyle += (s, e) =>
        {
            if (e.Column.FieldName != nameof(ProjectDto.Status))
                return;

            if (_gridView.GetRowCellValue(e.RowHandle, nameof(ProjectDto.Status)) is not ProjectStatus status)
                return;

            e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
            e.Appearance.Options.UseFont = true;
            e.Appearance.Options.UseBackColor = true;
            e.Appearance.Options.UseForeColor = true;

            switch (status)
            {
                case ProjectStatus.Planlama:
                    e.Appearance.BackColor = Color.FromArgb(232, 244, 253);
                    e.Appearance.ForeColor = Color.FromArgb(13, 110, 253);
                    break;
                case ProjectStatus.DevamEdiyor:
                    e.Appearance.BackColor = Color.FromArgb(230, 247, 236);
                    e.Appearance.ForeColor = Color.FromArgb(25, 135, 84);
                    break;
                case ProjectStatus.Askida:
                    e.Appearance.BackColor = Color.FromArgb(255, 243, 205);
                    e.Appearance.ForeColor = Color.FromArgb(153, 101, 0);
                    break;
                case ProjectStatus.Tamamlandi:
                    e.Appearance.BackColor = Color.FromArgb(233, 236, 239);
                    e.Appearance.ForeColor = Color.FromArgb(73, 80, 87);
                    break;
                case ProjectStatus.Iptal:
                    e.Appearance.BackColor = Color.FromArgb(253, 237, 237);
                    e.Appearance.ForeColor = Color.FromArgb(220, 53, 69);
                    break;
            }
        };

        _gridView.DoubleClick += async (_, _) =>
        {
            if (CanManageCurrentProjects)
            {
                await EditSelectedProjectAsync();
            }
        };
    }

    public override async Task RefreshDataAsync()
    {
        var projects = await _projectService.GetAllProjectsAsync();
        _gridControl.DataSource = projects;
        _gridView.BestFitColumns();
    }

    public async Task AddProjectAsync()
    {
        if (!CanManageCurrentProjects)
        {
            ShowWarning("Yeni şantiye ekleme yetkiniz bulunmamaktadır.");
            return;
        }

        using var form = new ProjectEditForm(_projectService);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await SafeRefreshAsync();
            ProjectsChanged?.Invoke(this, EventArgs.Empty);
            ShowInfo("Şantiye / Proje kaydı başarıyla oluşturuldu.");
        }
    }

    public async Task EditSelectedProjectAsync()
    {
        if (!CanManageCurrentProjects)
        {
            ShowWarning("Şantiye düzenleme yetkiniz bulunmamaktadır.");
            return;
        }

        var selected = GetSelectedProject();
        if (selected == null)
        {
            ShowWarning("Lütfen düzenlemek istediğiniz şantiyeyi tablodan seçiniz.");
            return;
        }

        using var form = new ProjectEditForm(_projectService, selected);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await SafeRefreshAsync();
            ProjectsChanged?.Invoke(this, EventArgs.Empty);
            ShowInfo("Şantiye / Proje bilgileri başarıyla güncellendi.");
        }
    }

    public async Task DeleteSelectedProjectAsync()
    {
        if (!CanManageCurrentProjects)
        {
            ShowWarning("Şantiye silme yetkiniz bulunmamaktadır.");
            return;
        }

        var selected = GetSelectedProject();
        if (selected == null)
        {
            ShowWarning("Lütfen silmek istediğiniz şantiyeyi tablodan seçiniz.");
            return;
        }

        try
        {
            int relatedCount = await _projectService.GetRelatedRecordCountAsync(selected.Id);
            string confirmMessage = relatedCount > 0
                ? $"UYARI: '{selected.Name}' şantiyesine bağlı {relatedCount} adet aktif kayıt (görev, rapor, depo, harcama veya sözleşme) bulunmaktadır.\n\nYine de bu şantiyeyi silmek (pasife almak) istediğinize emin misiniz?"
                : $"'{selected.Name}' şantiyesini silmek istediğinize emin misiniz?";

            if (!ConfirmAction(confirmMessage, "Şantiye Silme Onayı"))
            {
                return;
            }

            await _projectService.DeleteProjectAsync(selected.Id);
            await SafeRefreshAsync();
            ProjectsChanged?.Invoke(this, EventArgs.Empty);
            ShowInfo("Şantiye kaydı başarıyla silindi.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Şantiye silinirken hata oluştu.");
        }
    }

    public void ExportToExcel()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Excel Dosyası Olarak Kaydet",
            Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
            FileName = $"Santiye_Listesi_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
        };

        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _gridView.ExportToXlsx(dialog.FileName);
            ShowInfo("Şantiye listesi Excel dosyasına başarıyla aktarıldı.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Excel dışa aktarma sırasında hata oluştu.");
        }
    }

    private ProjectDto? GetSelectedProject()
    {
        return _gridView.GetFocusedRow() as ProjectDto;
    }

    private static string GetStatusText(ProjectStatus status)
    {
        return status switch
        {
            ProjectStatus.Planlama => "Planlama",
            ProjectStatus.DevamEdiyor => "Devam Ediyor",
            ProjectStatus.Askida => "Askıda",
            ProjectStatus.Tamamlandi => "Tamamlandı",
            ProjectStatus.Iptal => "İptal",
            _ => status.ToString()
        };
    }
}
