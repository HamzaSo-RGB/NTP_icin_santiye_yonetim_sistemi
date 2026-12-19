using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Services;
using SantiyeYS.Core.Enums;
using SantiyeYS.UI.Helpers;

namespace SantiyeYS.UI.Controls;

/// <summary>
/// Satın alma siparişlerini, tedarikçileri ve kısmi teslim alımlarını yönetir.
/// </summary>
public sealed class PurchaseOrderModuleControl : BaseModuleControl
{
    private readonly IPurchaseOrderService _orderService;
    private readonly ISupplierService _supplierService;
    private readonly IWarehouseService _warehouseService;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;
    private readonly GridControl _ordersGrid = new();
    private readonly GridView _ordersView;
    private readonly GridControl _itemsGrid = new();
    private readonly GridView _itemsView;
    private readonly LabelControl _message = new();
    private readonly SimpleButton _receiveButton = new() { Text = "Teslim Alma" };
    private readonly SimpleButton _cancelButton = new() { Text = "Siparişi İptal Et" };
    private readonly SimpleButton _suppliersButton = new() { Text = "Tedarikçiler" };
    private readonly SimpleButton _exportOrdersButton = new() { Text = "Siparişleri Excel'e Aktar" };
    private readonly SimpleButton _exportItemsButton = new() { Text = "Kalemleri Excel'e Aktar" };

    public PurchaseOrderModuleControl(
        IPurchaseOrderService orderService,
        ISupplierService supplierService,
        IWarehouseService warehouseService,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService)
    {
        _orderService = orderService ?? throw new ArgumentNullException(nameof(orderService));
        _supplierService = supplierService ?? throw new ArgumentNullException(nameof(supplierService));
        _warehouseService = warehouseService ?? throw new ArgumentNullException(nameof(warehouseService));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
        _ordersView = new GridView(_ordersGrid);
        _itemsView = new GridView(_itemsGrid);
        ModuleTitle = "Satın Alma Siparişleri";
        ConfigureGrids();

        foreach (var button in new[] { _receiveButton, _cancelButton, _suppliersButton, _exportOrdersButton, _exportItemsButton })
        {
            button.Width = 155;
        }
        _message.Width = 250;
        _message.AutoSizeMode = LabelAutoSizeMode.None;
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 50,
            Padding = new Padding(6, 6, 6, 0),
            WrapContents = false,
            AutoScroll = true
        };
        toolbar.Controls.AddRange(new Control[] { _receiveButton, _cancelButton, _suppliersButton, _exportOrdersButton, _exportItemsButton, _message });
        var split = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = true, SplitterPosition = 330 };
        split.Panel1.Controls.Add(_ordersGrid);
        split.Panel2.Controls.Add(_itemsGrid);
        _ordersGrid.Dock = DockStyle.Fill;
        _itemsGrid.Dock = DockStyle.Fill;
        Controls.Add(split);
        Controls.Add(toolbar);
        split.BringToFront();

        _receiveButton.Click += async (_, _) => await ReceiveDeliveryAsync();
        _cancelButton.Click += async (_, _) => await CancelOrderAsync();
        _suppliersButton.Click += async (_, _) => await ManageSuppliersAsync();
        _exportOrdersButton.Click += (_, _) => ExportGrid(_ordersView, "Satinalma_Siparisleri");
        _exportItemsButton.Click += (_, _) => ExportGrid(_itemsView, "Siparis_Kalemleri");
        _ordersView.FocusedRowChanged += (_, _) => ShowSelectedOrder();
        _sessionContext.ActiveProjectChanged += OnActiveProjectChanged;
        Disposed += (_, _) => _sessionContext.ActiveProjectChanged -= OnActiveProjectChanged;
        Load += async (_, _) => await SafeRefreshAsync();
    }

    private bool CanManage => _sessionContext.CurrentRole is { } role && _authorizationService.CanManageInventory(role);
    private PurchaseOrderDto? SelectedOrder => _ordersView.GetFocusedRow() as PurchaseOrderDto;

    private async void OnActiveProjectChanged(object? sender, EventArgs e) => await SafeRefreshAsync();

    public override async Task RefreshDataAsync()
    {
        if (_sessionContext.ActiveProjectId is not int projectId)
        {
            _ordersGrid.DataSource = null;
            _itemsGrid.DataSource = null;
            _message.Text = "Satın alma siparişlerini görüntülemek için aktif şantiye seçiniz.";
            UpdateActionButtons();
            return;
        }
        _ordersGrid.DataSource = await _orderService.GetOrdersAsync(projectId);
        _ordersView.BestFitColumns();
        ShowSelectedOrder();
        _message.Text = $"Şantiye: {_sessionContext.ActiveProjectName}";
    }

    private void ConfigureGrids()
    {
        ConfigureGrid(_ordersGrid, _ordersView, "Sipariş no, tedarikçi veya durum ara...");
        _ordersView.Columns.AddRange(new[]
        {
            new GridColumn { FieldName = nameof(PurchaseOrderDto.OrderNumber), Caption = "Sipariş No", Width = 170, Visible = true },
            new GridColumn { FieldName = nameof(PurchaseOrderDto.RequestNumber), Caption = "Talep No", Width = 170, Visible = true },
            new GridColumn { FieldName = nameof(PurchaseOrderDto.SupplierName), Caption = "Tedarikçi", Width = 220, Visible = true },
            new GridColumn { FieldName = nameof(PurchaseOrderDto.OrderDate), Caption = "Sipariş Tarihi", Width = 120, Visible = true, DisplayFormat = { FormatType = DevExpress.Utils.FormatType.DateTime, FormatString = "dd.MM.yyyy" } },
            new GridColumn { FieldName = nameof(PurchaseOrderDto.ExpectedDeliveryDate), Caption = "Beklenen Teslim", Width = 130, Visible = true, DisplayFormat = { FormatType = DevExpress.Utils.FormatType.DateTime, FormatString = "dd.MM.yyyy" } },
            AmountColumn(nameof(PurchaseOrderDto.TotalAmount), "Sipariş Tutarı (TL)"),
            new GridColumn { FieldName = nameof(PurchaseOrderDto.Status), Caption = "Durum", Width = 130, Visible = true }
        });
        _ordersView.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Value is PurchaseOrderStatus status && e.Column.FieldName == nameof(PurchaseOrderDto.Status))
            {
                e.DisplayText = OrderStatusLabel(status);
            }
        };

        ConfigureGrid(_itemsGrid, _itemsView, "Malzeme veya kod ara...");
        _itemsView.Columns.AddRange(new[]
        {
            new GridColumn { FieldName = nameof(PurchaseOrderItemDto.MaterialCode), Caption = "Malzeme Kodu", Width = 130, Visible = true },
            new GridColumn { FieldName = nameof(PurchaseOrderItemDto.MaterialName), Caption = "Malzeme", Width = 230, Visible = true },
            AmountColumn(nameof(PurchaseOrderItemDto.Quantity), "Sipariş Miktarı"),
            AmountColumn(nameof(PurchaseOrderItemDto.DeliveredQuantity), "Teslim Alınan"),
            AmountColumn(nameof(PurchaseOrderItemDto.RemainingQuantity), "Kalan"),
            AmountColumn(nameof(PurchaseOrderItemDto.UnitPrice), "Birim Fiyat (TL)"),
            AmountColumn(nameof(PurchaseOrderItemDto.TotalPrice), "Toplam (TL)")
        });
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

    private static GridColumn AmountColumn(string fieldName, string caption)
    {
        return new GridColumn
        {
            FieldName = fieldName,
            Caption = caption,
            Width = 145,
            Visible = true,
            DisplayFormat = { FormatType = DevExpress.Utils.FormatType.Numeric, FormatString = "N2" }
        };
    }

    private void ShowSelectedOrder()
    {
        var order = SelectedOrder;
        _itemsGrid.DataSource = order?.Items;
        _itemsView.BestFitColumns();
        UpdateActionButtons();
    }

    private void UpdateActionButtons()
    {
        var order = SelectedOrder;
        bool open = order?.Status is PurchaseOrderStatus.TedarikciyeGonderildi or PurchaseOrderStatus.KismiTeslim;
        _receiveButton.Enabled = CanManage && open && order?.Items.Any(item => item.RemainingQuantity > 0) == true;
        _cancelButton.Enabled = CanManage && open;
        _suppliersButton.Enabled = CanManage;
        _exportOrdersButton.Enabled = _sessionContext.ActiveProjectId.HasValue;
        _exportItemsButton.Enabled = order != null;
    }

    private async Task ReceiveDeliveryAsync()
    {
        if (!CanManage || SelectedOrder is not { } order)
        {
            ShowWarning("Teslimat için yetkili kullanıcıyla açık sipariş seçiniz.");
            return;
        }
        if (order.Status is not (PurchaseOrderStatus.TedarikciyeGonderildi or PurchaseOrderStatus.KismiTeslim))
        {
            ShowWarning("Yalnızca açık veya kısmen teslim edilmiş siparişe teslimat alınabilir.");
            return;
        }
        var warehouses = await _warehouseService.GetWarehousesAsync(order.ProjectId);
        if (warehouses.Count == 0)
        {
            ShowWarning("Teslimat almadan önce bu şantiyeye depo tanımlayınız.");
            return;
        }
        using var dialog = new PurchaseDeliveryDialog(order, warehouses);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        try
        {
            await _orderService.ReceiveDeliveryAsync(dialog.CreateDto(order.Id));
            await SafeRefreshAsync();
            ShowInfo("Teslimat kaydedildi ve stok girişi oluşturuldu.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Sipariş teslimatı kaydedilirken hata oluştu.");
        }
    }

    private async Task CancelOrderAsync()
    {
        if (!CanManage || SelectedOrder is not { } order)
        {
            ShowWarning("İptal için yetkili kullanıcıyla açık sipariş seçiniz.");
            return;
        }
        if (!ConfirmAction($"'{order.OrderNumber}' siparişi iptal edilsin mi?", "Sipariş İptal Onayı"))
        {
            return;
        }
        try
        {
            await _orderService.ChangeOrderStatusAsync(order.Id, PurchaseOrderStatus.Iptal);
            await SafeRefreshAsync();
        }
        catch (Exception ex)
        {
            HandleException(ex, "Sipariş iptal edilirken hata oluştu.");
        }
    }

    private async Task ManageSuppliersAsync()
    {
        using var dialog = new SupplierManagementDialog(_supplierService, CanManage);
        dialog.ShowDialog(FindForm());
    }

    private void ExportGrid(GridView view, string prefix)
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Excel Dosyası Olarak Kaydet",
            Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
            FileName = $"{prefix}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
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

    private static string OrderStatusLabel(PurchaseOrderStatus status) => status switch
    {
        PurchaseOrderStatus.Taslak => "Taslak",
        PurchaseOrderStatus.TedarikciyeGonderildi => "Açık",
        PurchaseOrderStatus.KismiTeslim => "Kısmen Teslim",
        PurchaseOrderStatus.Tamamlandi => "Tamamlandı",
        _ => "İptal"
    };

    private sealed class SupplierManagementDialog : XtraForm
    {
        private readonly ISupplierService _supplierService;
        private readonly bool _canManage;
        private readonly GridControl _grid = new();
        private readonly GridView _view;
        private readonly SimpleButton _addButton = new() { Text = "Yeni Tedarikçi" };
        private readonly SimpleButton _editButton = new() { Text = "Düzenle" };
        private readonly SimpleButton _deleteButton = new() { Text = "Sil" };
        private readonly SimpleButton _exportButton = new() { Text = "Excel'e Aktar" };

        public SupplierManagementDialog(ISupplierService supplierService, bool canManage)
        {
            _supplierService = supplierService;
            _canManage = canManage;
            _view = new GridView(_grid);
            Text = "Tedarikçi Yönetimi";
            ClientSize = new Size(1100, 620);
            StartPosition = FormStartPosition.CenterParent;
            ConfigureGrid();

            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(6, 6, 6, 0), WrapContents = false };
            foreach (var button in new[] { _addButton, _editButton, _deleteButton, _exportButton })
            {
                button.Width = 130;
            }
            toolbar.Controls.AddRange(new Control[] { _addButton, _editButton, _deleteButton, _exportButton });
            _grid.Dock = DockStyle.Fill;
            Controls.Add(_grid);
            Controls.Add(toolbar);
            _grid.BringToFront();
            _addButton.Click += async (_, _) => await AddSupplierAsync();
            _editButton.Click += async (_, _) => await EditSupplierAsync();
            _deleteButton.Click += async (_, _) => await DeleteSupplierAsync();
            _exportButton.Click += (_, _) => ExportToExcel();
            _view.FocusedRowChanged += (_, _) => UpdateButtons();
            Load += async (_, _) => await RefreshAsync();
        }

        private SupplierDto? SelectedSupplier => _view.GetFocusedRow() as SupplierDto;

        private void ConfigureGrid()
        {
            _grid.MainView = _view;
            _view.OptionsBehavior.Editable = false;
            _view.OptionsBehavior.ReadOnly = true;
            _view.OptionsView.ShowAutoFilterRow = true;
            _view.OptionsView.ShowGroupPanel = true;
            _view.OptionsView.ColumnAutoWidth = false;
            _view.OptionsFind.AlwaysVisible = true;
            _view.OptionsFind.FindNullPrompt = "Firma, yetkili veya vergi no ara...";
            _view.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";
            _view.Columns.AddRange(new[]
            {
                new GridColumn { FieldName = nameof(SupplierDto.CompanyName), Caption = "Ticari Unvan", Width = 230, Visible = true },
                new GridColumn { FieldName = nameof(SupplierDto.ContactPerson), Caption = "Yetkili", Width = 150, Visible = true },
                new GridColumn { FieldName = nameof(SupplierDto.PhoneNumber), Caption = "Telefon", Width = 140, Visible = true },
                new GridColumn { FieldName = nameof(SupplierDto.Email), Caption = "E-posta", Width = 200, Visible = true },
                new GridColumn { FieldName = nameof(SupplierDto.TaxNumber), Caption = "Vergi No", Width = 120, Visible = true },
                new GridColumn { FieldName = nameof(SupplierDto.TaxOffice), Caption = "Vergi Dairesi", Width = 140, Visible = true },
                new GridColumn { FieldName = nameof(SupplierDto.Address), Caption = "Adres", Width = 250, Visible = true }
            });
        }

        private async Task RefreshAsync()
        {
            try
            {
                _grid.DataSource = await _supplierService.GetSuppliersAsync();
                _view.BestFitColumns();
                UpdateButtons();
            }
            catch (Exception ex)
            {
                ExceptionHandler.Handle(ex, "Tedarikçiler yüklenirken hata oluştu.");
            }
        }

        private void UpdateButtons()
        {
            _addButton.Enabled = _canManage;
            _editButton.Enabled = _canManage && SelectedSupplier != null;
            _deleteButton.Enabled = _canManage && SelectedSupplier != null;
        }

        private async Task AddSupplierAsync()
        {
            using var form = new SupplierEditDialog();
            if (form.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }
            try
            {
                await _supplierService.CreateSupplierAsync(form.CreateDto);
                await RefreshAsync();
            }
            catch (Exception ex)
            {
                ExceptionHandler.Handle(ex, "Tedarikçi eklenirken hata oluştu.");
            }
        }

        private async Task EditSupplierAsync()
        {
            if (SelectedSupplier is not { } supplier)
            {
                return;
            }
            using var form = new SupplierEditDialog(supplier);
            if (form.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }
            try
            {
                await _supplierService.UpdateSupplierAsync(form.UpdateDto(supplier.Id));
                await RefreshAsync();
            }
            catch (Exception ex)
            {
                ExceptionHandler.Handle(ex, "Tedarikçi güncellenirken hata oluştu.");
            }
        }

        private async Task DeleteSupplierAsync()
        {
            if (SelectedSupplier is not { } supplier || XtraMessageBox.Show(this, $"'{supplier.CompanyName}' tedarikçisi silinsin mi?", "Silme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }
            try
            {
                await _supplierService.DeleteSupplierAsync(supplier.Id);
                await RefreshAsync();
            }
            catch (Exception ex)
            {
                ExceptionHandler.Handle(ex, "Tedarikçi silinirken hata oluştu.");
            }
        }

        private void ExportToExcel()
        {
            using var dialog = new SaveFileDialog { Filter = "Excel Dosyası (*.xlsx)|*.xlsx", FileName = $"Tedarikciler_{DateTime.Now:yyyyMMdd_HHmm}.xlsx" };
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }
            try
            {
                _view.ExportToXlsx(dialog.FileName);
            }
            catch (Exception ex)
            {
                ExceptionHandler.Handle(ex, "Tedarikçi Excel aktarımında hata oluştu.");
            }
        }
    }

    private sealed class SupplierEditDialog : XtraForm
    {
        private readonly TextEdit _company = new();
        private readonly TextEdit _contact = new();
        private readonly TextEdit _phone = new();
        private readonly TextEdit _email = new();
        private readonly TextEdit _taxNumber = new();
        private readonly TextEdit _taxOffice = new();
        private readonly MemoEdit _address = new();

        public SupplierEditDialog(SupplierDto? supplier = null)
        {
            Text = supplier == null ? "Yeni Tedarikçi" : "Tedarikçi Düzenle";
            ClientSize = new Size(560, 460);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            _company.Text = supplier?.CompanyName ?? string.Empty;
            _contact.Text = supplier?.ContactPerson ?? string.Empty;
            _phone.Text = supplier?.PhoneNumber ?? string.Empty;
            _email.Text = supplier?.Email ?? string.Empty;
            _taxNumber.Text = supplier?.TaxNumber ?? string.Empty;
            _taxOffice.Text = supplier?.TaxOffice ?? string.Empty;
            _address.Text = supplier?.Address ?? string.Empty;

            var layout = new DevExpress.XtraLayout.LayoutControl { Dock = DockStyle.Fill };
            layout.AddItem("Ticari Unvan *", _company);
            layout.AddItem("Yetkili Kişi *", _contact);
            layout.AddItem("Telefon *", _phone);
            layout.AddItem("E-posta", _email);
            layout.AddItem("Vergi No", _taxNumber);
            layout.AddItem("Vergi Dairesi", _taxOffice);
            layout.AddItem("Adres", _address);
            var save = new SimpleButton { Text = "Kaydet", Dock = DockStyle.Right, Width = 90 };
            var cancel = new SimpleButton { Text = "İptal", Dock = DockStyle.Right, Width = 90, DialogResult = DialogResult.Cancel };
            var buttons = new PanelControl { Dock = DockStyle.Bottom, Height = 44 };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(save);
            Controls.Add(layout);
            Controls.Add(buttons);
            save.Click += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(_company.Text) || string.IsNullOrWhiteSpace(_contact.Text) || string.IsNullOrWhiteSpace(_phone.Text))
                {
                    XtraMessageBox.Show(this, "Unvan, yetkili ve telefon alanları zorunludur.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };
            AcceptButton = save;
            CancelButton = cancel;
        }

        public CreateSupplierDto CreateDto => new(_company.Text, _contact.Text, _phone.Text, _email.Text, _taxNumber.Text, _taxOffice.Text, _address.Text);
        public UpdateSupplierDto UpdateDto(int id) => new(id, _company.Text, _contact.Text, _phone.Text, _email.Text, _taxNumber.Text, _taxOffice.Text, _address.Text);
    }

    private sealed class PurchaseDeliveryDialog : XtraForm
    {
        private readonly PurchaseOrderDto _order;
        private readonly IReadOnlyList<WarehouseDto> _warehouses;
        private readonly BindingList<DeliveryItemEntry> _items;
        private readonly GridView _view;
        private readonly LookUpEdit _warehouse = new();
        private readonly TextEdit _documentNumber = new();
        private readonly MemoEdit _description = new();

        public PurchaseDeliveryDialog(PurchaseOrderDto order, IReadOnlyList<WarehouseDto> warehouses)
        {
            _order = order;
            _warehouses = warehouses;
            _items = new BindingList<DeliveryItemEntry>(order.Items
                .Where(item => item.RemainingQuantity > 0)
                .Select(item => new DeliveryItemEntry(item.Id, item.MaterialCode, item.MaterialName, item.RemainingQuantity, 0m))
                .ToList());
            Text = $"Teslim Alma - {order.OrderNumber}";
            ClientSize = new Size(920, 590);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;

            _warehouse.Properties.DataSource = warehouses;
            _warehouse.Properties.DisplayMember = nameof(WarehouseDto.Name);
            _warehouse.Properties.ValueMember = nameof(WarehouseDto.Id);
            _warehouse.Properties.NullText = "Depo seçiniz";
            _warehouse.EditValue = warehouses[0].Id;
            var grid = new GridControl();
            _view = new GridView(grid);
            grid.MainView = _view;
            grid.DataSource = _items;
            _view.OptionsBehavior.Editable = true;
            _view.OptionsView.ShowAutoFilterRow = true;
            _view.OptionsView.ShowGroupPanel = true;
            _view.OptionsFind.AlwaysVisible = true;
            _view.OptionsFind.FindNullPrompt = "Malzeme veya kod ara...";
            _view.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";
            _view.Columns.AddRange(new[]
            {
                new GridColumn { FieldName = nameof(DeliveryItemEntry.MaterialCode), Caption = "Malzeme Kodu", Width = 130, Visible = true, OptionsColumn = { AllowEdit = false } },
                new GridColumn { FieldName = nameof(DeliveryItemEntry.MaterialName), Caption = "Malzeme", Width = 240, Visible = true, OptionsColumn = { AllowEdit = false } },
                new GridColumn { FieldName = nameof(DeliveryItemEntry.RemainingQuantity), Caption = "Kalan Sipariş Miktarı", Width = 180, Visible = true, OptionsColumn = { AllowEdit = false }, DisplayFormat = { FormatType = DevExpress.Utils.FormatType.Numeric, FormatString = "N2" } },
                new GridColumn { FieldName = nameof(DeliveryItemEntry.Quantity), Caption = "Bu Teslimat Miktarı", Width = 180, Visible = true, DisplayFormat = { FormatType = DevExpress.Utils.FormatType.Numeric, FormatString = "N2" } }
            });
            var details = new DevExpress.XtraLayout.LayoutControl { Dock = DockStyle.Bottom, Height = 125 };
            details.AddItem("Teslim Deposu *", _warehouse);
            details.AddItem("İrsaliye No", _documentNumber);
            details.AddItem("Açıklama", _description);
            var save = new SimpleButton { Text = "Teslimatı Kaydet", Dock = DockStyle.Right, Width = 120 };
            var cancel = new SimpleButton { Text = "İptal", Dock = DockStyle.Right, Width = 90, DialogResult = DialogResult.Cancel };
            var export = new SimpleButton { Text = "Excel'e Aktar", Dock = DockStyle.Left, Width = 110 };
            var buttons = new PanelControl { Dock = DockStyle.Bottom, Height = 44 };
            buttons.Controls.Add(export);
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(save);
            Controls.Add(grid);
            Controls.Add(details);
            Controls.Add(buttons);
            grid.Dock = DockStyle.Fill;
            export.Click += (_, _) => ExportDeliveryLines();
            save.Click += (_, _) =>
            {
                _view.PostEditor();
                _view.UpdateCurrentRow();
                if (_warehouse.EditValue is not int || !_items.Any(item => item.Quantity > 0))
                {
                    XtraMessageBox.Show(this, "Depo seçiniz ve en az bir kalem için teslim miktarı giriniz.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };
            AcceptButton = save;
            CancelButton = cancel;
        }

        public ReceivePurchaseDeliveryDto CreateDto(int orderId) => new(
            orderId,
            (int)_warehouse.EditValue,
            _documentNumber.Text,
            _description.Text,
            _items.Where(item => item.Quantity > 0)
                .Select(item => new PurchaseDeliveryItemDto(item.PurchaseOrderItemId, item.Quantity))
                .ToList());

        private void ExportDeliveryLines()
        {
            using var dialog = new SaveFileDialog { Filter = "Excel Dosyası (*.xlsx)|*.xlsx", FileName = $"{_order.OrderNumber}_Teslimat.xlsx" };
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }
            try
            {
                _view.ExportToXlsx(dialog.FileName);
            }
            catch (Exception ex)
            {
                ExceptionHandler.Handle(ex, "Teslim alma kalemleri Excel'e aktarılırken hata oluştu.");
            }
        }

        private sealed class DeliveryItemEntry
        {
            public int PurchaseOrderItemId { get; }
            public string MaterialCode { get; }
            public string MaterialName { get; }
            public decimal RemainingQuantity { get; }
            public decimal Quantity { get; set; }

            public DeliveryItemEntry(int purchaseOrderItemId, string materialCode, string materialName, decimal remainingQuantity, decimal quantity)
            {
                PurchaseOrderItemId = purchaseOrderItemId;
                MaterialCode = materialCode;
                MaterialName = materialName;
                RemainingQuantity = remainingQuantity;
                Quantity = quantity;
            }
        }
    }
}
