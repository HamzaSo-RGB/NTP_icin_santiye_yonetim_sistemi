using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Enums;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.Business.Services;

/// <summary>
/// Personel avans işlemleri sözleşmesi.
/// </summary>
public interface IAdvanceService
{
    /// <summary>
    /// Personel veya tüm şantiye avanslarını listeler.
    /// </summary>
    Task<IReadOnlyList<AdvanceDto>> GetAdvancesAsync(int? employeeId = null, int? projectId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Yeni avans kaydı ekler. Tutar o ayın brüt kazancını aşarsa onay uyarısı döner.
    /// </summary>
    Task<AdvanceOperationResultDto> CreateAdvanceAsync(CreateAdvanceDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Avans kaydını mantıksal olarak siler (Soft Delete).
    /// </summary>
    Task DeleteAdvanceAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Avans kuralları, brüt kazanç aşımı uyarısı ve yetkilendirme servisi.
/// </summary>
public class AdvanceService : IAdvanceService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;
    private readonly IPayrollCalculator _payrollCalculator;

    public AdvanceService(
        IUnitOfWork unitOfWork,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService,
        IPayrollCalculator payrollCalculator)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
        _payrollCalculator = payrollCalculator ?? throw new ArgumentNullException(nameof(payrollCalculator));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AdvanceDto>> GetAdvancesAsync(int? employeeId = null, int? projectId = null, CancellationToken cancellationToken = default)
    {
        var advances = await _unitOfWork.Repository<Advance>().GetAsync(
            a => (!employeeId.HasValue || a.EmployeeId == employeeId.Value) &&
                 (!projectId.HasValue || a.Employee.ProjectId == projectId.Value),
            q => q.OrderByDescending(a => a.RequestDate),
            cancellationToken,
            a => a.Employee);

        return advances.Select(a => MapToDto(a, a.Employee)).ToList();
    }

    /// <inheritdoc />
    public async Task<AdvanceOperationResultDto> CreateAdvanceAsync(CreateAdvanceDto dto, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();

        if (dto.Amount <= 0)
        {
            throw new BusinessException("Avans tutarı sıfırdan büyük olmalıdır.", "ADVANCE_AMOUNT_INVALID");
        }

        DateTime requestDate = dto.RequestDate.Date;
        if (requestDate > DateTime.Today)
        {
            throw new BusinessException("Gelecek bir tarihe avans kaydı girilemez.", "ADVANCE_FUTURE_DATE");
        }

        var employee = await _unitOfWork.Repository<Employee>().GetByIdAsync(dto.EmployeeId, cancellationToken);
        if (employee == null)
        {
            throw new BusinessException("Personel bulunamadı.", "ADVANCE_EMPLOYEE_NOT_FOUND");
        }

        if (!employee.IsActive || employee.TerminationDate.HasValue)
        {
            throw new BusinessException("İşten çıkış yapmış veya pasif durumdaki personele avans verilemez.", "ADVANCE_EMPLOYEE_PASSIVE");
        }

        // O ayın o ana kadarki brüt kazancı ile mevcut avanslar + yeni avans karşılaştırması
        var monthStart = new DateTime(requestDate.Year, requestDate.Month, 1);
        var monthEnd = new DateTime(requestDate.Year, requestDate.Month, DateTime.DaysInMonth(requestDate.Year, requestDate.Month));

        var monthAttendances = (await _unitOfWork.Repository<Attendance>().GetAsync(
            a => a.EmployeeId == dto.EmployeeId && a.Date >= monthStart && a.Date <= requestDate,
            cancellationToken)).ToList();

        var monthAdvances = (await _unitOfWork.Repository<Advance>().GetAsync(
            a => a.EmployeeId == dto.EmployeeId && a.RequestDate >= monthStart && a.RequestDate <= monthEnd,
            cancellationToken)).ToList();

        var payroll = _payrollCalculator.Calculate(employee, monthAttendances, monthAdvances, requestDate.Year, requestDate.Month);
        decimal totalAdvancesWithNew = monthAdvances.Sum(a => a.Amount) + dto.Amount;

        if (!dto.ConfirmIfExceedsGross && totalAdvancesWithNew > payroll.GrossPay)
        {
            return new AdvanceOperationResultDto(
                Saved: false,
                RequiresConfirmation: true,
                WarningMessage: $"Uyarı: Toplam avans tutarı ({totalAdvancesWithNew:N2} TL), personelin bu ayki mevcut brüt kazancını ({payroll.GrossPay:N2} TL) aşmaktadır. Devam etmek istiyor musunuz?",
                Advance: null);
        }

        var advance = new Advance
        {
            EmployeeId = dto.EmployeeId,
            Amount = dto.Amount,
            RequestDate = requestDate,
            ApprovalDate = DateTime.UtcNow,
            Status = AdvanceStatus.Onaylandi,
            Description = dto.Description?.Trim()
        };

        await _unitOfWork.Repository<Advance>().AddAsync(advance, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new AdvanceOperationResultDto(
            Saved: true,
            RequiresConfirmation: false,
            WarningMessage: null,
            Advance: MapToDto(advance, employee));
    }

    /// <inheritdoc />
    public async Task DeleteAdvanceAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();

        var advance = await _unitOfWork.Repository<Advance>().GetByIdAsync(id, cancellationToken);
        if (advance == null)
        {
            throw new BusinessException("Silinmek istenen avans kaydı bulunamadı.", "ADVANCE_NOT_FOUND");
        }

        _unitOfWork.Repository<Advance>().Delete(advance);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private void EnsureManagePermission()
    {
        if (_sessionContext.CurrentRole.HasValue && !_authorizationService.CanManageEmployeesAndAdvances(_sessionContext.CurrentRole.Value))
        {
            throw new BusinessException(
                "Bu işlem için yetkiniz bulunmamaktadır. Yalnızca Admin ve Proje Müdürü avans işlemi yapabilir.",
                "AUTH_FORBIDDEN");
        }
    }

    private static AdvanceDto MapToDto(Advance a, Employee? emp)
    {
        return new AdvanceDto(
            a.Id,
            a.EmployeeId,
            emp?.FullName ?? string.Empty,
            a.Amount,
            a.RequestDate,
            a.ApprovalDate,
            a.Status,
            a.Description);
    }
}
