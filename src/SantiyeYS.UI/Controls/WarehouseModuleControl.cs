using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Services;

namespace SantiyeYS.UI.Controls;

/// <summary>
/// Aktif şantiyeye bağlı depoları listeler ve yetkili kullanıcıların depo kayıtlarını yönetmesini sağlar.
/// </summary>
public sealed class WarehouseModuleControl : BaseModuleControl
{
    private readonly IWarehouseService _warehouseService;
    private readonly IProjectService _projectService;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;
    private readonly GridControl _grid = new();
    private readonly GridView _view;
    private readonly LabelControl _message = new();
    private readonly SimpleButton _addButton = new() { Text = "Yeni Depo" };
    private readonly SimpleButton _editButton = new() { Text = "Düzenle" };
    private readonly SimpleButton _deleteButton = new() { Text = "Sil" };
    private readonly SimpleButton _exportButton = new() { Text = "Excel'e Aktar" };

    public WarehouseModuleControl(
        IWarehouseService warehouseService,
        IProjectService projectService,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService)
    {
        _warehouseService = warehouseService ?? throw new ArgumentNullException(nameof(warehouseService));
        _projectService = projectService ?? throw new ArgumentNullException(nameof(projectService));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
        _view = new GridView(_grid);
        ModuleTitle = "Şantiye Depoları";
        ConfigureGrid();

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(8, 6, 8, 0),
            WrapContents = false
        };
        foreach (var button in new[] { _addButton, _editButton, _deleteButton, _exportButton })
        {
            button.Width = 120;
        }
        _message.Width = 300;
        _message.AutoSizeMode = LabelAutoSizeMode.None;
        toolbar.Controls.AddRange(new Control[] { _addButton, _editButton, _deleteButton, _exportButton, _message });
        _grid.Dock = DockStyle.Fill;
        Controls.Add(_grid);
        Controls.Add(toolbar);
        _grid.BringToFront();

        _addButton.Click += async (_, _) => await AddWarehouseAsync();
        _editButton.Click += async (_, _) => await EditWarehouseAsync();
        _deleteButton.Click += async (_, _) => await DeleteWarehouseAsync();
        _exportButton.Click += (_, _) => ExportToExcel();
        _view.FocusedRowChanged += (_, _) => UpdateActionButtons();
        _sessionContext.ActiveProjectChanged += OnActiveProjectChanged;
        Disposed += (_, _) => _sessionContext.ActiveProjectChanged -= OnActiveProjectChanged;
        Load += async (_, _) => await SafeRefreshAsync();
    }

    private bool CanManage => _sessionContext.CurrentRole is { } role && _authorizationService.CanManageInventory(role);
    private WarehouseDto? SelectedWarehouse => _view.GetFocusedRow() as WarehouseDto;

    private async void OnActiveProjectChanged(object? sender, EventArgs e) => await SafeRefreshAsync();

    public override async Task RefreshDataAsync()
    {
        if (_sessionContext.ActiveProjectId is not int projectId)
        {
            _grid.DataSource = null;
            _message.Text = "Depoları görüntülemek için aktif şantiye seçiniz.";
            UpdateActionButtons();
            return;
        }

        _grid.DataSource = await _warehouseService.GetWarehousesAsync(projectId);
        _view.BestFitColumns();
        _message.Text = $"Şantiye: {_sessionContext.ActiveProjectName}";
        UpdateActionButtons();
    }

    private void ConfigureGrid()
    {
        _grid.MainView = _view;
        _view.OptionsBehavior.Editable = false;
        _view.OptionsBehavior.ReadOnly = true;
        _view.OptionsView.ShowAutoFilterRow = true;
        _view.OptionsView.ShowGroupPanel = true;
        _view.OptionsView.ColumnAutoWidth = false;
        _view.OptionsView.EnableAppearanceEvenRow = true;
        _view.OptionsFind.AlwaysVisible = true;
        _view.OptionsFind.FindNullPrompt = "Depo kodu, adı veya konum ara...";
        _view.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";
        _view.Columns.AddRange(new[]
        {
            new GridColumn { FieldName = nameof(WarehouseDto.Code), Caption = "Depo Kodu", Width = 130, Visible = true },
            new GridColumn { FieldName = nameof(WarehouseDto.Name), Caption = "Depo Adı", Width = 240, Visible = true },
            new GridColumn { FieldName = nameof(WarehouseDto.ProjectName), Caption = "Şantiye", Width = 230, Visible = true },
            new GridColumn { FieldName = nameof(WarehouseDto.Location), Caption = "Konum", Width = 260, Visible = true }
        });
    }

    private void UpdateActionButtons()
    {
        bool hasProject = _sessionContext.ActiveProjectId.HasValue;
        _addButton.Enabled = CanManage && hasProject;
        _editButton.Enabled = CanManage && hasProject && SelectedWarehouse != null;
        _deleteButton.Enabled = CanManage && hasProject && SelectedWarehouse != null;
        _exportButton.Enabled = hasProject;
    }

    private async Task AddWarehouseAsync()
    {
        if (!CanManage || _sessionContext.ActiveProjectId is not int projectId)
        {
            ShowWarning("Depo eklemek için yetkili kullanıcıyla aktif şantiye seçiniz.");
            return;
        }
        var projects = await _projectService.GetAllProjectsAsync();
        using var dialog = new WarehouseEditDialog(projects, projectId: projectId);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        try
        {
            await _warehouseService.CreateWarehouseAsync(dialog.CreateDto);
            await SafeRefreshAsync();
            ShowInfo("Depo kaydı oluşturuldu.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Depo eklenirken hata oluştu.");
        }
    }

    private async Task EditWarehouseAsync()
    {
        if (!CanManage || SelectedWarehouse is not { } warehouse)
        {
            ShowWarning("Düzenlemek için yetkili kullanıcıyla depo seçiniz.");
            return;
        }
        var projects = await _projectService.GetAllProjectsAsync();
        using var dialog = new WarehouseEditDialog(projects, warehouse.ProjectId, warehouse);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        try
        {
            await _warehouseService.UpdateWarehouseAsync(dialog.UpdateDto(warehouse.Id, warehouse.ManagerEmployeeId));
            await SafeRefreshAsync();
            ShowInfo("Depo kaydı güncellendi.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Depo güncellenirken hata oluştu.");
        }
    }

    private async Task DeleteWarehouseAsync()
    {
        if (!CanManage || SelectedWarehouse is not { } warehouse)
        {
            ShowWarning("Silmek için yetkili kullanıcıyla depo seçiniz.");
            return;
        }
        if (!ConfirmAction($"'{warehouse.Name}' deposu silinsin mi?", "Depo Silme Onayı"))
        {
            return;
        }
        try
        {
            await _warehouseService.DeleteWarehouseAsync(warehouse.Id);
            await SafeRefreshAsync();
        }
        catch (Exception ex)
        {
            HandleException(ex, "Depo silinirken hata oluştu.");
        }
    }

    private void ExportToExcel()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Excel Dosyası Olarak Kaydet",
            Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
            FileName = $"Depolar_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        try
        {
            _view.ExportToXlsx(dialog.FileName);
            ShowInfo("Depo listesi Excel dosyasına aktarıldı.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Excel aktarımı sırasında hata oluştu.");
        }
    }

    private sealed class WarehouseEditDialog : XtraForm
    {
        private readonly TextEdit _code = new();
        private readonly TextEdit _name = new();
        private readonly TextEdit _location = new();
        private readonly ComboBoxEdit _project = new();
        private readonly IReadOnlyList<ProjectDto> _projects;
        private readonly WarehouseDto? _existing;

        public WarehouseEditDialog(IReadOnlyList<ProjectDto> projects, int? projectId, WarehouseDto? existing = null)
        {
            _projects = projects;
            _existing = existing;
            Text = existing == null ? "Yeni Depo" : "Depo Düzenle";
            ClientSize = new Size(520, 300);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;

            _code.Text = existing?.Code ?? string.Empty;
            _name.Text = existing?.Name ?? string.Empty;
            _location.Text = existing?.Location ?? string.Empty;
            _project.Properties.Items.Add("Merkez Depo");
            _project.Properties.Items.AddRange(projects.Select(item => $"{item.ProjectCode} - {item.Name}").ToArray());
            int selectedProjectIndex = projectId.HasValue ? projects.ToList().FindIndex(item => item.Id == projectId.Value) + 1 : 0;
            _project.SelectedIndex = selectedProjectIndex >= 0 ? selectedProjectIndex : 0;

            var layout = new DevExpress.XtraLayout.LayoutControl { Dock = DockStyle.Fill };
            layout.AddItem("Depo Kodu *", _code);
            layout.AddItem("Depo Adı *", _name);
            layout.AddItem("Şantiye", _project);
            layout.AddItem("Konum", _location);
            var save = new SimpleButton { Text = "Kaydet", Dock = DockStyle.Right, Width = 90 };
            var cancel = new SimpleButton { Text = "İptal", Dock = DockStyle.Right, Width = 90, DialogResult = DialogResult.Cancel };
            var buttons = new PanelControl { Dock = DockStyle.Bottom, Height = 44 };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(save);
            Controls.Add(layout);
            Controls.Add(buttons);
            save.Click += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(_code.Text) || string.IsNullOrWhiteSpace(_name.Text) || _project.SelectedIndex < 0)
                {
                    XtraMessageBox.Show(this, "Depo kodu, adı ve şantiye seçimini kontrol ediniz.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };
            AcceptButton = save;
            CancelButton = cancel;
        }

        public CreateWarehouseDto CreateDto => new(
            _code.Text,
            _name.Text,
            GetSelectedProjectId(),
            _location.Text,
            null);

        public UpdateWarehouseDto UpdateDto(int id, int? managerEmployeeId) => new(
            id,
            _code.Text,
            _name.Text,
            GetSelectedProjectId(),
            _location.Text,
            managerEmployeeId);

        private int? GetSelectedProjectId()
        {
            return _project.SelectedIndex == 0 ? null : _projects[_project.SelectedIndex - 1].Id;
        }
    }
}
