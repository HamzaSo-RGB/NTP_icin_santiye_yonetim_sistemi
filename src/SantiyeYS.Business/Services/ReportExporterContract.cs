using SantiyeYS.Business.DTOs;

namespace SantiyeYS.Business.Services;

/// <summary>
/// Hazır rapor belgesini dosya biçimine göre dışa aktarma sözleşmesi.
/// </summary>
public interface IReportExporter
{
    /// <summary>Arayüzde gösterilecek dışa aktarma biçimi.</summary>
    string FormatName { get; }
    /// <summary>Varsayılan dosya uzantısı.</summary>
    string FileExtension { get; }
    /// <summary>Rapor belgesini belirtilen dosya yoluna yazar.</summary>
    void Export(ReportDocumentDto report, string filePath);
}
