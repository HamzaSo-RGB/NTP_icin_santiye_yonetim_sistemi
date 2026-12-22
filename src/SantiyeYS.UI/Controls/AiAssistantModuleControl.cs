using System.IO;
using DevExpress.XtraEditors;
using SantiyeYS.AI;
using SantiyeYS.Business.Services;

namespace SantiyeYS.UI.Controls;

/// <summary>
/// Aktif şantiye verileriyle güvenli sohbet sağlayan ekran.
/// </summary>
public sealed class AiAssistantModuleControl : BaseModuleControl
{
    private readonly IAiService _aiService;
    private readonly ISessionContext _sessionContext;
    private readonly MemoEdit _conversation = new() { Dock = DockStyle.Fill, ReadOnly = true };
    private readonly MemoEdit _question = new() { Dock = DockStyle.Fill, Height = 80 };
    private readonly SimpleButton _send = new() { Text = "Sor", Width = 100, Dock = DockStyle.Right };

    public AiAssistantModuleControl(IAiService aiService, ISessionContext sessionContext)
    {
        _aiService = aiService ?? throw new ArgumentNullException(nameof(aiService));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        ModuleTitle = "Yapay Zeka Şantiye Asistanı";
        _conversation.Properties.ReadOnly = true;
        _conversation.Text = "Güvenli sorgular: kritik stok, geciken görevler, bu ay hakediş toplamı, açık siparişler ve aktif personel sayısı. Ham SQL çalıştırılmaz; kişisel veriler filtrelenir.";
        var inputPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 92 };
        _send.Click += async (_, _) => await SendQuestionAsync();
        inputPanel.Controls.Add(_question);
        inputPanel.Controls.Add(_send);
        Controls.Add(_conversation);
        Controls.Add(inputPanel);
        _sessionContext.ActiveProjectChanged += OnActiveProjectChanged;
        Disposed += (_, _) => _sessionContext.ActiveProjectChanged -= OnActiveProjectChanged;
    }

    private void OnActiveProjectChanged(object? sender, EventArgs e)
    {
        _conversation.AppendText(Environment.NewLine + "Aktif şantiye değişti. Yeni sorular yeni şantiye için yanıtlanacaktır.");
    }

    private async Task SendQuestionAsync()
    {
        if (_sessionContext.ActiveProjectId is not int projectId)
        {
            ShowWarning("Asistanı kullanmak için önce aktif bir şantiye seçiniz.");
            return;
        }
        string question = _question.Text.Trim();
        if (string.IsNullOrWhiteSpace(question))
        {
            ShowWarning("Lütfen bir soru yazınız.");
            return;
        }
        try
        {
            _send.Enabled = false;
            string answer = await _aiService.ChatAsync(question, projectId);
            _conversation.AppendText($"{Environment.NewLine}{Environment.NewLine}Siz: {question}{Environment.NewLine}Asistan: {answer}");
            _question.Text = string.Empty;
        }
        catch (Exception ex)
        {
            HandleException(ex, "Asistan yanıtı alınırken hata oluştu.");
        }
        finally
        {
            _send.Enabled = true;
        }
    }
}
