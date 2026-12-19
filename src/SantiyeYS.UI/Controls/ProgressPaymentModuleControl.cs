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
/// Hakediş metrajını, kesinti özetini ve yetkiye bağlı durum akışını yönetir.
/// </summary>
public class ProgressPaymentModuleControl : BaseModuleControl
{
    private readonly IProgressPaymentService _paymentService;
    private readonly IContractService _contractService;
    private readonly IAuthorizationService _authorizationService;
    private readonly ISessionContext _sessionContext;
    private readonly LookUpEdit _contractLookup = new();
    private readonly GridControl _paymentsGrid = new();
    private readonly GridView _paymentsView;
    private readonly GridControl _itemsGrid = new();
    private readonly GridView _itemsView;
    private readonly LabelControl _contractSummary = new();
    private readonly LabelControl _paymentSummary = new();
    private readonly SimpleButton _createButton = new() { Text = "Yeni Hakediş" };
    private readonly SimpleButton _editButton = new() { Text = "Metraj Düzenle" };
    private readonly SimpleButton _deleteButton = new() { Text = "Taslağı Sil" };
    private readonly SimpleButton _submitButton = new() { Text = "Onaya Gönder" };
    private readonly SimpleButton _approveButton = new() { Text = "Onayla" };
    private readonly SimpleButton _paidButton = new() { Text = "Ödendi" };
    private readonly SimpleButton _returnButton = new() { Text = "Taslağa Döndür" };
    private readonly SimpleButton _exportPaymentsButton = new() { Text = "Hakedişleri Excel'e Aktar" };
    private readonly SimpleButton _exportItemsButton = new() { Text = "Metrajı Excel'e Aktar" };
    private IReadOnlyList<ContractDto> _contracts = Array.Empty<ContractDto>();
    private bool _suppressContractChanged;

    public ProgressPaymentModuleControl(
        IProgressPaymentService paymentService,
        IContractService contractService,
        IAuthorizationService authorizationService,
        ISessionContext sessionContext)
    {
        _paymentService = paymentService ?? throw new ArgumentNullException(nameof(paymentService));
        _contractService = contractService ?? throw new ArgumentNullException(nameof(contractService));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _paymentsView = new GridView(_paymentsGrid);
        _itemsView = new GridView(_itemsGrid);

        ModuleTitle = "Hakediş Yönetimi";
        ConfigureLookups();
        ConfigureGrids();
        var filterPanel = BuildFilterPanel();
        var actionPanel = BuildActionPanel();
        var summariesPanel = BuildSummariesPanel();
        var split = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = true, SplitterPosition = 330 };
        split.Panel1.Controls.Add(_paymentsGrid);
        split.Panel2.Controls.Add(_itemsGrid);
        _paymentsGrid.Dock = DockStyle.Fill;
        _itemsGrid.Dock = DockStyle.Fill;

        Controls.Add(split);
        Controls.Add(summariesPanel);
        Controls.Add(actionPanel);
        Controls.Add(filterPanel);
        _paymentsGrid.BringToFront();

        _contractLookup.EditValueChanged += async (_, _) =>
        {
            if (!_suppressContractChanged)
            {
                await LoadSelectedContractAsync();
            }
        };
        _createButton.Click += async (_, _) => await CreatePaymentAsync();
        _editButton.Click += async (_, _) => await EditPaymentAsync();
        _deleteButton.Click += async (_, _) => await DeletePaymentAsync();
        _submitButton.Click += async (_, _) => await ChangeStatusAsync(ProgressPaymentStatus.Incelemede);
        _approveButton.Click += async (_, _) => await ChangeStatusAsync(ProgressPaymentStatus.Onaylandi);
        _paidButton.Click += async (_, _) => await ChangeStatusAsync(ProgressPaymentStatus.Odendi);
        _returnButton.Click += async (_, _) => await ChangeStatusAsync(ProgressPaymentStatus.Taslak);
        _exportPaymentsButton.Click += (_, _) => ExportGrid(_paymentsView, "Hakedisler");
        _exportItemsButton.Click += (_, _) => ExportGrid(_itemsView, "Hakedis_Metrajlari");
        _paymentsView.FocusedRowChanged += (_, _) => ShowSelectedPayment();

        _sessionContext.ActiveProjectChanged += OnActiveProjectChanged;
        Disposed += (_, _) => _sessionContext.ActiveProjectChanged -= OnActiveProjectChanged;
        Load += async (_, _) => await SafeRefreshAsync();
    }

    private bool CanEdit => _sessionContext.CurrentRole is { } role &&
                            _authorizationService.CanCreateOrEditProgressPayment(role);

    private bool CanApproveOrPay => _sessionContext.CurrentRole is { } role &&
                                    _authorizationService.CanApproveOrPayProgressPayment(role);

    private ContractDto? SelectedContract => _contractLookup.EditValue is int id
        ? _contracts.FirstOrDefault(contract => contract.Id == id)
        : null;

    private ProgressPaymentDto? SelectedPayment => _paymentsView.GetFocusedRow() as ProgressPaymentDto;

    private void ConfigureLookups()
    {
        _contractLookup.Properties.DisplayMember = nameof(ContractDto.ContractNumber);
        _contractLookup.Properties.ValueMember = nameof(ContractDto.Id);
        _contractLookup.Properties.ShowHeader = false;
        _contractLookup.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(nameof(ContractDto.ContractNumber), "Sözleşme"));
        _contractLookup.Properties.NullText = "Sözleşme seçiniz";
        _contractLookup.Width = 260;
    }

    private Control BuildFilterPanel()
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(8, 6, 8, 0),
            WrapContents = false
        };
        panel.Controls.Add(new LabelControl { Text = "Sözleşme:", Margin = new Padding(0, 6, 4, 0) });
        panel.Controls.Add(_contractLookup);
        return panel;
    }

    private Control BuildActionPanel()
    {
        var buttons = new[]
        {
            _createButton, _editButton, _deleteButton, _submitButton, _approveButton,
            _paidButton, _returnButton, _exportPaymentsButton, _exportItemsButton
        };
        foreach (var button in buttons)
        {
            button.Width = 135;
        }
        _deleteButton.Enabled = false;
        _editButton.Enabled = false;

        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(6, 6, 6, 0),
            WrapContents = false,
            AutoScroll = true
        };
        panel.Controls.AddRange(buttons);
        return panel;
    }

    private Control BuildSummariesPanel()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 62,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(8, 4, 8, 4)
        };
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        _contractSummary.AutoSizeMode = LabelAutoSizeMode.None;
        _paymentSummary.AutoSizeMode = LabelAutoSizeMode.None;
        panel.Controls.Add(_contractSummary, 0, 0);
        panel.Controls.Add(_paymentSummary, 0, 1);
        _contractSummary.Text = "Sözleşme özeti için sözleşme seçiniz.";
        _paymentSummary.Text = "Hakediş özeti için satır seçiniz.";
        return panel;
    }

    private void ConfigureGrids()
    {
        ConfigureGrid(_paymentsGrid, _paymentsView, "Dönem, sözleşme veya taşeron ara...");
        _paymentsView.Columns.AddRange(new[]
        {
            new GridColumn { FieldName = nameof(ProgressPaymentDto.PaymentNumber), Caption = "No", Width = 55, Visible = true },
            new GridColumn { FieldName = nameof(ProgressPaymentDto.Period), Caption = "Dönem", Width = 120, Visible = true },
            new GridColumn { FieldName = nameof(ProgressPaymentDto.SubcontractorName), Caption = "Taşeron", Width = 180, Visible = true },
            AmountColumn(nameof(ProgressPaymentDto.GrossAmount), "Brüt (TL)"),
            AmountColumn(nameof(ProgressPaymentDto.TotalDeductions), "Kesinti (TL)"),
            AmountColumn(nameof(ProgressPaymentDto.VatAmount), "KDV (TL)"),
            AmountColumn(nameof(ProgressPaymentDto.NetAmount), "Net (TL)"),
            new GridColumn { FieldName = nameof(ProgressPaymentDto.Status), Caption = "Durum", Width = 110, Visible = true }
        });
        ConfigureGrid(_itemsGrid, _itemsView, "Poz no veya iş tanımı ara...");
        _itemsView.Columns.AddRange(new[]
        {
            new GridColumn { FieldName = nameof(ProgressPaymentItemDto.PozNo), Caption = "Poz No", Width = 90, Visible = true },
            new GridColumn { FieldName = nameof(ProgressPaymentItemDto.Description), Caption = "İş Tanımı", Width = 220, Visible = true },
            new GridColumn { FieldName = nameof(ProgressPaymentItemDto.Unit), Caption = "Birim", Width = 70, Visible = true },
            AmountColumn(nameof(ProgressPaymentItemDto.PreviousCumulativeQuantity), "Önceki Kümülatif"),
            AmountColumn(nameof(ProgressPaymentItemDto.CumulativeQuantity), "Yeni Kümülatif"),
            AmountColumn(nameof(ProgressPaymentItemDto.CurrentPeriodQuantity), "Bu Dönem"),
            AmountColumn(nameof(ProgressPaymentItemDto.UnitPrice), "Birim Fiyat (TL)"),
            AmountColumn(nameof(ProgressPaymentItemDto.TotalPrice), "Tutar (TL)")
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
            Width = 135,
            Visible = true,
            DisplayFormat = { FormatType = DevExpress.Utils.FormatType.Numeric, FormatString = "N2" }
        };
    }

    private async void OnActiveProjectChanged(object? sender, EventArgs e) => await SafeRefreshAsync();

    public override async Task RefreshDataAsync()
    {
        if (_sessionContext.ActiveProjectId is not int projectId)
        {
            _contracts = Array.Empty<ContractDto>();
            _contractLookup.Properties.DataSource = _contracts;
            _paymentsGrid.DataSource = null;
            _itemsGrid.DataSource = null;
            _contractSummary.Text = "Sözleşmeleri ve hakedişleri görüntülemek için aktif şantiye seçiniz.";
            _paymentSummary.Text = string.Empty;
            UpdateActionButtons();
            return;
        }

        _contracts = await _contractService.GetContractsByProjectAsync(projectId);
        _suppressContractChanged = true;
        _contractLookup.Properties.DataSource = _contracts;
        if (SelectedContract == null && _contracts.Count > 0)
        {
            _contractLookup.EditValue = _contracts[0].Id;
        }
        _suppressContractChanged = false;

        if (SelectedContract == null)
        {
            _paymentsGrid.DataSource = null;
            _itemsGrid.DataSource = null;
            _contractSummary.Text = "Bu şantiyede sözleşme bulunmuyor.";
            _paymentSummary.Text = string.Empty;
            UpdateActionButtons();
            return;
        }

        await LoadSelectedContractAsync();
    }

    private async Task LoadSelectedContractAsync()
    {
        if (SelectedContract is not { } contract)
        {
            _paymentsGrid.DataSource = null;
            _itemsGrid.DataSource = null;
            UpdateActionButtons();
            return;
        }

        try
        {
            _paymentsGrid.DataSource = await _paymentService.GetPaymentsByContractAsync(contract.Id);
            _paymentsView.BestFitColumns();
            var summary = await _contractService.GetContractSummaryAsync(contract.Id);
            _contractSummary.Text =
                $"{summary.ContractNumber} - {summary.Title} | Bedel: {summary.ContractAmount:N2} TL | " +
                $"Hak edilen: {summary.TotalCertifiedGross:N2} TL | Kalan: {summary.RemainingAmount:N2} TL | İlerleme: %{summary.ProgressPercentage:N2}";
            ShowSelectedPayment();
        }
        catch (Exception ex)
        {
            HandleException(ex, "Sözleşme hakedişleri yüklenirken hata oluştu.");
        }
    }

    private void ShowSelectedPayment()
    {
        if (SelectedPayment is not { } payment)
        {
            _itemsGrid.DataSource = null;
            _paymentSummary.Text = "Hakediş özeti için satır seçiniz.";
            UpdateActionButtons();
            return;
        }

        _itemsGrid.DataSource = payment.Items;
        _itemsView.BestFitColumns();
        string deductions = string.Join("; ", payment.Deductions.Select(item => $"{item.RuleName}: {item.Amount:N2} TL"));
        _paymentSummary.Text =
            $"Brüt: {payment.GrossAmount:N2} TL | Kesinti: {payment.TotalDeductions:N2} TL | " +
            $"KDV: {payment.VatAmount:N2} TL | Net: {payment.NetAmount:N2} TL | {deductions}";
        UpdateActionButtons();
    }

    private void UpdateActionButtons()
    {
        var payment = SelectedPayment;
        bool hasContract = SelectedContract != null;
        bool editableStatus = payment?.Status is not (ProgressPaymentStatus.Onaylandi or ProgressPaymentStatus.Odendi);
        _createButton.Enabled = CanEdit && hasContract;
        _editButton.Enabled = CanEdit && payment != null && editableStatus;
        _deleteButton.Enabled = CanEdit && payment != null && editableStatus;
        _submitButton.Enabled = CanEdit && payment?.Status == ProgressPaymentStatus.Taslak;
        _returnButton.Enabled = CanEdit && payment?.Status == ProgressPaymentStatus.Incelemede;
        _approveButton.Enabled = CanApproveOrPay && payment?.Status == ProgressPaymentStatus.Incelemede;
        _paidButton.Enabled = CanApproveOrPay && payment?.Status == ProgressPaymentStatus.Onaylandi;
        _exportPaymentsButton.Enabled = hasContract;
        _exportItemsButton.Enabled = payment != null;
    }

    private async Task CreatePaymentAsync()
    {
        if (!CanEdit)
        {
            ShowWarning("Hakediş oluşturma yetkiniz bulunmamaktadır.");
            return;
        }
        if (SelectedContract is not { } contract)
        {
            ShowWarning("Hakediş oluşturmak için sözleşme seçiniz.");
            return;
        }

        var payments = await _paymentService.GetPaymentsByContractAsync(contract.Id);
        var previous = GetPreviousCumulativeQuantities(payments);
        using var dialog = new ProgressPaymentEditDialog(contract, previous);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            await _paymentService.CreatePaymentAsync(dialog.CreateDto(contract.Id));
            await LoadSelectedContractAsync();
            ShowInfo("Hakediş taslağı oluşturuldu.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Hakediş oluşturulurken hata oluştu.");
        }
    }

    private async Task EditPaymentAsync()
    {
        if (!CanEdit || SelectedPayment is not { } payment || SelectedContract is not { } contract)
        {
            ShowWarning("Düzenlemek için yetkili kullanıcıyla taslak veya incelemedeki hakediş seçiniz.");
            return;
        }

        var allPayments = await _paymentService.GetPaymentsByContractAsync(contract.Id);
        var previous = GetPreviousCumulativeQuantities(allPayments.Where(item => item.Id != payment.Id));
        using var dialog = new ProgressPaymentEditDialog(contract, previous, payment);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            await _paymentService.UpdatePaymentAsync(dialog.UpdateDto(payment.Id));
            await LoadSelectedContractAsync();
            ShowInfo("Hakediş taslağı güncellendi.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Hakediş güncellenirken hata oluştu.");
        }
    }

    private async Task DeletePaymentAsync()
    {
        if (!CanEdit || SelectedPayment is not { } payment)
        {
            ShowWarning("Silmek için silinebilir bir hakediş seçiniz.");
            return;
        }
        if (!ConfirmAction($"{payment.PaymentNumber}. hakediş taslağı silinsin mi?", "Hakediş Silme Onayı"))
        {
            return;
        }

        try
        {
            await _paymentService.DeletePaymentAsync(payment.Id);
            await LoadSelectedContractAsync();
        }
        catch (Exception ex)
        {
            HandleException(ex, "Hakediş silinirken hata oluştu.");
        }
    }

    private async Task ChangeStatusAsync(ProgressPaymentStatus status)
    {
        if (SelectedPayment is not { } payment)
        {
            ShowWarning("Durumunu değiştirmek için hakediş seçiniz.");
            return;
        }

        try
        {
            await _paymentService.ChangeStatusAsync(payment.Id, status);
            await LoadSelectedContractAsync();
        }
        catch (Exception ex)
        {
            HandleException(ex, "Hakediş durumu değiştirilirken hata oluştu.");
        }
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

    private static Dictionary<int, decimal> GetPreviousCumulativeQuantities(IEnumerable<ProgressPaymentDto> payments)
    {
        return payments
            .Where(payment => payment.Status is ProgressPaymentStatus.Onaylandi or ProgressPaymentStatus.Odendi)
            .SelectMany(payment => payment.Items)
            .Where(item => item.ContractItemId.HasValue)
            .GroupBy(item => item.ContractItemId!.Value)
            .ToDictionary(group => group.Key, group => group.Max(item => item.CumulativeQuantity));
    }

    private sealed class ProgressPaymentEditDialog : XtraForm
    {
        private readonly ContractDto _contract;
        private readonly BindingList<ProgressItemEntry> _items = new();
        private readonly GridView _itemsView;
        private readonly TextEdit _period = new();
        private readonly SpinEdit _advanceDeduction = new();
        private readonly SpinEdit _withholdingRate = new();
        private readonly SpinEdit _vatRate = new();

        public ProgressPaymentEditDialog(
            ContractDto contract,
            IReadOnlyDictionary<int, decimal> previousCumulative,
            ProgressPaymentDto? existing = null)
        {
            _contract = contract;
            Text = existing == null ? "Yeni Hakediş Taslağı" : "Hakediş Metrajını Düzenle";
            ClientSize = new Size(1000, 650);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;

            _period.Text = existing?.Period ?? DateTime.Today.ToString("yyyy-MM");
            ConfigureRate(_advanceDeduction, 0m, 100000000m, existing?.AdvanceDeduction ?? 0m);
            ConfigureRate(_withholdingRate, 0m, 100m, existing?.WithholdingRate ?? 0m);
            ConfigureRate(_vatRate, 0m, 100m, existing?.VatRate ?? 20m);

            foreach (var item in contract.Items)
            {
                decimal previous = previousCumulative.TryGetValue(item.Id, out var value) ? value : 0m;
                var currentItem = existing?.Items.FirstOrDefault(line => line.ContractItemId == item.Id);
                _items.Add(new ProgressItemEntry(
                    item.Id,
                    item.PozNo,
                    item.Description,
                    item.Unit,
                    previous,
                    item.Quantity,
                    item.UnitPrice,
                    currentItem?.CumulativeQuantity ?? previous));
            }

            var itemsGrid = new GridControl();
            _itemsView = new GridView(itemsGrid);
            itemsGrid.MainView = _itemsView;
            itemsGrid.DataSource = _items;
            _itemsView.OptionsView.ShowGroupPanel = false;
            _itemsView.OptionsView.ColumnAutoWidth = false;
            _itemsView.OptionsBehavior.Editable = true;
            _itemsView.Columns.AddRange(new[]
            {
                new GridColumn { FieldName = nameof(ProgressItemEntry.PozNo), Caption = "Poz No", Width = 90, Visible = true, OptionsColumn = { AllowEdit = false } },
                new GridColumn { FieldName = nameof(ProgressItemEntry.Description), Caption = "İş Tanımı", Width = 220, Visible = true, OptionsColumn = { AllowEdit = false } },
                new GridColumn { FieldName = nameof(ProgressItemEntry.Unit), Caption = "Birim", Width = 70, Visible = true, OptionsColumn = { AllowEdit = false } },
                NumericEditColumn(nameof(ProgressItemEntry.PreviousCumulativeQuantity), "Önceki Kümülatif", editable: false),
                NumericEditColumn(nameof(ProgressItemEntry.ContractQuantity), "Sözleşme Miktarı", editable: false),
                NumericEditColumn(nameof(ProgressItemEntry.CumulativeQuantity), "Yeni Kümülatif Metraj", editable: true),
                NumericEditColumn(nameof(ProgressItemEntry.UnitPrice), "Birim Fiyat (TL)", editable: false)
            });

            var layout = new DevExpress.XtraLayout.LayoutControl { Dock = DockStyle.Fill };
            layout.AddItem("Sözleşme", new LabelControl { Text = $"{contract.ContractNumber} - {contract.Title} ({contract.SubcontractorName})" });
            layout.AddItem("Dönem *", _period);
            layout.AddItem("Avans Mahsubu (TL)", _advanceDeduction);
            layout.AddItem("Stopaj Oranı (%)", _withholdingRate);
            layout.AddItem("KDV Oranı (%)", _vatRate);
            var itemsLayout = layout.AddItem("Kümülatif Metraj", itemsGrid);
            itemsLayout.SizeConstraintsType = DevExpress.XtraLayout.SizeConstraintsType.Custom;
            itemsLayout.MinSize = new Size(100, 300);
            itemsLayout.MaxSize = new Size(0, 380);

            var save = new SimpleButton { Text = "Kaydet", Dock = DockStyle.Right, Width = 90 };
            var cancel = new SimpleButton { Text = "İptal", Dock = DockStyle.Right, Width = 90, DialogResult = DialogResult.Cancel };
            var buttonPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 44 };
            buttonPanel.Controls.Add(cancel);
            buttonPanel.Controls.Add(save);
            Controls.Add(layout);
            Controls.Add(buttonPanel);
            save.Click += (_, _) =>
            {
                _itemsView.PostEditor();
                _itemsView.UpdateCurrentRow();
                if (string.IsNullOrWhiteSpace(_period.Text))
                {
                    XtraMessageBox.Show(this, "Hakediş dönemi zorunludur.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };
            AcceptButton = save;
            CancelButton = cancel;
        }

        public CreateProgressPaymentDto CreateDto(int contractId) => new(
            contractId,
            _period.Text,
            _advanceDeduction.Value,
            _withholdingRate.Value,
            _vatRate.Value,
            _items.Select(item => new CreateProgressPaymentItemDto(item.ContractItemId, item.CumulativeQuantity)).ToList());

        public UpdateProgressPaymentDto UpdateDto(int id) => new(
            id,
            _period.Text,
            _advanceDeduction.Value,
            _withholdingRate.Value,
            _vatRate.Value,
            _items.Select(item => new CreateProgressPaymentItemDto(item.ContractItemId, item.CumulativeQuantity)).ToList());

        private static void ConfigureRate(SpinEdit spin, decimal minimum, decimal maximum, decimal value)
        {
            spin.Properties.MinValue = minimum;
            spin.Properties.MaxValue = maximum;
            spin.Properties.Increment = 0.5m;
            spin.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            spin.Properties.DisplayFormat.FormatString = "N2";
            spin.Value = value;
        }

        private static GridColumn NumericEditColumn(string fieldName, string caption, bool editable)
        {
            return new GridColumn
            {
                FieldName = fieldName,
                Caption = caption,
                Width = 135,
                Visible = true,
                DisplayFormat = { FormatType = DevExpress.Utils.FormatType.Numeric, FormatString = "N2" },
                OptionsColumn = { AllowEdit = editable }
            };
        }
    }

    private sealed class ProgressItemEntry
    {
        public int ContractItemId { get; }
        public string PozNo { get; }
        public string Description { get; }
        public string Unit { get; }
        public decimal PreviousCumulativeQuantity { get; }
        public decimal ContractQuantity { get; }
        public decimal UnitPrice { get; }
        public decimal CumulativeQuantity { get; set; }

        public ProgressItemEntry(
            int contractItemId,
            string pozNo,
            string description,
            string unit,
            decimal previousCumulativeQuantity,
            decimal contractQuantity,
            decimal unitPrice,
            decimal cumulativeQuantity)
        {
            ContractItemId = contractItemId;
            PozNo = pozNo;
            Description = description;
            Unit = unit;
            PreviousCumulativeQuantity = previousCumulativeQuantity;
            ContractQuantity = contractQuantity;
            UnitPrice = unitPrice;
            CumulativeQuantity = cumulativeQuantity;
        }
    }
}
