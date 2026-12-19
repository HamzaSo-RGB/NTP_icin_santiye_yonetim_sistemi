using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Services;
using SantiyeYS.Core.Enums;

namespace SantiyeYS.UI.Controls;

/// <summary>
/// Malzeme kataloğunu listeler ve yetkili kullanıcıların malzeme kartlarını yönetmesini sağlar.
/// </summary>
public sealed class MaterialModuleControl : BaseModuleControl
{
    private static readonly MaterialCategory[] Categories = Enum.GetValues<MaterialCategory>();
    private static readonly MaterialUnit[] Units = Enum.GetValues<MaterialUnit>();
    private readonly IMaterialService _materialService;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;
    private readonly GridControl _grid = new();
    private readonly GridView _view;
    private readonly SimpleButton _addButton = new() { Text = "Yeni Malzeme" };
    private readonly SimpleButton _editButton = new() { Text = "Düzenle" };
    private readonly SimpleButton _deleteButton = new() { Text = "Sil" };
    private readonly SimpleButton _exportButton = new() { Text = "Excel'e Aktar" };

    public MaterialModuleControl(
        IMaterialService materialService,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService)
    {
        _materialService = materialService ?? throw new ArgumentNullException(nameof(materialService));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
        _view = new GridView(_grid);
        ModuleTitle = "Malzeme Kataloğu";
        ConfigureGrid();

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(8, 6, 8, 0),
            WrapContents = false
        };
        _addButton.Width = 130;
        _editButton.Width = 100;
        _deleteButton.Width = 100;
        _exportButton.Width = 120;
        toolbar.Controls.AddRange(new Control[] { _addButton, _editButton, _deleteButton, _exportButton });
        _grid.Dock = DockStyle.Fill;
        Controls.Add(_grid);
        Controls.Add(toolbar);
        _grid.BringToFront();

        _addButton.Click += async (_, _) => await AddMaterialAsync();
        _editButton.Click += async (_, _) => await EditMaterialAsync();
        _deleteButton.Click += async (_, _) => await DeleteMaterialAsync();
        _exportButton.Click += (_, _) => ExportToExcel();
        _view.FocusedRowChanged += (_, _) => UpdateActionButtons();
        Load += async (_, _) => await SafeRefreshAsync();
    }

    private bool CanManage => _sessionContext.CurrentRole is { } role && _authorizationService.CanManageInventory(role);
    private MaterialDto? SelectedMaterial => _view.GetFocusedRow() as MaterialDto;

    public override async Task RefreshDataAsync()
    {
        _grid.DataSource = await _materialService.GetAllMaterialsAsync();
        _view.BestFitColumns();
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
        _view.OptionsFind.FindNullPrompt = "Kod, malzeme veya kategori ara...";
        _view.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";
        _view.Columns.AddRange(new[]
        {
            new GridColumn { FieldName = nameof(MaterialDto.Code), Caption = "Kod", Width = 120, Visible = true },
            new GridColumn { FieldName = nameof(MaterialDto.Name), Caption = "Malzeme", Width = 230, Visible = true },
            new GridColumn { FieldName = nameof(MaterialDto.Category), Caption = "Kategori", Width = 130, Visible = true },
            new GridColumn { FieldName = nameof(MaterialDto.Unit), Caption = "Birim", Width = 100, Visible = true },
            NumericColumn(nameof(MaterialDto.MinimumStockLevel), "Minimum Stok"),
            NumericColumn(nameof(MaterialDto.UnitPrice), "Birim Fiyat (TL)"),
            NumericColumn(nameof(MaterialDto.CurrentStock), "Toplam Stok"),
            new GridColumn { FieldName = nameof(MaterialDto.Description), Caption = "Açıklama", Width = 250, Visible = true }
        });
        _view.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Value is MaterialCategory category && e.Column.FieldName == nameof(MaterialDto.Category))
            {
                e.DisplayText = CategoryLabel(category);
            }
            else if (e.Value is MaterialUnit unit && e.Column.FieldName == nameof(MaterialDto.Unit))
            {
                e.DisplayText = UnitLabel(unit);
            }
        };
        _view.RowStyle += (_, e) =>
        {
            if (e.RowHandle >= 0 && _view.GetRow(e.RowHandle) is MaterialDto material && material.CurrentStock < material.MinimumStockLevel)
            {
                e.Appearance.BackColor = Color.MistyRose;
                e.Appearance.ForeColor = Color.DarkRed;
            }
        };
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

    private void UpdateActionButtons()
    {
        _addButton.Enabled = CanManage;
        _editButton.Enabled = CanManage && SelectedMaterial != null;
        _deleteButton.Enabled = CanManage && SelectedMaterial != null;
    }

    private async Task AddMaterialAsync()
    {
        if (!CanManage)
        {
            ShowWarning("Malzeme ekleme yetkiniz bulunmamaktadır.");
            return;
        }
        using var dialog = new MaterialEditDialog();
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            await _materialService.CreateMaterialAsync(dialog.CreateDto);
            await SafeRefreshAsync();
            ShowInfo("Malzeme kaydı oluşturuldu.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Malzeme eklenirken hata oluştu.");
        }
    }

    private async Task EditMaterialAsync()
    {
        if (!CanManage || SelectedMaterial is not { } material)
        {
            ShowWarning("Düzenlemek için yetkili kullanıcıyla malzeme seçiniz.");
            return;
        }
        using var dialog = new MaterialEditDialog(material);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            await _materialService.UpdateMaterialAsync(dialog.UpdateDto(material.Id));
            await SafeRefreshAsync();
            ShowInfo("Malzeme kaydı güncellendi.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Malzeme güncellenirken hata oluştu.");
        }
    }

    private async Task DeleteMaterialAsync()
    {
        if (!CanManage || SelectedMaterial is not { } material)
        {
            ShowWarning("Silmek için yetkili kullanıcıyla malzeme seçiniz.");
            return;
        }
        if (!ConfirmAction($"'{material.Name}' malzeme kartı silinsin mi?", "Malzeme Silme Onayı"))
        {
            return;
        }

        try
        {
            await _materialService.DeleteMaterialAsync(material.Id);
            await SafeRefreshAsync();
        }
        catch (Exception ex)
        {
            HandleException(ex, "Malzeme silinirken hata oluştu.");
        }
    }

    private void ExportToExcel()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Excel Dosyası Olarak Kaydet",
            Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
            FileName = $"Malzemeler_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
        };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }
        try
        {
            _view.ExportToXlsx(dialog.FileName);
            ShowInfo("Malzeme listesi Excel dosyasına aktarıldı.");
        }
        catch (Exception ex)
        {
            HandleException(ex, "Excel aktarımı sırasında hata oluştu.");
        }
    }

    private static string CategoryLabel(MaterialCategory category) => category switch
    {
        MaterialCategory.KabaYapi => "Kaba Yapı",
        MaterialCategory.InceYapi => "İnce Yapı",
        MaterialCategory.Elektrik => "Elektrik",
        MaterialCategory.MekanikTesisat => "Mekanik Tesisat",
        MaterialCategory.Yalitim => "Yalıtım",
        MaterialCategory.DemirCelik => "Demir Çelik",
        MaterialCategory.Kimyasal => "Kimyasal",
        _ => "Diğer"
    };

    private static string UnitLabel(MaterialUnit unit) => unit switch
    {
        MaterialUnit.Adet => "Adet",
        MaterialUnit.Kilogram => "Kilogram",
        MaterialUnit.Ton => "Ton",
        MaterialUnit.Metre => "Metre",
        MaterialUnit.Metrekare => "Metrekare",
        MaterialUnit.Metrekup => "Metreküp",
        MaterialUnit.Torba => "Torba",
        _ => "Litre"
    };

    private sealed class MaterialEditDialog : XtraForm
    {
        private readonly TextEdit _code = new();
        private readonly TextEdit _name = new();
        private readonly ComboBoxEdit _category = new();
        private readonly ComboBoxEdit _unit = new();
        private readonly SpinEdit _minimumStock = new();
        private readonly SpinEdit _unitPrice = new();
        private readonly MemoEdit _description = new();
        private readonly bool _isEdit;

        public MaterialEditDialog(MaterialDto? material = null)
        {
            _isEdit = material != null;
            Text = _isEdit ? "Malzeme Düzenle" : "Yeni Malzeme";
            ClientSize = new Size(520, 430);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;

            _code.Text = material?.Code ?? string.Empty;
            _name.Text = material?.Name ?? string.Empty;
            _category.Properties.Items.AddRange(Categories.Select(CategoryLabel).ToArray());
            _unit.Properties.Items.AddRange(Units.Select(UnitLabel).ToArray());
            _category.SelectedIndex = material == null ? 0 : Array.IndexOf(Categories, material.Category);
            _unit.SelectedIndex = material == null ? 0 : Array.IndexOf(Units, material.Unit);
            ConfigureNumber(_minimumStock, 0, 1000000000, material?.MinimumStockLevel ?? 0);
            ConfigureNumber(_unitPrice, 0, 1000000000, material?.UnitPrice ?? 0);
            _description.Text = material?.Description ?? string.Empty;

            var layout = new DevExpress.XtraLayout.LayoutControl { Dock = DockStyle.Fill };
            layout.AddItem("Malzeme Kodu *", _code);
            layout.AddItem("Malzeme Adı *", _name);
            layout.AddItem("Kategori", _category);
            layout.AddItem("Birim", _unit);
            layout.AddItem("Minimum Stok", _minimumStock);
            layout.AddItem("Birim Fiyat (TL)", _unitPrice);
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
                if (string.IsNullOrWhiteSpace(_code.Text) || string.IsNullOrWhiteSpace(_name.Text) || _category.SelectedIndex < 0 || _unit.SelectedIndex < 0)
                {
                    XtraMessageBox.Show(this, "Kod, ad, kategori ve birim alanlarını doldurunuz.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };
            AcceptButton = save;
            CancelButton = cancel;
        }

        public CreateMaterialDto CreateDto => new(
            _code.Text,
            _name.Text,
            Categories[_category.SelectedIndex],
            Units[_unit.SelectedIndex],
            _minimumStock.Value,
            _unitPrice.Value,
            _description.Text);

        public UpdateMaterialDto UpdateDto(int id) => new(
            id,
            _code.Text,
            _name.Text,
            Categories[_category.SelectedIndex],
            Units[_unit.SelectedIndex],
            _minimumStock.Value,
            _unitPrice.Value,
            _description.Text);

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
