using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Services;
using SantiyeYS.Core.Enums;

namespace SantiyeYS.UI.Controls;

/// <summary>
/// Taşeron firmaları listeler ve yetkili kullanıcıların firma kayıtlarını yönetmesini sağlar.
/// </summary>
public class SubcontractorModuleControl : BaseModuleControl
{
    private readonly ISubcontractorService _subcontractorService;
    private readonly IAuthorizationService _authorizationService;
    private readonly ISessionContext _sessionContext;
    private readonly GridControl _gridControl = new();
    private readonly GridView _gridView;
    private readonly SimpleButton _addButton = new() { Text = "Yeni Taşeron" };
    private readonly SimpleButton _editButton = new() { Text = "Düzenle" };
    private readonly SimpleButton _deleteButton = new() { Text = "Sil / Pasife Al" };
    private readonly SimpleButton _exportButton = new() { Text = "Excel'e Aktar" };

    public SubcontractorModuleControl(
        ISubcontractorService subcontractorService,
        IAuthorizationService authorizationService,
        ISessionContext sessionContext)
    {
        _subcontractorService = subcontractorService ?? throw new ArgumentNullException(nameof(subcontractorService));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _gridView = new GridView(_gridControl);

        ModuleTitle = "Taşeron Firmalar";
        ConfigureGrid();
        var actionPanel = BuildActionPanel();

        _gridControl.Dock = DockStyle.Fill;
        Controls.Add(_gridControl);
        Controls.Add(actionPanel);
        _gridControl.BringToFront();

        _addButton.Click += async (_, _) => await AddSubcontractorAsync();
        _editButton.Click += async (_, _) => await EditSubcontractorAsync();
        _deleteButton.Click += async (_, _) => await DeleteSubcontractorAsync();
        _exportButton.Click += (_, _) => ExportToExcel();
        _gridView.FocusedRowChanged += (_, _) => UpdateActionButtons();
        Load += async (_, _) => await SafeRefreshAsync();
    }

    private bool CanManage => _sessionContext.CurrentRole is { } role &&
                              _authorizationService.CanManageSubcontractorsAndContracts(role);

    private SubcontractorDto? SelectedSubcontractor => _gridView.GetFocusedRow() as SubcontractorDto;

    private Control BuildActionPanel()
    {
        _addButton.Width = 130;
        _editButton.Width = 100;
        _deleteButton.Width = 140;
        _exportButton.Width = 120;
        _deleteButton.Enabled = false;

        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            Padding = new Padding(8, 6, 8, 0),
            WrapContents = false
        };
        panel.Controls.AddRange(new Control[] { _addButton, _editButton, _deleteButton, _exportButton });
        UpdateActionButtons();
        return panel;
    }

    private void ConfigureGrid()
    {
        _gridControl.MainView = _gridView;
        _gridView.OptionsBehavior.Editable = false;
        _gridView.OptionsBehavior.ReadOnly = true;
        _gridView.OptionsView.ShowAutoFilterRow = true;
        _gridView.OptionsView.ShowGroupPanel = true;
        _gridView.OptionsView.ColumnAutoWidth = false;
        _gridView.OptionsView.EnableAppearanceEvenRow = true;
        _gridView.OptionsFind.AlwaysVisible = true;
        _gridView.OptionsFind.FindNullPrompt = "Firma, yetkili veya faaliyet alanı ara...";
        _gridView.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";
        _gridView.Columns.AddRange(new[]
        {
            new GridColumn { FieldName = nameof(SubcontractorDto.CompanyName), Caption = "Firma", Width = 220, Visible = true },
            new GridColumn { FieldName = nameof(SubcontractorDto.ContactPerson), Caption = "Yetkili", Width = 150, Visible = true },
            new GridColumn { FieldName = nameof(SubcontractorDto.PhoneNumber), Caption = "Telefon", Width = 130, Visible = true },
            new GridColumn { FieldName = nameof(SubcontractorDto.Email), Caption = "E-posta", Width = 190, Visible = true },
            new GridColumn { FieldName = nameof(SubcontractorDto.TaxNumber), Caption = "Vergi No", Width = 110, Visible = true },
            new GridColumn { FieldName = nameof(SubcontractorDto.TradeCategory), Caption = "Faaliyet Alanı", Width = 160, Visible = true },
            new GridColumn { FieldName = nameof(SubcontractorDto.IsActive), Caption = "Durum", Width = 90, Visible = true }
        });
        _gridView.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == nameof(SubcontractorDto.IsActive) && e.Value is bool active)
            {
                e.DisplayText = active ? "Aktif" : "Pasif";
            }
        };
    }

    private void UpdateActionButtons()
    {
        _addButton.Enabled = CanManage;
        _editButton.Enabled = CanManage && SelectedSubcontractor != null;
        _deleteButton.Enabled = CanManage && SelectedSubcontractor != null;
    }

    public override async Task RefreshDataAsync()
    {
        _gridControl.DataSource = await _subcontractorService.GetAllSubcontractorsAsync();
        _gridView.BestFitColumns();
        UpdateActionButtons();
    }

    private async Task AddSubcontractorAsync()
    {
        if (!CanManage)
        {
            ShowWarning("Taşeron ekleme yetkiniz bulunmamaktadır.");
            return;
        }

        using var dialog = new SubcontractorEditDialog();
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            await _subcontractorService.CreateSubcontractorAsync(dialog.CreateDto);
            await SafeRefreshAsync();
            ShowInfo("Taşeron kaydı oluşturuldu.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Taşeron kaydedilirken hata oluştu.");
        }
    }

    private async Task EditSubcontractorAsync()
    {
        if (!CanManage)
        {
            ShowWarning("Taşeron düzenleme yetkiniz bulunmamaktadır.");
            return;
        }

        if (SelectedSubcontractor is not { } subcontractor)
        {
            ShowWarning("Düzenlemek için bir taşeron seçiniz.");
            return;
        }

        using var dialog = new SubcontractorEditDialog(subcontractor);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            await _subcontractorService.UpdateSubcontractorAsync(dialog.UpdateDto);
            await SafeRefreshAsync();
            ShowInfo("Taşeron kaydı güncellendi.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Taşeron güncellenirken hata oluştu.");
        }
    }

    private async Task DeleteSubcontractorAsync()
    {
        if (!CanManage)
        {
            ShowWarning("Taşeron silme yetkiniz bulunmamaktadır.");
            return;
        }

        if (SelectedSubcontractor is not { } subcontractor)
        {
            ShowWarning("Silmek için bir taşeron seçiniz.");
            return;
        }

        if (!ConfirmAction($"'{subcontractor.CompanyName}' firması silinsin veya bağlı kayıtları varsa pasife alınsın mı?", "Taşeron Silme Onayı"))
        {
            return;
        }

        try
        {
            await _subcontractorService.DeleteSubcontractorAsync(subcontractor.Id);
            await SafeRefreshAsync();
            ShowInfo("Taşeron işlemi tamamlandı.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Taşeron silinirken hata oluştu.");
        }
    }

    private void ExportToExcel()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Excel Dosyası Olarak Kaydet",
            Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
            FileName = $"Taseronlar_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _gridView.ExportToXlsx(dialog.FileName);
            ShowInfo("Taşeron listesi Excel dosyasına aktarıldı.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Taşeron listesi Excel'e aktarılırken hata oluştu.");
        }
    }

    private sealed class SubcontractorEditDialog : XtraForm
    {
        private readonly SubcontractorDto? _existing;
        private readonly TextEdit _company = new();
        private readonly TextEdit _contact = new();
        private readonly TextEdit _phone = new();
        private readonly TextEdit _email = new();
        private readonly TextEdit _taxOffice = new();
        private readonly TextEdit _taxNumber = new();
        private readonly TextEdit _trade = new();
        private readonly MemoEdit _address = new();
        private readonly CheckEdit _active = new() { Text = "Aktif" };

        public SubcontractorEditDialog(SubcontractorDto? existing = null)
        {
            _existing = existing;
            Text = existing == null ? "Yeni Taşeron" : "Taşeron Düzenle";
            ClientSize = new Size(540, 510);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;

            var layout = new DevExpress.XtraLayout.LayoutControl { Dock = DockStyle.Fill };
            layout.AddItem("Firma Adı *", _company);
            layout.AddItem("Yetkili Kişi *", _contact);
            layout.AddItem("Telefon *", _phone);
            layout.AddItem("E-posta", _email);
            layout.AddItem("Vergi Dairesi", _taxOffice);
            layout.AddItem("Vergi Kimlik No *", _taxNumber);
            layout.AddItem("Faaliyet Alanı *", _trade);
            var addressItem = layout.AddItem("Adres", _address);
            addressItem.SizeConstraintsType = DevExpress.XtraLayout.SizeConstraintsType.Custom;
            addressItem.MinSize = new Size(100, 65);
            addressItem.MaxSize = new Size(0, 80);
            if (existing != null)
            {
                layout.AddItem(string.Empty, _active);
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
                if (string.IsNullOrWhiteSpace(_company.Text) || string.IsNullOrWhiteSpace(_contact.Text) ||
                    string.IsNullOrWhiteSpace(_phone.Text) || string.IsNullOrWhiteSpace(_taxNumber.Text) ||
                    string.IsNullOrWhiteSpace(_trade.Text))
                {
                    XtraMessageBox.Show(this, "Yıldızlı alanları doldurunuz.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };

            if (existing != null)
            {
                _company.Text = existing.CompanyName;
                _contact.Text = existing.ContactPerson;
                _phone.Text = existing.PhoneNumber;
                _email.Text = existing.Email;
                _taxOffice.Text = existing.TaxOffice;
                _taxNumber.Text = existing.TaxNumber;
                _trade.Text = existing.TradeCategory;
                _address.Text = existing.Address;
                _active.Checked = existing.IsActive;
            }
            else
            {
                _active.Checked = true;
            }
            AcceptButton = save;
            CancelButton = cancel;
        }

        public CreateSubcontractorDto CreateDto => new(
            _company.Text, _contact.Text, _phone.Text, NullIfEmpty(_email.Text), NullIfEmpty(_taxOffice.Text),
            _taxNumber.Text, _trade.Text, NullIfEmpty(_address.Text));

        public UpdateSubcontractorDto UpdateDto => new(
            _existing!.Id, _company.Text, _contact.Text, _phone.Text, NullIfEmpty(_email.Text), NullIfEmpty(_taxOffice.Text),
            _taxNumber.Text, _trade.Text, NullIfEmpty(_address.Text), _active.Checked);

        private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
