namespace SantiyeYS.Business.DTOs;

/// <summary>
/// Dashboard KPI ve grafik verileri.
/// </summary>
public record DashboardDto(
    int ActiveEmployeeCount,
    int MonthlyAttendanceDays,
    int OverdueTaskCount,
    int CriticalStockCount,
    int OpenPurchaseOrderCount,
    decimal MonthlyProgressPaymentTotal,
    IReadOnlyList<TaskStatusSliceDto> TaskStatuses,
    IReadOnlyList<MonthlyProgressPaymentDto> MonthlyProgressPayments);

/// <summary>Görev durumu dağılımı dilimi.</summary>
public record TaskStatusSliceDto(string Status, int Count);

/// <summary>Aylık hakediş toplamı.</summary>
public record MonthlyProgressPaymentDto(string Month, decimal Amount);

/// <summary>
/// Dışa aktarılabilir rapor verisi.
/// </summary>
public record ReportDocumentDto(
    string Title,
    DateTime GeneratedAt,
    IReadOnlyList<string> ColumnHeaders,
    IReadOnlyList<IReadOnlyList<string>> Rows);
