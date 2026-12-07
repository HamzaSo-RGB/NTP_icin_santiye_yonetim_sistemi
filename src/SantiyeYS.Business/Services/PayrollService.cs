using SantiyeYS.Business.DTOs;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.Business.Services;

/// <summary>
/// Aylık şantiye personel hakediş hesaplama servisi sözleşmesi.
/// </summary>
public interface IPayrollService
{
    /// <summary>
    /// Belirtilen şantiye, yıl ve ay için personel bazında çalışılan gün, fazla mesai, brüt kazanç, avans ve net ödenecek tutarları hesaplar.
    /// </summary>
    Task<IReadOnlyList<PayrollSummaryDto>> CalculateMonthlyPayrollAsync(int projectId, int year, int month, CancellationToken cancellationToken = default);
}

/// <summary>
/// Seçili IPayrollCalculator stratejisini kullanarak aylık hakediş tablosu üreten servis.
/// </summary>
public class PayrollService : IPayrollService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPayrollCalculator _payrollCalculator;

    public PayrollService(IUnitOfWork unitOfWork, IPayrollCalculator payrollCalculator)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _payrollCalculator = payrollCalculator ?? throw new ArgumentNullException(nameof(payrollCalculator));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PayrollSummaryDto>> CalculateMonthlyPayrollAsync(int projectId, int year, int month, CancellationToken cancellationToken = default)
    {
        var startDate = new DateTime(year, month, 1);
        var endDate = new DateTime(year, month, DateTime.DaysInMonth(year, month));

        var employees = await _unitOfWork.Repository<Employee>().GetAsync(
            e => e.ProjectId == projectId,
            q => q.OrderBy(e => e.FirstName).ThenBy(e => e.LastName),
            cancellationToken);

        if (employees.Count == 0)
        {
            return Array.Empty<PayrollSummaryDto>();
        }

        var employeeIds = employees.Select(e => e.Id).ToList();

        var attendances = await _unitOfWork.Repository<Attendance>().GetAsync(
            a => a.ProjectId == projectId && a.Date >= startDate && a.Date <= endDate,
            cancellationToken);

        var advances = await _unitOfWork.Repository<Advance>().GetAsync(
            a => employeeIds.Contains(a.EmployeeId) && a.RequestDate >= startDate && a.RequestDate <= endDate,
            cancellationToken);

        var attendanceByEmp = attendances.GroupBy(a => a.EmployeeId).ToDictionary(g => g.Key, g => (IReadOnlyList<Attendance>)g.ToList());
        var advanceByEmp = advances.GroupBy(a => a.EmployeeId).ToDictionary(g => g.Key, g => (IReadOnlyList<Advance>)g.ToList());

        var results = new List<PayrollSummaryDto>(employees.Count);
        foreach (var emp in employees)
        {
            var empAttendances = attendanceByEmp.TryGetValue(emp.Id, out var aList) ? aList : Array.Empty<Attendance>();
            var empAdvances = advanceByEmp.TryGetValue(emp.Id, out var advList) ? advList : Array.Empty<Advance>();
            results.Add(_payrollCalculator.Calculate(emp, empAttendances, empAdvances, year, month));
        }

        return results;
    }
}
