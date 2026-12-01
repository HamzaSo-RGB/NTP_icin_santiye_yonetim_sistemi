using System.ComponentModel;
using DevExpress.XtraEditors;
using SantiyeYS.UI.Helpers;

namespace SantiyeYS.UI.Controls;

/// <summary>
/// Tüm uygulama modül ekranları (UserControl) için ortak soyut temel sınıf.
/// Ortak başlık çubuğu, yenileme ve hata gösterme altyapısı sunar.
/// </summary>
public abstract class BaseModuleControl : XtraUserControl
{
    private readonly PanelControl _headerPanel;
    private readonly LabelControl _lblTitle;
    private readonly SimpleButton _btnHeaderRefresh;

    protected BaseModuleControl()
    {
        _headerPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 46,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
            Padding = new Padding(12, 8, 12, 8)
        };

        _lblTitle = new LabelControl
        {
            Dock = DockStyle.Left,
            AutoSizeMode = LabelAutoSizeMode.None,
            Width = 500,
            Text = "Modül"
        };
        _lblTitle.Appearance.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _lblTitle.Appearance.Options.UseFont = true;
        _lblTitle.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

        _btnHeaderRefresh = new SimpleButton
        {
            Dock = DockStyle.Right,
            Text = "Yenile",
            Width = 90
        };
        _btnHeaderRefresh.Click += async (_, _) => await SafeRefreshAsync();

        _headerPanel.Controls.Add(_lblTitle);
        _headerPanel.Controls.Add(_btnHeaderRefresh);

        Controls.Add(_headerPanel);
    }

    /// <summary>
    /// Modülün sekme ve başlık çubuğunda gösterilecek adı.
    /// </summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public virtual string ModuleTitle
    {
        get => _lblTitle.Text;
        protected set => _lblTitle.Text = value;
    }

    /// <summary>
    /// Sekme tekilliği için modül anahtarı.
    /// </summary>
    public virtual string ModuleKey => GetType().FullName ?? ModuleTitle;

    /// <summary>
    /// Modül verilerini asenkron olarak yeniler.
    /// </summary>
    public virtual Task RefreshDataAsync() => Task.CompletedTask;

    /// <summary>
    /// Yenileme işlemini merkezi hata yönetimi ile çalıştırır.
    /// </summary>
    protected async Task SafeRefreshAsync()
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            await RefreshDataAsync();
        }
        catch (Exception ex)
        {
            HandleException(ex, $"{ModuleTitle} yenilenirken hata oluştu.");
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    protected void ShowInfo(string message, string title = "Bilgi")
    {
        XtraMessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    protected void ShowWarning(string message, string title = "Uyarı")
    {
        XtraMessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    protected void ShowError(string message, string title = "Hata")
    {
        XtraMessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    protected bool ConfirmAction(string message, string title = "Onay")
    {
        return XtraMessageBox.Show(
            message,
            title,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question) == DialogResult.Yes;
    }

    protected void HandleException(Exception ex, string? contextMessage = null)
    {
        ExceptionHandler.Handle(ex, contextMessage);
    }
}
