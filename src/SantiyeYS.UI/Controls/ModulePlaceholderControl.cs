using DevExpress.XtraEditors;
using SantiyeYS.Core.Enums;

namespace SantiyeYS.UI.Controls;

/// <summary>
/// Henüz detay ekranı geliştirilmemiş modüller için şablon sekme kontrolü.
/// </summary>
public class ModulePlaceholderControl : BaseModuleControl
{
    private readonly AppModule _module;
    private readonly LabelControl _lblDescription;

    public ModulePlaceholderControl(AppModule module, string title, string description)
    {
        _module = module;
        ModuleTitle = title;

        var centerPanel = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
            Padding = new Padding(24)
        };

        _lblDescription = new LabelControl
        {
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Text = $"{title}\n\n{description}\n\nBu modülün ekranları sonraki geliştirme fazında eklenecektir."
        };
        _lblDescription.Appearance.Font = new Font("Segoe UI", 10.5F, FontStyle.Regular);
        _lblDescription.Appearance.Options.UseFont = true;

        centerPanel.Controls.Add(_lblDescription);
        Controls.Add(centerPanel);
        centerPanel.BringToFront();
    }

    public override string ModuleKey => $"Placeholder_{_module}";
}
