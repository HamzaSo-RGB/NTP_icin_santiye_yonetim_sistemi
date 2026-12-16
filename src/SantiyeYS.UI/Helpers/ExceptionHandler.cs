using System.IO;
using DevExpress.XtraEditors;
using SantiyeYS.Business.Exceptions;

namespace SantiyeYS.UI.Helpers;

/// <summary>
/// Uygulama genelinde merkezi hata yakalama ve loglama yardımcısı.
/// </summary>
public static class ExceptionHandler
{
    private static readonly string LogDirectory = Path.Combine(AppContext.BaseDirectory, "logs");
    private static readonly string LogFilePath = Path.Combine(LogDirectory, "app-error.log");

    /// <summary>
    /// İstisnayı analiz eder; iş kuralı hatası ise uyarı gösterir, beklenmeyen hata ise loglar ve sade mesaj gösterir.
    /// </summary>
    public static void Handle(Exception exception, string? contextMessage = null)
    {
        if (exception is BusinessException businessEx)
        {
            XtraMessageBox.Show(
                businessEx.Message,
                "İş Kuralı Uyarısı",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        LogException(exception, contextMessage);

        if (IsDatabaseConnectionException(exception))
        {
            XtraMessageBox.Show(
                "Veritabanına bağlanılamadı. Lütfen SQL Server LocalDB servisinin çalıştığından emin olunuz.",
                "Veritabanı Bağlantı Hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        XtraMessageBox.Show(
            "Beklenmeyen bir sistem hatası oluştu. Lütfen işleminizi tekrar deneyiniz veya sistem yöneticinize başvurunuz.",
            "Sistem Hatası",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }

    /// <summary>
    /// Hata detaylarını yerel log dosyasına yazar (kullanıcıya yığın izi gösterilmez).
    /// </summary>
    public static void LogException(Exception exception, string? contextMessage = null)
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);
            var logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {contextMessage ?? "Unhandled Exception"}{Environment.NewLine}" +
                           $"Type: {exception.GetType().FullName}{Environment.NewLine}" +
                           $"Message: {exception.Message}{Environment.NewLine}" +
                           $"StackTrace:{Environment.NewLine}{exception.StackTrace}{Environment.NewLine}" +
                           new string('-', 80) + Environment.NewLine;

            File.AppendAllText(LogFilePath, logEntry);
        }
        catch
        {
            // Log yazma hatası uygulamayı durdurmamalıdır
        }
    }

    private static bool IsDatabaseConnectionException(Exception ex)
    {
        Exception? current = ex;
        while (current != null)
        {
            if (current.GetType().Name == "SqlException")
            {
                return true;
            }
            current = current.InnerException;
        }
        return false;
    }
}
