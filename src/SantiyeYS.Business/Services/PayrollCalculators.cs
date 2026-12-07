using SantiyeYS.Business.DTOs;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Enums;

namespace SantiyeYS.Business.Services;

/// <summary>
/// Personel aylık hakediş / ücret hesaplama stratejisi arayüzü (Strategy Pattern).
/// </summary>
public interface IPayrollCalculator
{
    /// <summary>
    /// Hesaplama stratejisinin adı.
    /// </summary>
    string StrategyName { get; }

    /// <summary>
    /// Personelin ilgili ay puantaj ve avans kayıtlarına göre hakediş özetini hesaplar.
    /// </summary>
    PayrollSummaryDto Calculate(
        Employee employee,
        IReadOnlyList<Attendance> attendances,
        IReadOnlyList<Advance> advances,
        int year,
        int month);
}

/// <summary>
/// Günlük yevmiye esaslı ücret hesaplama stratejisi (çalışılan gün x yevmiye + %50 zamlı fazla mesai).
/// </summary>
public class DailyWagePayrollCalculator : IPayrollCalculator
{
    public string StrategyName => "Günlük Yevmiye Esaslı";

    public PayrollSummaryDto Calculate(
        Employee employee,
        IReadOnlyList<Attendance> attendances,
        IReadOnlyList<Advance> advances,
        int year,
        int month)
    {
        decimal workedDays = 0m;
        decimal overtimeHours = 0m;

        foreach (var att in attendances)
        {
            workedDays += att.Status switch
            {
                AttendanceStatus.Geldi => 1.0m,
                AttendanceStatus.HaftaTatili => 1.0m,
                AttendanceStatus.ResmiTatil => 1.0m,
                AttendanceStatus.YillikIzin => 1.0m,
                AttendanceStatus.YarimGun => 0.5m,
                _ => 0m
            };
            overtimeHours += att.OvertimeHours;
        }

        decimal basePay = Math.Round(workedDays * employee.DailyWage, 2);
        decimal hourlyRate = employee.DailyWage / 8m;
        decimal overtimePay = Math.Round(overtimeHours * hourlyRate * 1.5m, 2);
        decimal grossPay = basePay + overtimePay;

        decimal advanceDeductions = advances
            .Where(a => a.Status is AdvanceStatus.Onaylandi or AdvanceStatus.Odendi)
            .Sum(a => a.Amount);

        decimal netPay = Math.Max(0m, grossPay - advanceDeductions);

        return new PayrollSummaryDto(
            employee.Id,
            employee.FullName,
            StrategyName,
            year,
            month,
            workedDays,
            overtimeHours,
            basePay,
            overtimePay,
            grossPay,
            advanceDeductions,
            netPay);
    }
}

/// <summary>
/// Aylık sabit maaş esaslı ücret hesaplama stratejisi (30 günlük taban maaştan devamsızlık kesintisi + fazla mesai).
/// </summary>
public class MonthlyFixedPayrollCalculator : IPayrollCalculator
{
    public string StrategyName => "Aylık Sabit Maaş Esaslı";

    public PayrollSummaryDto Calculate(
        Employee employee,
        IReadOnlyList<Attendance> attendances,
        IReadOnlyList<Advance> advances,
        int year,
        int month)
    {
        decimal unpaidDays = 0m;
        decimal overtimeHours = 0m;

        foreach (var att in attendances)
        {
            unpaidDays += att.Status switch
            {
                AttendanceStatus.Gelmedi => 1.0m,
                AttendanceStatus.YarimGun => 0.5m,
                _ => 0m
            };
            overtimeHours += att.OvertimeHours;
        }

        decimal workedDays = Math.Max(0m, 30m - unpaidDays);
        decimal basePay = Math.Round(workedDays * employee.DailyWage, 2);
        decimal hourlyRate = employee.DailyWage / 8m;
        decimal overtimePay = Math.Round(overtimeHours * hourlyRate * 1.5m, 2);
        decimal grossPay = basePay + overtimePay;

        decimal advanceDeductions = advances
            .Where(a => a.Status is AdvanceStatus.Onaylandi or AdvanceStatus.Odendi)
            .Sum(a => a.Amount);

        decimal netPay = Math.Max(0m, grossPay - advanceDeductions);

        return new PayrollSummaryDto(
            employee.Id,
            employee.FullName,
            StrategyName,
            year,
            month,
            workedDays,
            overtimeHours,
            basePay,
            overtimePay,
            grossPay,
            advanceDeductions,
            netPay);
    }
}
