using SantiyeYS.Core.Enums;

namespace SantiyeYS.Business.DTOs;

/// <summary>
/// Günlük puantaj kaydı görüntüleme DTO'su.
/// </summary>
public record AttendanceDto(
    int Id,
    int EmployeeId,
    string EmployeeName,
    string EmployeeTitle,
    int ProjectId,
    DateTime Date,
    AttendanceStatus Status,
    decimal OvertimeHours,
    string? Notes
);

/// <summary>
/// Tekil puantaj ekleme/güncelleme DTO'su.
/// </summary>
public record UpsertAttendanceDto(
    int EmployeeId,
    int ProjectId,
    DateTime Date,
    AttendanceStatus Status,
    decimal OvertimeHours = 0,
    string? Notes = null
);

/// <summary>
/// Toplu puantaj güncelleme satır DTO'su.
/// </summary>
public record BulkAttendanceUpdateItemDto(
    int EmployeeId,
    AttendanceStatus Status,
    decimal OvertimeHours = 0,
    string? Notes = null
);

/// <summary>
/// Aylık puantaj matrisi (Personel x Gün) satır DTO'su.
/// </summary>
public record MonthlyEmployeeAttendanceRowDto(
    int EmployeeId,
    string EmployeeName,
    string Title,
    decimal DailyWage,
    IReadOnlyDictionary<int, AttendanceStatus> DailyStatuses,
    decimal TotalOvertimeHours
);

/// <summary>
/// Aylık puantaj matrisi DTO'su.
/// </summary>
public record MonthlyAttendanceMatrixDto(
    int ProjectId,
    int Year,
    int Month,
    int DaysInMonth,
    IReadOnlyList<MonthlyEmployeeAttendanceRowDto> Rows
);

/// <summary>
/// Personel aylık hakediş / ücret hesaplama sonuç DTO'su.
/// </summary>
public record PayrollSummaryDto(
    int EmployeeId,
    string EmployeeName,
    string StrategyName,
    int Year,
    int Month,
    decimal WorkedDays,
    decimal OvertimeHours,
    decimal BasePay,
    decimal OvertimePay,
    decimal GrossPay,
    decimal AdvanceDeductions,
    decimal NetPay
);

/// <summary>
/// Personel avans kaydı görüntüleme DTO'su.
/// </summary>
public record AdvanceDto(
    int Id,
    int EmployeeId,
    string EmployeeName,
    decimal Amount,
    DateTime RequestDate,
    DateTime? ApprovalDate,
    AdvanceStatus Status,
    string? Description
);

/// <summary>
/// Yeni avans talebi oluşturma DTO'su.
/// </summary>
public record CreateAdvanceDto(
    int EmployeeId,
    decimal Amount,
    DateTime RequestDate,
    string? Description = null,
    bool ConfirmIfExceedsGross = false
);

/// <summary>
/// Avans ekleme işlemi sonuç DTO'su (brüt kazanç aşımı uyarısı dahil).
/// </summary>
public record AdvanceOperationResultDto(
    bool Saved,
    bool RequiresConfirmation,
    string? WarningMessage,
    AdvanceDto? Advance
);
