using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Services;
using SantiyeYS.Core.Enums;

namespace SantiyeYS.UI.Controls;

/// <summary>
/// Depo bazlı stok durumunu ve stok hareketlerini gösterir; yetkili kullanıcıların hareket girmesini sağlar.
/// </summary>
public sealed class StockModuleControl : BaseModuleControl
{
    private static readonly StockMovementType[] MovementTypes =
    {
        StockMovementType.Giris,
        StockMovementType.Cikis,
        StockMovementType.Transfer,
        StockMovementType.Iade
    };
    private readonly IMaterialService _materialService;
    private readonly IWarehouseService _warehouseService;
    private readonly IStockService _stockService;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;
    private readonly GridControl _balancesGrid = new();
    private readonly GridView _balancesView;
    private readonly GridControl _movementsGrid = new();
    private readonly GridView _movementsView;
    private readonly LabelControl _message = new();
    private readonly SimpleButton _addMovementButton = new() { Text = "Stok Hareketi Ekle" };
    private readonly SimpleButton _exportBalancesButton = new() { Text = "Stok Durumunu Excel'e Aktar" };
    private readonly SimpleButton _exportMovementsButton = new() { Text = "Hareketleri Excel'e Aktar" };

    public StockModuleControl(
        IMaterialService materialService,
        IWarehouseService warehouseService,
        IStockService stockService,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService)
    {
        _materialService = materialService ?? throw new ArgumentNullException(nameof(materialService));
        _warehouseService = warehouseService ?? throw new ArgumentNullException(nameof(warehouseService));
        _stockService = stockService ?? throw new ArgumentNullException(nameof(stockService));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
        _balancesView = new GridView(_balancesGrid);
        _movementsView = new GridView(_movementsGrid);
        ModuleTitle = "Stok Durumu ve Hareketleri";
        ConfigureGrids();

        foreach (var button in new[] { _addMovementButton, _exportBalancesButton, _exportMovementsButton })
        {
            button.Width = 175;
        }
        _message.Width = 280;
        _message.AutoSizeMode = LabelAutoSizeMode.None;
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(6, 6, 6, 0),
            WrapContents = false,
            AutoScroll = true
        };
        toolbar.Controls.AddRange(new Control[] { _addMovementButton, _exportBalancesButton, _exportMovementsButton, _message });

        var split = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = true, SplitterPosition = 330 };
        split.Panel1.Controls.Add(_balancesGrid);
        split.Panel2.Controls.Add(_movementsGrid);
        _balancesGrid.Dock = DockStyle.Fill;
        _movementsGrid.Dock = DockStyle.Fill;
        Controls.Add(split);
        Controls.Add(toolbar);
        split.BringToFront();

        _addMovementButton.Click += async (_, _) => await AddMovementAsync();
        _exportBalancesButton.Click += (_, _) => ExportGrid(_balancesView, "Stok_Durumu");
        _exportMovementsButton.Click += (_, _) => ExportGrid(_movementsView, "Stok_Hareketleri");
        _sessionContext.ActiveProjectChanged += OnActiveProjectChanged;
        Disposed += (_, _) => _sessionContext.ActiveProjectChanged -= OnActiveProjectChanged;
        Load += async (_, _) => await SafeRefreshAsync();
    }

    private bool CanManage => _sessionContext.CurrentRole is { } role && _authorizationService.CanManageInventory(role);

    private async void OnActiveProjectChanged(object? sender, EventArgs e) => await SafeRefreshAsync();

    public override async Task RefreshDataAsync()
    {
        if (_sessionContext.ActiveProjectId is not int projectId)
        {
            _balancesGrid.DataSource = null;
            _movementsGrid.DataSource = null;
            _message.Text = "Stokları görüntülemek ve hareket girmek için aktif şantiye seçiniz.";
            UpdateActionButtons(false);
            return;
        }

        _balancesGrid.DataSource = await _stockService.GetStockBalancesAsync(projectId);
        _movementsGrid.DataSource = await _stockService.GetStockMovementsAsync(projectId);
        _balancesView.BestFitColumns();
        _movementsView.BestFitColumns();
        _message.Text = $"Şantiye: {_sessionContext.ActiveProjectName}";
        UpdateActionButtons(true);
    }

    private void ConfigureGrids()
    {
        ConfigureGrid(_balancesGrid, _balancesView, "Malzeme, kod veya depo ara...");
        _balancesView.Columns.AddRange(new[]
        {
            new GridColumn { FieldName = nameof(StockBalanceDto.MaterialCode), Caption = "Malzeme Kodu", Width = 120, Visible = true },
            new GridColumn { FieldName = nameof(StockBalanceDto.MaterialName), Caption = "Malzeme", Width = 220, Visible = true },
            new GridColumn { FieldName = nameof(StockBalanceDto.Category), Caption = "Kategori", Width = 120, Visible = true },
            new GridColumn { FieldName = nameof(StockBalanceDto.WarehouseName), Caption = "Depo", Width = 220, Visible = true },
            new GridColumn { FieldName = nameof(StockBalanceDto.Unit), Caption = "Birim", Width = 90, Visible = true },
            NumericColumn(nameof(StockBalanceDto.CurrentStock), "Mevcut Stok"),
            NumericColumn(nameof(StockBalanceDto.MinimumStockLevel), "Minimum Stok")
        });
        _balancesView.RowStyle += (_, e) =>
        {
            if (e.RowHandle >= 0 && _balancesView.GetRow(e.RowHandle) is StockBalanceDto balance && balance.CurrentStock < balance.MinimumStockLevel)
            {
                e.Appearance.BackColor = Color.MistyRose;
                e.Appearance.ForeColor = Color.DarkRed;
            }
        };
        _balancesView.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Value is MaterialCategory category && e.Column.FieldName == nameof(StockBalanceDto.Category))
            {
                e.DisplayText = category switch
                {
                    MaterialCategory.KabaYapi => "Kaba Yapı",
                    MaterialCategory.InceYapi => "İnce Yapı",
                    MaterialCategory.MekanikTesisat => "Mekanik Tesisat",
                    MaterialCategory.DemirCelik => "Demir Çelik",
                    MaterialCategory.Yalitim => "Yalıtım",
                    _ => category.ToString()
                };
            }
            else if (e.Value is MaterialUnit unit && e.Column.FieldName == nameof(StockBalanceDto.Unit))
            {
                e.DisplayText = unit switch
                {
                    MaterialUnit.Metrekup => "Metreküp",
                    MaterialUnit.Metrekare => "Metrekare",
                    _ => unit.ToString()
                };
            }
        };

        ConfigureGrid(_movementsGrid, _movementsView, "Hareket, malzeme veya belge no ara...");
        _movementsView.Columns.AddRange(new[]
        {
            new GridColumn { FieldName = nameof(StockMovementDto.MovementDate), Caption = "Tarih", Width = 140, Visible = true, DisplayFormat = { FormatType = DevExpress.Utils.FormatType.DateTime, FormatString = "dd.MM.yyyy HH:mm" } },
            new GridColumn { FieldName = nameof(StockMovementDto.MovementType), Caption = "Hareket", Width = 100, Visible = true },
            new GridColumn { FieldName = nameof(StockMovementDto.MaterialCode), Caption = "Malzeme Kodu", Width = 120, Visible = true },
            new GridColumn { FieldName = nameof(StockMovementDto.MaterialName), Caption = "Malzeme", Width = 210, Visible = true },
            new GridColumn { FieldName = nameof(StockMovementDto.WarehouseName), Caption = "Kaynak Depo", Width = 200, Visible = true },
            new GridColumn { FieldName = nameof(StockMovementDto.DestinationWarehouseName), Caption = "Hedef Depo", Width = 200, Visible = true },
            NumericColumn(nameof(StockMovementDto.Quantity), "Miktar"),
            NumericColumn(nameof(StockMovementDto.UnitPrice), "Birim Fiyat (TL)"),
            new GridColumn { FieldName = nameof(StockMovementDto.DocumentNumber), Caption = "Belge No", Width = 130, Visible = true },
            new GridColumn { FieldName = nameof(StockMovementDto.Description), Caption = "Açıklama", Width = 250, Visible = true }
        });
        _movementsView.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Value is StockMovementType type && e.Column.FieldName == nameof(StockMovementDto.MovementType))
            {
                e.DisplayText = type switch
                {
                    StockMovementType.Giris => "Giriş",
                    StockMovementType.Cikis => "Çıkış",
                    StockMovementType.Transfer => "Transfer",
                    _ => "İade"
                };
            }
        };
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

    private static GridColumn NumericColumn(string fieldName, string caption)
    {
        return new GridColumn
        {
            FieldName = fieldName,
            Caption = caption,
            Width = 130,
            Visible = true,
            DisplayFormat = { FormatType = DevExpress.Utils.FormatType.Numeric, FormatString = "N2" }
        };
    }

    private void UpdateActionButtons(bool hasProject)
    {
        _addMovementButton.Enabled = hasProject && CanManage;
        _exportBalancesButton.Enabled = hasProject;
        _exportMovementsButton.Enabled = hasProject;
    }

    private async Task AddMovementAsync()
    {
        if (!CanManage || _sessionContext.ActiveProjectId is not int projectId)
        {
            ShowWarning("Stok hareketi girmek için yetkili kullanıcıyla aktif şantiye seçiniz.");
            return;
        }
        var materials = await _materialService.GetAllMaterialsAsync();
        var warehouses = await _warehouseService.GetWarehousesAsync(projectId);
        if (materials.Count == 0 || warehouses.Count == 0)
        {
            ShowWarning("Hareket girmek için en az bir malzeme ve aktif şantiyeye bağlı bir depo tanımlayınız.");
            return;
        }

        using var dialog = new StockMovementEditDialog(projectId, materials, warehouses);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        try
        {
            await _stockService.RecordMovementAsync(dialog.CreateDto);
            await SafeRefreshAsync();
            ShowInfo("Stok hareketi kaydedildi.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Stok hareketi kaydedilirken hata oluştu.");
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

    private sealed class StockMovementEditDialog : XtraForm
    {
        private readonly int _projectId;
        private readonly IReadOnlyList<MaterialDto> _materials;
        private readonly IReadOnlyList<WarehouseDto> _warehouses;
        private readonly ComboBoxEdit _type = new();
        private readonly LookUpEdit _material = new();
        private readonly LookUpEdit _warehouse = new();
        private readonly LookUpEdit _destination = new();
        private readonly SpinEdit _quantity = new();
        private readonly SpinEdit _unitPrice = new();
        private readonly TextEdit _documentNumber = new();
        private readonly MemoEdit _description = new();

        public StockMovementEditDialog(int projectId, IReadOnlyList<MaterialDto> materials, IReadOnlyList<WarehouseDto> warehouses)
        {
            _projectId = projectId;
            _materials = materials;
            _warehouses = warehouses;
            Text = "Stok Hareketi";
            ClientSize = new Size(620, 480);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;

            _type.Properties.Items.AddRange(new[] { "Giriş", "Çıkış", "Transfer", "İade" });
            _type.SelectedIndex = 0;
            ConfigureLookup(_material, materials, nameof(MaterialDto.Name), nameof(MaterialDto.Id));
            _material.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(nameof(MaterialDto.Code), "Kod"));
            _material.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(nameof(MaterialDto.Name), "Malzeme"));
            ConfigureLookup(_warehouse, warehouses, nameof(WarehouseDto.Name), nameof(WarehouseDto.Id));
            ConfigureLookup(_destination, warehouses, nameof(WarehouseDto.Name), nameof(WarehouseDto.Id));
            _material.EditValue = materials[0].Id;
            _warehouse.EditValue = warehouses[0].Id;
            _destination.EditValue = warehouses.Count > 1 ? warehouses[1].Id : warehouses[0].Id;
            ConfigureNumber(_quantity, 0.01m, 1000000000m, 1m);
            ConfigureNumber(_unitPrice, 0, 1000000000m, materials[0].UnitPrice);
            _material.EditValueChanged += (_, _) =>
            {
                if (_material.EditValue is int materialId && materials.FirstOrDefault(item => item.Id == materialId) is { } selected)
                {
                    _unitPrice.Value = selected.UnitPrice;
                }
            };
            _type.SelectedIndexChanged += (_, _) => _destination.Enabled = SelectedMovementType == StockMovementType.Transfer;
            _destination.Enabled = false;

            var layout = new DevExpress.XtraLayout.LayoutControl { Dock = DockStyle.Fill };
            layout.AddItem("Hareket Türü", _type);
            layout.AddItem("Malzeme", _material);
            layout.AddItem("Kaynak Depo", _warehouse);
            layout.AddItem("Hedef Depo (Transfer)", _destination);
            layout.AddItem("Miktar *", _quantity);
            layout.AddItem("Birim Fiyat (TL)", _unitPrice);
            layout.AddItem("Belge No", _documentNumber);
            layout.AddItem("Açıklama", _description);
            var save = new SimpleButton { Text = "Kaydet", Dock = DockStyle.Right, Width = 90 };
            var cancel = new SimpleButton { Text = "İptal", Dock = DockStyle.Right, Width = 90, DialogResult = DialogResult.Cancel };
            var buttons = new PanelControl { Dock = DockStyle.Bottom, Height = 44 };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(save);
            Controls.Add(layout);
            Controls.Add(buttons);
            save.Click += (_, _) =>
            {
                if (_material.EditValue is not int || _warehouse.EditValue is not int ||
                    (SelectedMovementType == StockMovementType.Transfer && _destination.EditValue is not int))
                {
                    XtraMessageBox.Show(this, "Hareket türü, malzeme ve depo seçimlerini tamamlayınız.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (SelectedMovementType == StockMovementType.Transfer && Equals(_warehouse.EditValue, _destination.EditValue))
                {
                    XtraMessageBox.Show(this, "Transfer için kaynak ve hedef depo farklı olmalıdır.", "Geçersiz Depo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };
            AcceptButton = save;
            CancelButton = cancel;
        }

        public CreateStockMovementDto CreateDto => new(
            SelectedMovementType,
            _projectId,
            (int)_warehouse.EditValue,
            SelectedMovementType == StockMovementType.Transfer ? (int)_destination.EditValue : null,
            (int)_material.EditValue,
            _quantity.Value,
            _unitPrice.Value,
            _documentNumber.Text,
            _description.Text);

        private StockMovementType SelectedMovementType => MovementTypes[_type.SelectedIndex];

        private static void ConfigureLookup(LookUpEdit lookup, object source, string displayMember, string valueMember)
        {
            lookup.Properties.DataSource = source;
            lookup.Properties.DisplayMember = displayMember;
            lookup.Properties.ValueMember = valueMember;
            lookup.Properties.ShowHeader = true;
            lookup.Properties.NullText = "Seçiniz";
            lookup.Width = 240;
        }

        private static void ConfigureNumber(SpinEdit spin, decimal minimum, decimal maximum, decimal value)
        {
            spin.Properties.MinValue = minimum;
            spin.Properties.MaxValue = maximum;
            spin.Properties.Increment = 1m;
            spin.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            spin.Properties.DisplayFormat.FormatString = "N2";
            spin.Value = value;
        }
    }
}
