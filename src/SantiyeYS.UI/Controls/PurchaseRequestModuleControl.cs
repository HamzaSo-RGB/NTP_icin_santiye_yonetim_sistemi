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
/// Satın alma taleplerini ve onay akışını yönetir.
/// </summary>
public sealed class PurchaseRequestModuleControl : BaseModuleControl
{
    private readonly IPurchaseRequestService _requestService;
    private readonly IPurchaseOrderService _orderService;
    private readonly ISupplierService _supplierService;
    private readonly IMaterialService _materialService;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;
    private readonly GridControl _grid = new();
    private readonly GridView _view;
    private readonly LabelControl _message = new();
    private readonly SimpleButton _addButton = new() { Text = "Yeni Talep" };
    private readonly SimpleButton _submitButton = new() { Text = "Onay Beklemeye Gönder" };
    private readonly SimpleButton _approveButton = new() { Text = "Onayla" };
    private readonly SimpleButton _rejectButton = new() { Text = "Reddet" };
    private readonly SimpleButton _orderButton = new() { Text = "Sipariş Oluştur" };
    private readonly SimpleButton _exportButton = new() { Text = "Excel'e Aktar" };

    public PurchaseRequestModuleControl(
        IPurchaseRequestService requestService,
        IPurchaseOrderService orderService,
        ISupplierService supplierService,
        IMaterialService materialService,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService)
    {
        _requestService = requestService ?? throw new ArgumentNullException(nameof(requestService));
        _orderService = orderService ?? throw new ArgumentNullException(nameof(orderService));
        _supplierService = supplierService ?? throw new ArgumentNullException(nameof(supplierService));
        _materialService = materialService ?? throw new ArgumentNullException(nameof(materialService));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
        _view = new GridView(_grid);
        ModuleTitle = "Satın Alma Talepleri";
        ConfigureGrid();

        foreach (var button in new[] { _addButton, _submitButton, _approveButton, _rejectButton, _orderButton, _exportButton })
        {
            button.Width = 150;
        }
        _message.Width = 260;
        _message.AutoSizeMode = LabelAutoSizeMode.None;
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 50,
            Padding = new Padding(6, 6, 6, 0),
            WrapContents = false,
            AutoScroll = true
        };
        toolbar.Controls.AddRange(new Control[] { _addButton, _submitButton, _approveButton, _rejectButton, _orderButton, _exportButton, _message });
        _grid.Dock = DockStyle.Fill;
        Controls.Add(_grid);
        Controls.Add(toolbar);
        _grid.BringToFront();

        _addButton.Click += async (_, _) => await AddRequestAsync();
        _submitButton.Click += async (_, _) => await ChangeStatusAsync(PurchaseRequestStatus.Beklemede);
        _approveButton.Click += async (_, _) => await ChangeStatusAsync(PurchaseRequestStatus.Onaylandi);
        _rejectButton.Click += async (_, _) => await ChangeStatusAsync(PurchaseRequestStatus.Reddedildi);
        _orderButton.Click += async (_, _) => await CreateOrderAsync();
        _exportButton.Click += (_, _) => ExportToExcel();
        _view.FocusedRowChanged += (_, _) => UpdateActionButtons();
        _sessionContext.ActiveProjectChanged += OnActiveProjectChanged;
        Disposed += (_, _) => _sessionContext.ActiveProjectChanged -= OnActiveProjectChanged;
        Load += async (_, _) => await SafeRefreshAsync();
    }

    private bool CanManage => _sessionContext.CurrentRole is { } role && _authorizationService.CanManageInventory(role);
    private bool CanApprove => _sessionContext.CurrentRole is { } role && _authorizationService.CanApprovePurchaseRequests(role);
    private PurchaseRequestDto? SelectedRequest => _view.GetFocusedRow() as PurchaseRequestDto;

    private async void OnActiveProjectChanged(object? sender, EventArgs e) => await SafeRefreshAsync();

    public override async Task RefreshDataAsync()
    {
        if (_sessionContext.ActiveProjectId is not int projectId)
        {
            _grid.DataSource = null;
            _message.Text = "Satın alma taleplerini görüntülemek için aktif şantiye seçiniz.";
            UpdateActionButtons();
            return;
        }
        _grid.DataSource = await _requestService.GetRequestsAsync(projectId);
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
        _view.OptionsFind.FindNullPrompt = "Talep no, malzeme veya talep sahibi ara...";
        _view.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";
        _view.Columns.AddRange(new[]
        {
            new GridColumn { FieldName = nameof(PurchaseRequestDto.RequestNumber), Caption = "Talep No", Width = 170, Visible = true },
            new GridColumn { FieldName = nameof(PurchaseRequestDto.ProjectName), Caption = "Şantiye", Width = 210, Visible = true },
            new GridColumn { FieldName = nameof(PurchaseRequestDto.RequestedByUserName), Caption = "Talep Sahibi", Width = 150, Visible = true },
            new GridColumn { FieldName = nameof(PurchaseRequestDto.RequestDate), Caption = "Talep Tarihi", Width = 120, Visible = true, DisplayFormat = { FormatType = DevExpress.Utils.FormatType.DateTime, FormatString = "dd.MM.yyyy" } },
            new GridColumn { FieldName = nameof(PurchaseRequestDto.RequiredDate), Caption = "İhtiyaç Tarihi", Width = 120, Visible = true, DisplayFormat = { FormatType = DevExpress.Utils.FormatType.DateTime, FormatString = "dd.MM.yyyy" } },
            new GridColumn { FieldName = nameof(PurchaseRequestDto.Status), Caption = "Durum", Width = 130, Visible = true },
            new GridColumn { FieldName = nameof(PurchaseRequestDto.ItemsSummary), Caption = "Malzeme Kalemleri", Width = 300, Visible = true },
            new GridColumn { FieldName = nameof(PurchaseRequestDto.Description), Caption = "Açıklama", Width = 240, Visible = true }
        });
        _view.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Value is PurchaseRequestStatus status && e.Column.FieldName == nameof(PurchaseRequestDto.Status))
            {
                e.DisplayText = RequestStatusLabel(status);
            }
        };
    }

    private void UpdateActionButtons()
    {
        var request = SelectedRequest;
        bool canEdit = CanManage && _sessionContext.ActiveProjectId.HasValue;
        _addButton.Enabled = canEdit;
        _submitButton.Enabled = canEdit && request?.Status == PurchaseRequestStatus.Taslak;
        _approveButton.Enabled = CanApprove && request?.Status == PurchaseRequestStatus.Beklemede;
        _rejectButton.Enabled = CanApprove && request?.Status == PurchaseRequestStatus.Beklemede;
        _orderButton.Enabled = CanManage && request?.Status == PurchaseRequestStatus.Onaylandi;
        _exportButton.Enabled = _sessionContext.ActiveProjectId.HasValue;
    }

    private async Task AddRequestAsync()
    {
        if (!CanManage || _sessionContext.ActiveProjectId is not int projectId)
        {
            ShowWarning("Talep oluşturmak için yetkili kullanıcıyla aktif şantiye seçiniz.");
            return;
        }
        var materials = await _materialService.GetAllMaterialsAsync();
        if (materials.Count == 0)
        {
            ShowWarning("Talep oluşturmadan önce malzeme kataloğuna kayıt ekleyiniz.");
            return;
        }
        using var dialog = new PurchaseRequestEditDialog(projectId, materials);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        try
        {
            await _requestService.CreateRequestAsync(dialog.CreateDto);
            await SafeRefreshAsync();
            ShowInfo("Satın alma talebi taslak olarak oluşturuldu.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Satın alma talebi oluşturulurken hata oluştu.");
        }
    }

    private async Task ChangeStatusAsync(PurchaseRequestStatus status)
    {
        if (SelectedRequest is not { } request)
        {
            ShowWarning("Durumunu değiştirmek için talep seçiniz.");
            return;
        }
        try
        {
            await _requestService.ChangeRequestStatusAsync(request.Id, status);
            await SafeRefreshAsync();
        }
        catch (Exception ex)
        {
            HandleException(ex, "Talep durumu değiştirilirken hata oluştu.");
        }
    }

    private async Task CreateOrderAsync()
    {
        if (SelectedRequest is not { Status: PurchaseRequestStatus.Onaylandi } request)
        {
            ShowWarning("Sipariş oluşturmak için onaylanmış talep seçiniz.");
            return;
        }
        var suppliers = await _supplierService.GetSuppliersAsync();
        if (suppliers.Count == 0)
        {
            ShowWarning("Sipariş oluşturmadan önce tedarikçi kaydı ekleyiniz.");
            return;
        }
        using var dialog = new PurchaseOrderCreateDialog(request, suppliers);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        try
        {
            await _orderService.CreateOrderFromRequestAsync(dialog.CreateDto(request.Id));
            await SafeRefreshAsync();
            ShowInfo("Onaylı talep siparişe dönüştürüldü.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Satın alma siparişi oluşturulurken hata oluştu.");
        }
    }

    private void ExportToExcel()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Excel Dosyası Olarak Kaydet",
            Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
            FileName = $"Satinalma_Talepleri_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        try
        {
            _view.ExportToXlsx(dialog.FileName);
            ShowInfo("Talep listesi Excel dosyasına aktarıldı.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Excel aktarımı sırasında hata oluştu.");
        }
    }

    private static string RequestStatusLabel(PurchaseRequestStatus status) => status switch
    {
        PurchaseRequestStatus.Taslak => "Taslak",
        PurchaseRequestStatus.Beklemede => "Onay Bekliyor",
        PurchaseRequestStatus.Onaylandi => "Onaylandı",
        PurchaseRequestStatus.Reddedildi => "Reddedildi",
        _ => "Siparişe Dönüştü"
    };

    private sealed class PurchaseRequestEditDialog : XtraForm
    {
        private readonly int _projectId;
        private readonly IReadOnlyList<MaterialDto> _materials;
        private readonly BindingList<RequestLineEntry> _lines = new();
        private readonly GridView _linesView;
        private readonly LookUpEdit _material = new();
        private readonly SpinEdit _quantity = new();
        private readonly TextEdit _lineDescription = new();
        private readonly DateEdit _requiredDate = new();
        private readonly MemoEdit _description = new();

        public PurchaseRequestEditDialog(int projectId, IReadOnlyList<MaterialDto> materials)
        {
            _projectId = projectId;
            _materials = materials;
            Text = "Yeni Satın Alma Talebi";
            ClientSize = new Size(900, 600);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;

            _material.Properties.DataSource = materials;
            _material.Properties.DisplayMember = nameof(MaterialDto.Name);
            _material.Properties.ValueMember = nameof(MaterialDto.Id);
            _material.Properties.NullText = "Malzeme seçiniz";
            _material.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(nameof(MaterialDto.Code), "Kod"));
            _material.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(nameof(MaterialDto.Name), "Malzeme"));
            _material.EditValue = materials[0].Id;
            _quantity.Properties.MinValue = 0.01m;
            _quantity.Properties.MaxValue = 1000000000m;
            _quantity.Properties.Increment = 1m;
            _quantity.Value = 1;
            _requiredDate.DateTime = DateTime.Today.AddDays(7);

            var linesGrid = new GridControl();
            _linesView = new GridView(linesGrid);
            linesGrid.MainView = _linesView;
            linesGrid.DataSource = _lines;
            ConfigureGrid(_linesView, "Malzeme veya açıklama ara...");
            _linesView.Columns.AddRange(new[]
            {
                new GridColumn { FieldName = nameof(RequestLineEntry.MaterialCode), Caption = "Kod", Width = 120, Visible = true },
                new GridColumn { FieldName = nameof(RequestLineEntry.MaterialName), Caption = "Malzeme", Width = 220, Visible = true },
                new GridColumn { FieldName = nameof(RequestLineEntry.Quantity), Caption = "Miktar", Width = 120, Visible = true, DisplayFormat = { FormatType = DevExpress.Utils.FormatType.Numeric, FormatString = "N2" } },
                new GridColumn { FieldName = nameof(RequestLineEntry.Unit), Caption = "Birim", Width = 90, Visible = true },
                new GridColumn { FieldName = nameof(RequestLineEntry.Description), Caption = "Açıklama", Width = 250, Visible = true }
            });

            var linePanel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, WrapContents = false };
            _material.Width = 220;
            _quantity.Width = 100;
            _lineDescription.Width = 200;
            var addLine = new SimpleButton { Text = "Kalem Ekle", Width = 100 };
            var removeLine = new SimpleButton { Text = "Kalemi Kaldır", Width = 120 };
            var exportLines = new SimpleButton { Text = "Excel'e Aktar", Width = 110 };
            linePanel.Controls.AddRange(new Control[] { _material, _quantity, _lineDescription, addLine, removeLine, exportLines });
            var detailsLayout = new DevExpress.XtraLayout.LayoutControl { Dock = DockStyle.Bottom, Height = 110 };
            detailsLayout.AddItem("İhtiyaç Tarihi", _requiredDate);
            detailsLayout.AddItem("Talep Açıklaması", _description);
            var body = new PanelControl { Dock = DockStyle.Fill };
            body.Controls.Add(linesGrid);
            body.Controls.Add(linePanel);
            linesGrid.Dock = DockStyle.Fill;
            var save = new SimpleButton { Text = "Taslak Kaydet", Dock = DockStyle.Right, Width = 110 };
            var cancel = new SimpleButton { Text = "İptal", Dock = DockStyle.Right, Width = 90, DialogResult = DialogResult.Cancel };
            var buttons = new PanelControl { Dock = DockStyle.Bottom, Height = 44 };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(save);
            Controls.Add(body);
            Controls.Add(detailsLayout);
            Controls.Add(buttons);
            addLine.Click += (_, _) => AddLine();
            exportLines.Click += (_, _) => ExportLines();
            removeLine.Click += (_, _) =>
            {
                if (_linesView.GetFocusedRow() is RequestLineEntry selected)
                {
                    _lines.Remove(selected);
                }
            };
            save.Click += (_, _) =>
            {
                if (_lines.Count == 0)
                {
                    XtraMessageBox.Show(this, "Talebe en az bir malzeme kalemi ekleyiniz.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };
            AcceptButton = save;
            CancelButton = cancel;
        }

        public CreatePurchaseRequestDto CreateDto => new(
            _projectId,
            _requiredDate.DateTime,
            _description.Text,
            _lines.Select(line => new PurchaseRequestItemInputDto(line.MaterialId, line.Quantity, line.Description)).ToList());

        private void AddLine()
        {
            if (_material.EditValue is not int materialId || _materials.FirstOrDefault(item => item.Id == materialId) is not { } material)
            {
                ShowWarning("Talep kalemi için malzeme seçiniz.");
                return;
            }
            _lines.Add(new RequestLineEntry(material.Id, material.Code, material.Name, _quantity.Value, material.Unit.ToString(), _lineDescription.Text));
            _quantity.Value = 1;
            _lineDescription.Text = string.Empty;
        }

        private void ExportLines()
        {
            using var dialog = new SaveFileDialog { Filter = "Excel Dosyası (*.xlsx)|*.xlsx", FileName = "Talep_Kalemleri.xlsx" };
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }
            try
            {
                _linesView.ExportToXlsx(dialog.FileName);
            }
            catch (Exception ex)
            {
                ExceptionHandler.Handle(ex, "Talep kalemleri Excel'e aktarılırken hata oluştu.");
            }
        }

        private void ShowWarning(string message) => XtraMessageBox.Show(this, message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        private sealed record RequestLineEntry(int MaterialId, string MaterialCode, string MaterialName, decimal Quantity, string Unit, string Description);
    }

    private sealed class PurchaseOrderCreateDialog : XtraForm
    {
        private readonly IReadOnlyList<SupplierDto> _suppliers;
        private readonly LookUpEdit _supplier = new();
        private readonly DateEdit _expectedDate = new();
        private readonly TextEdit _deliveryAddress = new();

        public PurchaseOrderCreateDialog(PurchaseRequestDto request, IReadOnlyList<SupplierDto> suppliers)
        {
            _suppliers = suppliers;
            Text = "Onaylı Talebi Siparişe Dönüştür";
            ClientSize = new Size(560, 250);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            _supplier.Properties.DataSource = suppliers;
            _supplier.Properties.DisplayMember = nameof(SupplierDto.CompanyName);
            _supplier.Properties.ValueMember = nameof(SupplierDto.Id);
            _supplier.Properties.NullText = "Tedarikçi seçiniz";
            _supplier.EditValue = suppliers[0].Id;
            _expectedDate.DateTime = request.RequiredDate ?? DateTime.Today.AddDays(7);
            _deliveryAddress.Text = request.ProjectName;

            var layout = new DevExpress.XtraLayout.LayoutControl { Dock = DockStyle.Fill };
            layout.AddItem("Talep", new LabelControl { Text = request.RequestNumber });
            layout.AddItem("Tedarikçi *", _supplier);
            layout.AddItem("Beklenen Teslim Tarihi", _expectedDate);
            layout.AddItem("Teslim Adresi", _deliveryAddress);
            var create = new SimpleButton { Text = "Sipariş Oluştur", Dock = DockStyle.Right, Width = 120 };
            var cancel = new SimpleButton { Text = "İptal", Dock = DockStyle.Right, Width = 90, DialogResult = DialogResult.Cancel };
            var buttons = new PanelControl { Dock = DockStyle.Bottom, Height = 44 };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(create);
            Controls.Add(layout);
            Controls.Add(buttons);
            create.Click += (_, _) =>
            {
                if (_supplier.EditValue is not int)
                {
                    XtraMessageBox.Show(this, "Tedarikçi seçiniz.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };
            AcceptButton = create;
            CancelButton = cancel;
        }

        public CreatePurchaseOrderDto CreateDto(int requestId) => new(
            requestId,
            (int)_supplier.EditValue,
            _expectedDate.DateTime,
            _deliveryAddress.Text);
    }

    private static void ConfigureGrid(GridView view, string searchPrompt)
    {
        view.OptionsBehavior.Editable = false;
        view.OptionsBehavior.ReadOnly = true;
        view.OptionsView.ShowAutoFilterRow = true;
        view.OptionsView.ShowGroupPanel = true;
        view.OptionsView.ColumnAutoWidth = false;
        view.OptionsFind.AlwaysVisible = true;
        view.OptionsFind.FindNullPrompt = searchPrompt;
        view.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";
    }
}
