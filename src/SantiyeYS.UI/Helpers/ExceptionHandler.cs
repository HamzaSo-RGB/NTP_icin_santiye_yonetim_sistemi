using System.IO;
using System.Text;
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
    /// Hata log dosyasının tam yolunu döner.
    /// </summary>
    public static string CurrentLogFilePath => LogFilePath;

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

        if (IsDataSaveException(exception))
        {
            XtraMessageBox.Show(
                "Veriler kaydedilirken bir hata oluştu, ayrıntı log dosyasında.",
                "Veri Kaydetme Hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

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
    /// Hata detaylarını ve tüm InnerException zincirini yerel log dosyasına yazar (kişisel veri loglanmaz).
    /// </summary>
    public static void LogException(Exception exception, string? contextMessage = null)
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);
            var sb = new StringBuilder();
            sb.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {contextMessage ?? "Unhandled Exception"}");
            AppendExceptionChain(sb, exception, depth: 0);
            sb.AppendLine($"StackTrace:{Environment.NewLine}{exception.StackTrace}");
            sb.AppendLine(new string('-', 80));

            File.AppendAllText(LogFilePath, sb.ToString(), Encoding.UTF8);
        }
        catch
        {
            // Log yazma hatası uygulamayı durdurmamalıdır
        }
    }

    /// <summary>
    /// İstisnanın veri kaydetme hatası (DbUpdateException) olup olmadığını belirler.
    /// </summary>
    public static bool IsDataSaveException(Exception ex)
    {
        Exception? current = ex;
        while (current != null)
        {
            string typeName = current.GetType().Name;
            if (typeName == "DbUpdateException" || typeName == "DbUpdateConcurrencyException")
            {
                return true;
            }
            current = current.InnerException;
        }
        return false;
    }

    /// <summary>
    /// İstisnanın SQL Server bağlantı hatası olup olmadığını belirler (DbUpdateException hariç).
    /// </summary>
    public static bool IsDatabaseConnectionException(Exception ex)
    {
        if (IsDataSaveException(ex))
        {
            return false;
        }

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

    private static void AppendExceptionChain(StringBuilder sb, Exception ex, int depth)
    {
        string prefix = depth == 0 ? "" : $"InnerException[{depth}] ";
        sb.AppendLine($"{prefix}Type: {ex.GetType().FullName}");
        sb.AppendLine($"{prefix}Message: {ex.Message}");

        if (ex.GetType().Name == "SqlException")
        {
            var numberProp = ex.GetType().GetProperty("Number");
            if (numberProp?.GetValue(ex) is int sqlNumber)
            {
                sb.AppendLine($"{prefix}SqlErrorNumber: {sqlNumber}");
            }
        }

        if (ex.InnerException != null && depth < 10)
        {
            AppendExceptionChain(sb, ex.InnerException, depth + 1);
        }
    }
}
