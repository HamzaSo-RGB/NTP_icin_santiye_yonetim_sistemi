using System.Data;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Services;

namespace SantiyeYS.UI.Services;

/// <summary>
/// DevExpress dışa aktarma işlemlerinde ortak rapor tablosu oluşturucusu.
/// </summary>
internal static class ReportExportGridFactory
{
    public static GridControl Create(ReportDocumentDto report)
    {
        var table = new DataTable();
        table.Columns.Add("Rapor Başlığı");
        table.Columns.Add("Oluşturulma Tarihi");
        foreach (string column in report.ColumnHeaders) table.Columns.Add(column);
        var titleValues = new object[table.Columns.Count];
        titleValues[0] = report.Title;
        titleValues[1] = report.GeneratedAt.ToString("dd.MM.yyyy HH:mm");
        table.Rows.Add(titleValues);
        foreach (var row in report.Rows)
        {
            var values = new object[table.Columns.Count];
            values[0] = string.Empty;
            values[1] = string.Empty;
            for (int index = 0; index < row.Count && index + 2 < values.Length; index++) values[index + 2] = row[index];
            table.Rows.Add(values);
        }
        var grid = new GridControl { DataSource = table };
        var view = new GridView(grid)
        {
            OptionsBehavior = { Editable = false },
            OptionsView = { ShowGroupPanel = false, ColumnAutoWidth = false }
        };
        grid.MainView = view;
        view.BestFitColumns();
        return grid;
    }
}

/// <summary>
/// Raporları DevExpress yazdırma altyapısıyla PDF biçiminde dışa aktarır.
/// </summary>
public sealed class PdfReportExporter : IReportExporter
{
    public string FormatName => "PDF";
    public string FileExtension => ".pdf";

    public void Export(ReportDocumentDto report, string filePath)
    {
        using var grid = ReportExportGridFactory.Create(report);
        grid.ExportToPdf(filePath);
    }
}

/// <summary>
/// Raporları DevExpress grid dışa aktarma altyapısıyla Excel biçiminde dışa aktarır.
/// </summary>
public sealed class ExcelReportExporter : IReportExporter
{
    public string FormatName => "Excel";
    public string FileExtension => ".xlsx";

    public void Export(ReportDocumentDto report, string filePath)
    {
        using var grid = ReportExportGridFactory.Create(report);
        grid.ExportToXlsx(filePath);
    }
}
