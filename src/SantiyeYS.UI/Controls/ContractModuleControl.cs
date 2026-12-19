using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Services;
using SantiyeYS.Core.Enums;

namespace SantiyeYS.UI.Controls;

/// <summary>
/// Aktif şantiyenin taşeron sözleşmelerini ve sözleşme poz kalemlerini yönetir.
/// </summary>
public class ContractModuleControl : BaseModuleControl
{
    private readonly IContractService _contractService;
    private readonly ISubcontractorService _subcontractorService;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;
    private readonly GridControl _contractsGrid = new();
    private readonly GridView _contractsView;
    private readonly GridControl _itemsGrid = new();
    private readonly GridView _itemsView;
    private readonly LabelControl _messageLabel = new();
    private readonly SimpleButton _addContractButton = new() { Text = "Yeni Sözleşme" };
    private readonly SimpleButton _editContractButton = new() { Text = "Sözleşme Düzenle" };
    private readonly SimpleButton _deleteContractButton = new() { Text = "Sözleşme Sil" };
    private readonly SimpleButton _addItemButton = new() { Text = "Poz Ekle" };
    private readonly SimpleButton _editItemButton = new() { Text = "Poz Düzenle" };
    private readonly SimpleButton _deleteItemButton = new() { Text = "Poz Sil" };
    private readonly SimpleButton _exportContractsButton = new() { Text = "Sözleşmeleri Excel'e Aktar" };
    private readonly SimpleButton _exportItemsButton = new() { Text = "Pozları Excel'e Aktar" };
    private IReadOnlyList<SubcontractorDto> _subcontractors = Array.Empty<SubcontractorDto>();

    public ContractModuleControl(
        IContractService contractService,
        ISubcontractorService subcontractorService,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService)
    {
        _contractService = contractService ?? throw new ArgumentNullException(nameof(contractService));
        _subcontractorService = subcontractorService ?? throw new ArgumentNullException(nameof(subcontractorService));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
        _contractsView = new GridView(_contractsGrid);
        _itemsView = new GridView(_itemsGrid);

        ModuleTitle = "Taşeron Sözleşmeleri";
        ConfigureGrids();
        var toolbar = BuildToolbar();
        var split = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = true, SplitterPosition = 330 };
        split.Panel1.Controls.Add(_contractsGrid);
        split.Panel2.Controls.Add(_itemsGrid);
        _contractsGrid.Dock = DockStyle.Fill;
        _itemsGrid.Dock = DockStyle.Fill;

        Controls.Add(split);
        Controls.Add(toolbar);
        _contractsGrid.BringToFront();

        _addContractButton.Click += async (_, _) => await AddContractAsync();
        _editContractButton.Click += async (_, _) => await EditContractAsync();
        _deleteContractButton.Click += async (_, _) => await DeleteContractAsync();
        _addItemButton.Click += async (_, _) => await AddItemAsync();
        _editItemButton.Click += async (_, _) => await EditItemAsync();
        _deleteItemButton.Click += async (_, _) => await DeleteItemAsync();
        _exportContractsButton.Click += (_, _) => ExportGrid(_contractsView, "Sozlesmeler");
        _exportItemsButton.Click += (_, _) => ExportGrid(_itemsView, "Sozlesme_Pozlari");
        _contractsView.FocusedRowChanged += (_, _) => ShowSelectedContractItems();
        _itemsView.FocusedRowChanged += (_, _) => UpdateActionButtons();

        _sessionContext.ActiveProjectChanged += OnActiveProjectChanged;
        Disposed += (_, _) => _sessionContext.ActiveProjectChanged -= OnActiveProjectChanged;
        Load += async (_, _) => await SafeRefreshAsync();
    }

    private bool CanManage => _sessionContext.CurrentRole is { } role &&
                              _authorizationService.CanManageSubcontractorsAndContracts(role);

    private ContractDto? SelectedContract => _contractsView.GetFocusedRow() as ContractDto;
    private ContractItemDto? SelectedItem => _itemsView.GetFocusedRow() as ContractItemDto;

    private Control BuildToolbar()
    {
        foreach (var button in new[]
                 {
                     _addContractButton, _editContractButton, _deleteContractButton,
                     _addItemButton, _editItemButton, _deleteItemButton,
                     _exportContractsButton, _exportItemsButton
                 })
        {
            button.Width = 138;
        }
        _messageLabel.Width = 300;
        _messageLabel.AutoSizeMode = LabelAutoSizeMode.None;

        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(6, 6, 6, 0),
            WrapContents = false,
            AutoScroll = true
        };
        panel.Controls.AddRange(new Control[]
        {
            _addContractButton, _editContractButton, _deleteContractButton,
            _addItemButton, _editItemButton, _deleteItemButton,
            _exportContractsButton, _exportItemsButton, _messageLabel
        });
        UpdateActionButtons();
        return panel;
    }

    private void ConfigureGrids()
    {
        ConfigureGrid(_contractsGrid, _contractsView, "Sözleşme numarası, firma veya başlık ara...");
        _contractsView.Columns.AddRange(new[]
        {
            new GridColumn { FieldName = nameof(ContractDto.ContractNumber), Caption = "Sözleşme No", Width = 130, Visible = true },
            new GridColumn { FieldName = nameof(ContractDto.Title), Caption = "Başlık", Width = 230, Visible = true },
            new GridColumn { FieldName = nameof(ContractDto.SubcontractorName), Caption = "Taşeron", Width = 190, Visible = true },
            new GridColumn { FieldName = nameof(ContractDto.TotalAmount), Caption = "Sözleşme Bedeli (TL)", Width = 150, Visible = true, DisplayFormat = { FormatType = DevExpress.Utils.FormatType.Numeric, FormatString = "N2" } },
            new GridColumn { FieldName = nameof(ContractDto.StartDate), Caption = "Başlangıç", Width = 100, Visible = true, DisplayFormat = { FormatType = DevExpress.Utils.FormatType.DateTime, FormatString = "dd.MM.yyyy" } },
            new GridColumn { FieldName = nameof(ContractDto.EndDate), Caption = "Bitiş", Width = 100, Visible = true, DisplayFormat = { FormatType = DevExpress.Utils.FormatType.DateTime, FormatString = "dd.MM.yyyy" } },
            new GridColumn { FieldName = nameof(ContractDto.Status), Caption = "Durum", Width = 110, Visible = true }
        });
        ConfigureGrid(_itemsGrid, _itemsView, "Poz no veya iş tanımı ara...");
        _itemsView.Columns.AddRange(new[]
        {
            new GridColumn { FieldName = nameof(ContractItemDto.PozNo), Caption = "Poz No", Width = 110, Visible = true },
            new GridColumn { FieldName = nameof(ContractItemDto.Description), Caption = "İş Tanımı", Width = 250, Visible = true },
            new GridColumn { FieldName = nameof(ContractItemDto.Unit), Caption = "Birim", Width = 80, Visible = true },
            NumericColumn(nameof(ContractItemDto.Quantity), "Sözleşme Miktarı", 130),
            NumericColumn(nameof(ContractItemDto.UnitPrice), "Birim Fiyat (TL)", 130),
            NumericColumn(nameof(ContractItemDto.TotalPrice), "Toplam (TL)", 130)
        });
        _itemsGrid.DataSource = null;
    }

    private static void ConfigureGrid(GridControl control, GridView view, string searchPrompt)
    {
        control.MainView = view;
        view.OptionsBehavior.Editable = false;
        view.OptionsBehavior.ReadOnly = true;
        view.OptionsView.ShowAutoFilterRow = true;
        view.OptionsView.ShowGroupPanel = true;
        view.OptionsView.ShowFooter = true;
        view.OptionsView.ColumnAutoWidth = false;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.OptionsFind.AlwaysVisible = true;
        view.OptionsFind.FindNullPrompt = searchPrompt;
        view.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";
    }

    private static GridColumn NumericColumn(string fieldName, string caption, int width)
    {
        return new GridColumn
        {
            FieldName = fieldName,
            Caption = caption,
            Width = width,
            Visible = true,
            DisplayFormat = { FormatType = DevExpress.Utils.FormatType.Numeric, FormatString = "N2" }
        };
    }

    private async void OnActiveProjectChanged(object? sender, EventArgs e) => await SafeRefreshAsync();

    public override async Task RefreshDataAsync()
    {
        if (_sessionContext.ActiveProjectId is not int projectId)
        {
            _contractsGrid.DataSource = null;
            _itemsGrid.DataSource = null;
            _messageLabel.Text = "Sözleşmeleri görüntülemek için aktif şantiye seçiniz.";
            UpdateActionButtons();
            return;
        }

        _subcontractors = await _subcontractorService.GetAllSubcontractorsAsync();
        _contractsGrid.DataSource = await _contractService.GetContractsByProjectAsync(projectId);
        _contractsView.BestFitColumns();
        ShowSelectedContractItems();
        _messageLabel.Text = $"Şantiye: {_sessionContext.ActiveProjectName}";
    }

    private void ShowSelectedContractItems()
    {
        var selected = SelectedContract;
        _itemsGrid.DataSource = selected?.Items;
        _itemsView.BestFitColumns();
        UpdateActionButtons();
    }

    private void UpdateActionButtons()
    {
        bool hasContract = SelectedContract != null;
        bool hasItem = SelectedItem != null;
        bool hasProject = _sessionContext.ActiveProjectId.HasValue;
        _addContractButton.Enabled = CanManage && hasProject;
        _editContractButton.Enabled = CanManage && hasContract;
        _deleteContractButton.Enabled = CanManage && hasContract;
        _addItemButton.Enabled = CanManage && hasContract;
        _editItemButton.Enabled = CanManage && hasItem;
        _deleteItemButton.Enabled = CanManage && hasItem;
        _exportContractsButton.Enabled = hasProject;
        _exportItemsButton.Enabled = hasContract;
    }

    private async Task AddContractAsync()
    {
        if (!CanManage)
        {
            ShowWarning("Sözleşme oluşturma yetkiniz bulunmamaktadır.");
            return;
        }
        if (_sessionContext.ActiveProjectId is not int projectId)
        {
            ShowWarning("Sözleşme oluşturmak için önce aktif şantiye seçiniz.");
            return;
        }

        _subcontractors = await _subcontractorService.GetAllSubcontractorsAsync();
        var activeSubcontractors = _subcontractors.Where(item => item.IsActive).ToList();
        if (activeSubcontractors.Count == 0)
        {
            ShowWarning("Sözleşme oluşturmak için önce aktif bir taşeron kaydı ekleyiniz.");
            return;
        }

        using var dialog = new ContractEditDialog(activeSubcontractors);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            await _contractService.CreateContractAsync(dialog.CreateDto(projectId));
            await SafeRefreshAsync();
            ShowInfo("Sözleşme ve poz kalemleri oluşturuldu.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Sözleşme oluşturulurken hata oluştu.");
        }
    }

    private async Task EditContractAsync()
    {
        if (!CanManage)
        {
            ShowWarning("Sözleşme düzenleme yetkiniz bulunmamaktadır.");
            return;
        }
        if (SelectedContract is not { } contract)
        {
            ShowWarning("Düzenlemek için sözleşme seçiniz.");
            return;
        }

        using var dialog = new ContractEditDialog(_subcontractors.Where(item => item.IsActive).ToList(), contract);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            await _contractService.UpdateContractAsync(dialog.UpdateDto);
            await SafeRefreshAsync();
            ShowInfo("Sözleşme güncellendi.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Sözleşme güncellenirken hata oluştu.");
        }
    }

    private async Task DeleteContractAsync()
    {
        if (!CanManage || SelectedContract is not { } contract)
        {
            ShowWarning("Silmek için yetkili kullanıcıyla bir sözleşme seçiniz.");
            return;
        }
        if (!ConfirmAction($"'{contract.ContractNumber} - {contract.Title}' sözleşmesi silinsin mi? Hakedişi olan sözleşmeler silinemez.", "Sözleşme Silme Onayı"))
        {
            return;
        }

        try
        {
            await _contractService.DeleteContractAsync(contract.Id);
            await SafeRefreshAsync();
            ShowInfo("Sözleşme silindi.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Sözleşme silinirken hata oluştu.");
        }
    }

    private async Task AddItemAsync()
    {
        if (!CanManage || SelectedContract is not { } contract)
        {
            ShowWarning("Poz kalemi eklemek için yetkili kullanıcıyla bir sözleşme seçiniz.");
            return;
        }

        using var dialog = new ContractItemEditDialog();
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            await _contractService.AddContractItemAsync(contract.Id, dialog.CreateDto);
            await SafeRefreshAsync();
        }
        catch (Exception ex)
        {
            HandleException(ex, "Sözleşme poz kalemi eklenirken hata oluştu.");
        }
    }

    private async Task EditItemAsync()
    {
        if (!CanManage || SelectedItem is not { } item)
        {
            ShowWarning("Düzenlemek için poz kalemi seçiniz.");
            return;
        }

        using var dialog = new ContractItemEditDialog(item);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            await _contractService.UpdateContractItemAsync(dialog.UpdateDto(item.Id));
            await SafeRefreshAsync();
        }
        catch (Exception ex)
        {
            HandleException(ex, "Sözleşme poz kalemi güncellenirken hata oluştu.");
        }
    }

    private async Task DeleteItemAsync()
    {
        if (!CanManage || SelectedItem is not { } item)
        {
            ShowWarning("Silmek için poz kalemi seçiniz.");
            return;
        }
        if (!ConfirmAction($"'{item.PozNo}' poz numaralı kalem silinsin mi?", "Poz Silme Onayı"))
        {
            return;
        }

        try
        {
            await _contractService.DeleteContractItemAsync(item.Id);
            await SafeRefreshAsync();
        }
        catch (Exception ex)
        {
            HandleException(ex, "Sözleşme poz kalemi silinirken hata oluştu.");
        }
    }

    private void ExportGrid(GridView view, string filePrefix)
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Excel Dosyası Olarak Kaydet",
            Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
            FileName = $"{filePrefix}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        try
        {
            view.ExportToXlsx(dialog.FileName);
            ShowInfo("Tablo Excel dosyasına aktarıldı.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Excel aktarımı sırasında hata oluştu.");
        }
    }

    private sealed class ContractEditDialog : XtraForm
    {
        private readonly ContractDto? _existing;
        private readonly LookUpEdit _subcontractorLookup = new();
        private readonly LookUpEdit _statusLookup = new();
        private readonly TextEdit _number = new();
        private readonly TextEdit _title = new();
        private readonly DateEdit _startDate = new();
        private readonly DateEdit _endDate = new();
        private readonly SpinEdit _retention = new();
        private readonly BindingList<ContractItemEntry> _items = new();
        private readonly GridView _itemsView;

        public ContractEditDialog(IReadOnlyList<SubcontractorDto> subcontractors, ContractDto? existing = null)
        {
            _existing = existing;
            Text = existing == null ? "Yeni Sözleşme" : "Sözleşme Düzenle";
            ClientSize = new Size(780, existing == null ? 610 : 360);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;

            _subcontractorLookup.Properties.DataSource = subcontractors;
            _subcontractorLookup.Properties.DisplayMember = nameof(SubcontractorDto.CompanyName);
            _subcontractorLookup.Properties.ValueMember = nameof(SubcontractorDto.Id);
            _subcontractorLookup.Properties.ShowHeader = false;
            _subcontractorLookup.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(nameof(SubcontractorDto.CompanyName), "Taşeron"));
            _subcontractorLookup.EditValue = existing?.SubcontractorId;

            var statuses = Enum.GetValues<ContractStatus>().Select(status => new ContractStatusOption((int)status, status.ToString())).ToList();
            _statusLookup.Properties.DataSource = statuses;
            _statusLookup.Properties.DisplayMember = nameof(ContractStatusOption.Name);
            _statusLookup.Properties.ValueMember = nameof(ContractStatusOption.Id);
            _statusLookup.Properties.ShowHeader = false;
            _statusLookup.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(nameof(ContractStatusOption.Name), "Durum"));
            _statusLookup.EditValue = (int)(existing?.Status ?? ContractStatus.Taslak);

            _startDate.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
            _startDate.DateTime = existing?.StartDate ?? DateTime.Today;
            _endDate.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
            _endDate.DateTime = existing?.EndDate ?? DateTime.Today.AddMonths(6);
            _retention.Properties.MinValue = 0m;
            _retention.Properties.MaxValue = 100m;
            _retention.Properties.Increment = 0.5m;
            _retention.Value = existing?.RetentionRate ?? 5m;
            _number.Text = existing?.ContractNumber;
            _title.Text = existing?.Title;

            var layout = new DevExpress.XtraLayout.LayoutControl { Dock = DockStyle.Fill };
            layout.AddItem("Sözleşme No *", _number);
            layout.AddItem("Başlık *", _title);
            layout.AddItem("Taşeron *", _subcontractorLookup);
            layout.AddItem("Başlangıç", _startDate);
            layout.AddItem("Bitiş", _endDate);
            layout.AddItem("Teminat Kesintisi (%)", _retention);
            layout.AddItem("Durum", _statusLookup);

            if (existing == null)
            {
                var itemsGrid = new GridControl();
                _itemsView = new GridView(itemsGrid);
                itemsGrid.MainView = _itemsView;
                itemsGrid.DataSource = _items;
                _itemsView.OptionsView.ShowGroupPanel = false;
                _itemsView.OptionsView.ColumnAutoWidth = false;
                _itemsView.OptionsBehavior.Editable = true;
                _itemsView.Columns.AddRange(new[]
                {
                    new GridColumn { FieldName = nameof(ContractItemEntry.PozNo), Caption = "Poz No", Width = 90, Visible = true },
                    new GridColumn { FieldName = nameof(ContractItemEntry.Description), Caption = "İş Tanımı", Width = 220, Visible = true },
                    new GridColumn { FieldName = nameof(ContractItemEntry.Unit), Caption = "Birim", Width = 75, Visible = true },
                    new GridColumn { FieldName = nameof(ContractItemEntry.Quantity), Caption = "Miktar", Width = 90, Visible = true },
                    new GridColumn { FieldName = nameof(ContractItemEntry.UnitPrice), Caption = "Birim Fiyat", Width = 100, Visible = true }
                });
                var addItem = new SimpleButton { Text = "Poz Satırı Ekle", Dock = DockStyle.Top, Height = 32 };
                var removeItem = new SimpleButton { Text = "Seçili Satırı Sil", Dock = DockStyle.Top, Height = 32 };
                addItem.Click += (_, _) => _items.Add(new ContractItemEntry());
                removeItem.Click += (_, _) =>
                {
                    if (_itemsView.GetFocusedRow() is ContractItemEntry entry)
                    {
                        _items.Remove(entry);
                    }
                };
                var itemPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 36 };
                itemPanel.Controls.Add(removeItem);
                itemPanel.Controls.Add(addItem);
                var itemContainer = new PanelControl { Dock = DockStyle.Fill };
                itemContainer.Controls.Add(itemsGrid);
                itemContainer.Controls.Add(itemPanel);
                var itemLayout = layout.AddItem("Poz Kalemleri", itemContainer);
                itemLayout.SizeConstraintsType = DevExpress.XtraLayout.SizeConstraintsType.Custom;
                itemLayout.MinSize = new Size(100, 180);
                itemLayout.MaxSize = new Size(0, 220);
                _itemsView.InitNewRow += (_, e) =>
                {
                    if (_itemsView.GetRow(e.RowHandle) is ContractItemEntry entry)
                    {
                        entry.Quantity = 1m;
                        entry.UnitPrice = 1m;
                    }
                };
            }
            else
            {
                _itemsView = new GridView();
            }

            var save = new SimpleButton { Text = "Kaydet", Dock = DockStyle.Right, Width = 90 };
            var cancel = new SimpleButton { Text = "İptal", Dock = DockStyle.Right, Width = 90, DialogResult = DialogResult.Cancel };
            var buttonPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 44 };
            buttonPanel.Controls.Add(cancel);
            buttonPanel.Controls.Add(save);
            Controls.Add(layout);
            Controls.Add(buttonPanel);

            save.Click += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(_number.Text) || string.IsNullOrWhiteSpace(_title.Text) ||
                    _subcontractorLookup.EditValue is not int || _statusLookup.EditValue is not int)
                {
                    XtraMessageBox.Show(this, "Sözleşme numarası, başlık ve taşeron seçimi zorunludur.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (_existing == null)
                {
                    _itemsView.PostEditor();
                    _itemsView.UpdateCurrentRow();
                    if (_items.Count == 0)
                    {
                        XtraMessageBox.Show(this, "Sözleşmeye en az bir poz kalemi ekleyiniz.", "Eksik Poz Kalemi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }
                DialogResult = DialogResult.OK;
                Close();
            };
            AcceptButton = save;
            CancelButton = cancel;
        }

        public CreateContractDto CreateDto(int projectId) => new(
            projectId,
            (int)_subcontractorLookup.EditValue,
            _number.Text,
            _title.Text,
            _startDate.DateTime,
            _endDate.DateTime,
            (ContractStatus)(int)_statusLookup.EditValue,
            _retention.Value,
            _items.Select(item => new CreateContractItemDto(item.PozNo, item.Description, item.Unit, item.Quantity, item.UnitPrice)).ToList());

        public UpdateContractDto UpdateDto => new(
            _existing!.Id,
            _number.Text,
            _title.Text,
            _startDate.DateTime,
            _endDate.DateTime,
            (ContractStatus)(int)_statusLookup.EditValue,
            _retention.Value);

        private sealed record ContractStatusOption(int Id, string Name);
    }

    private sealed class ContractItemEditDialog : XtraForm
    {
        private readonly ContractItemDto? _existing;
        private readonly TextEdit _pozNo = new();
        private readonly TextEdit _description = new();
        private readonly TextEdit _unit = new();
        private readonly SpinEdit _quantity = new();
        private readonly SpinEdit _unitPrice = new();

        public ContractItemEditDialog(ContractItemDto? existing = null)
        {
            _existing = existing;
            Text = existing == null ? "Yeni Poz Kalemi" : "Poz Kalemi Düzenle";
            ClientSize = new Size(500, 300);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;

            _pozNo.Text = existing?.PozNo;
            _description.Text = existing?.Description;
            _unit.Text = existing?.Unit;
            _quantity.Properties.MinValue = 0m;
            _quantity.Properties.MaxValue = 100000000m;
            _quantity.Value = existing?.Quantity ?? 1m;
            _unitPrice.Properties.MinValue = 0m;
            _unitPrice.Properties.MaxValue = 100000000m;
            _unitPrice.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            _unitPrice.Properties.DisplayFormat.FormatString = "N2";
            _unitPrice.Value = existing?.UnitPrice ?? 1m;

            var layout = new DevExpress.XtraLayout.LayoutControl { Dock = DockStyle.Fill };
            layout.AddItem("Poz No *", _pozNo);
            layout.AddItem("İş Tanımı *", _description);
            layout.AddItem("Birim *", _unit);
            layout.AddItem("Miktar *", _quantity);
            layout.AddItem("Birim Fiyat (TL) *", _unitPrice);
            var save = new SimpleButton { Text = "Kaydet", Dock = DockStyle.Right, Width = 90 };
            var cancel = new SimpleButton { Text = "İptal", Dock = DockStyle.Right, Width = 90, DialogResult = DialogResult.Cancel };
            var buttonPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 44 };
            buttonPanel.Controls.Add(cancel);
            buttonPanel.Controls.Add(save);
            Controls.Add(layout);
            Controls.Add(buttonPanel);
            save.Click += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(_pozNo.Text) || string.IsNullOrWhiteSpace(_description.Text) || string.IsNullOrWhiteSpace(_unit.Text))
                {
                    XtraMessageBox.Show(this, "Poz no, iş tanımı ve birim alanlarını doldurunuz.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };
            AcceptButton = save;
            CancelButton = cancel;
        }

        public CreateContractItemDto CreateDto => new(_pozNo.Text, _description.Text, _unit.Text, _quantity.Value, _unitPrice.Value);

        public UpdateContractItemDto UpdateDto(int id) => new(id, _pozNo.Text, _description.Text, _unit.Text, _quantity.Value, _unitPrice.Value);
    }

    private sealed class ContractItemEntry
    {
        public string PozNo { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Unit { get; set; } = "Adet";
        public decimal Quantity { get; set; } = 1m;
        public decimal UnitPrice { get; set; } = 1m;
    }
}
