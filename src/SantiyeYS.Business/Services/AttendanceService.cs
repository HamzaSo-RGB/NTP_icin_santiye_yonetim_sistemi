using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Enums;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.Business.Services;

/// <summary>
/// Günlük ve aylık puantaj işlemleri sözleşmesi.
/// </summary>
public interface IAttendanceService
{
    /// <summary>
    /// Belirtilen şantiye ve tarih için puantaj kayıtlarını getirir.
    /// </summary>
    Task<IReadOnlyList<AttendanceDto>> GetDailyAttendanceAsync(int projectId, DateTime date, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tekil puantaj kaydı ekler veya aynı personel+gün için varsa günceller.
    /// </summary>
    Task<AttendanceDto> UpsertAttendanceAsync(UpsertAttendanceDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Şantiyedeki tüm aktif personel için belirtilen tarihe varsayılan 'Geldi' kaydı oluşturur (tek transaction).
    /// </summary>
    Task<int> CreateDefaultDailyAttendanceAsync(int projectId, DateTime date, CancellationToken cancellationToken = default);

    /// <summary>
    /// Şantiye ve tarih için toplu puantaj durum güncellemesi yapar (tek transaction).
    /// </summary>
    Task BulkUpdateAttendanceAsync(int projectId, DateTime date, IReadOnlyList<BulkAttendanceUpdateItemDto> items, CancellationToken cancellationToken = default);

    /// <summary>
    /// Belirtilen şantiye, yıl ve ay için personel x gün puantaj matrisini N+1 sorgu olmadan döner.
    /// </summary>
    Task<MonthlyAttendanceMatrixDto> GetMonthlyMatrixAsync(int projectId, int year, int month, CancellationToken cancellationToken = default);
}

/// <summary>
/// Puantaj kuralları ve toplu/matris işlemlerini yöneten servis.
/// </summary>
public class AttendanceService : IAttendanceService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService? _authorizationService;

    public AttendanceService(
        IUnitOfWork unitOfWork,
        ISessionContext sessionContext,
        IAuthorizationService? authorizationService = null)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AttendanceDto>> GetDailyAttendanceAsync(int projectId, DateTime date, CancellationToken cancellationToken = default)
    {
        DateTime targetDate = date.Date;
        var records = await _unitOfWork.Repository<Attendance>().GetAsync(
            a => a.ProjectId == projectId && a.Date == targetDate,
            q => q.OrderBy(a => a.Employee.FirstName).ThenBy(a => a.Employee.LastName),
            cancellationToken,
            a => a.Employee);

        return records.Select(a => MapToDto(a)).ToList();
    }

    /// <inheritdoc />
    public async Task<AttendanceDto> UpsertAttendanceAsync(UpsertAttendanceDto dto, CancellationToken cancellationToken = default)
    {
        DateTime targetDate = dto.Date.Date;
        ValidateDateAndOvertime(targetDate, dto.OvertimeHours);

        var employee = await _unitOfWork.Repository<Employee>().GetByIdAsync(dto.EmployeeId, cancellationToken);
        if (employee == null)
        {
            throw new BusinessException("Personel bulunamadı.", "ATTENDANCE_EMPLOYEE_NOT_FOUND");
        }

        ValidateEmployeeEligibility(employee, dto.ProjectId);

        var existing = await _unitOfWork.Repository<Attendance>()
            .FirstOrDefaultAsync(a => a.EmployeeId == dto.EmployeeId && a.Date == targetDate, cancellationToken);

        if (existing != null)
        {
            existing.ProjectId = dto.ProjectId;
            existing.Status = dto.Status;
            existing.OvertimeHours = dto.OvertimeHours;
            existing.Notes = dto.Notes?.Trim();
            _unitOfWork.Repository<Attendance>().Update(existing);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return MapToDto(existing, employee);
        }

        var attendance = new Attendance
        {
            EmployeeId = dto.EmployeeId,
            ProjectId = dto.ProjectId,
            Date = targetDate,
            Status = dto.Status,
            OvertimeHours = dto.OvertimeHours,
            Notes = dto.Notes?.Trim()
        };

        await _unitOfWork.Repository<Attendance>().AddAsync(attendance, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDto(attendance, employee);
    }

    /// <inheritdoc />
    public async Task<int> CreateDefaultDailyAttendanceAsync(int projectId, DateTime date, CancellationToken cancellationToken = default)
    {
        DateTime targetDate = date.Date;
        ValidateDateAndOvertime(targetDate, 0);

        var activeEmployees = (await _unitOfWork.Repository<Employee>().GetAsync(
            e => e.ProjectId == projectId && e.IsActive && !e.TerminationDate.HasValue,
            cancellationToken)).ToList();

        if (activeEmployees.Count == 0)
        {
            return 0;
        }

        var existingEmployeeIds = (await _unitOfWork.Repository<Attendance>().GetAsync(
            a => a.ProjectId == projectId && a.Date == targetDate,
            cancellationToken))
            .Select(a => a.EmployeeId)
            .ToHashSet();

        int createdCount = 0;
        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            foreach (var emp in activeEmployees)
            {
                if (existingEmployeeIds.Contains(emp.Id))
                {
                    continue;
                }

                await _unitOfWork.Repository<Attendance>().AddAsync(new Attendance
                {
                    EmployeeId = emp.Id,
                    ProjectId = projectId,
                    Date = targetDate,
                    Status = AttendanceStatus.Geldi,
                    OvertimeHours = 0
                }, cancellationToken);
                createdCount++;
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);
            return createdCount;
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task BulkUpdateAttendanceAsync(int projectId, DateTime date, IReadOnlyList<BulkAttendanceUpdateItemDto> items, CancellationToken cancellationToken = default)
    {
        if (items == null || items.Count == 0)
        {
            return;
        }

        DateTime targetDate = date.Date;
        ValidateDateAndOvertime(targetDate, 0);

        var employeeIds = items.Select(i => i.EmployeeId).Distinct().ToList();
        var employees = (await _unitOfWork.Repository<Employee>().GetAsync(
            e => employeeIds.Contains(e.Id),
            cancellationToken)).ToDictionary(e => e.Id);

        var existingMap = (await _unitOfWork.Repository<Attendance>().GetAsync(
            a => employeeIds.Contains(a.EmployeeId) && a.Date == targetDate,
            cancellationToken)).ToDictionary(a => a.EmployeeId);

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            foreach (var item in items)
            {
                ValidateDateAndOvertime(targetDate, item.OvertimeHours);

                if (!employees.TryGetValue(item.EmployeeId, out var employee))
                {
                    throw new BusinessException("Listede bulunmayan bir personel için puantaj girilemez.", "ATTENDANCE_EMPLOYEE_NOT_FOUND");
                }

                ValidateEmployeeEligibility(employee, projectId);

                if (existingMap.TryGetValue(item.EmployeeId, out var existing))
                {
                    existing.ProjectId = projectId;
                    existing.Status = item.Status;
                    existing.OvertimeHours = item.OvertimeHours;
                    existing.Notes = item.Notes?.Trim();
                    _unitOfWork.Repository<Attendance>().Update(existing);
                }
                else
                {
                    await _unitOfWork.Repository<Attendance>().AddAsync(new Attendance
                    {
                        EmployeeId = item.EmployeeId,
                        ProjectId = projectId,
                        Date = targetDate,
                        Status = item.Status,
                        OvertimeHours = item.OvertimeHours,
                        Notes = item.Notes?.Trim()
                    }, cancellationToken);
                }
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<MonthlyAttendanceMatrixDto> GetMonthlyMatrixAsync(int projectId, int year, int month, CancellationToken cancellationToken = default)
    {
        int daysInMonth = DateTime.DaysInMonth(year, month);
        var startDate = new DateTime(year, month, 1);
        var endDate = new DateTime(year, month, daysInMonth);

        var employees = await _unitOfWork.Repository<Employee>().GetAsync(
            e => e.ProjectId == projectId,
            q => q.OrderBy(e => e.FirstName).ThenBy(e => e.LastName),
            cancellationToken);

        var attendances = await _unitOfWork.Repository<Attendance>().GetAsync(
            a => a.ProjectId == projectId && a.Date >= startDate && a.Date <= endDate,
            cancellationToken);

        var attendanceLookup = attendances
            .GroupBy(a => a.EmployeeId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var rows = new List<MonthlyEmployeeAttendanceRowDto>(employees.Count);
        foreach (var emp in employees)
        {
            var dailyStatuses = new Dictionary<int, AttendanceStatus>();
            decimal totalOvertime = 0;

            if (attendanceLookup.TryGetValue(emp.Id, out var empAttendances))
            {
                foreach (var att in empAttendances)
                {
                    dailyStatuses[att.Date.Day] = att.Status;
                    totalOvertime += att.OvertimeHours;
                }
            }

            rows.Add(new MonthlyEmployeeAttendanceRowDto(
                emp.Id,
                emp.FullName,
                emp.Title,
                emp.DailyWage,
                dailyStatuses,
                totalOvertime));
        }

        return new MonthlyAttendanceMatrixDto(projectId, year, month, daysInMonth, rows);
    }

    private void ValidateDateAndOvertime(DateTime targetDate, decimal overtimeHours)
    {
        if (_sessionContext.CurrentRole is { } currentRole &&
            _authorizationService != null &&
            !_authorizationService.CanManageAttendance(currentRole))
        {
            throw new BusinessException(
                "Bu işlem için yetkiniz bulunmamaktadır. Yalnızca Admin, Proje Müdürü ve Şantiye Şefi puantaj girişi yapabilir.",
                "AUTH_FORBIDDEN");
        }

        if (targetDate > DateTime.Today)
        {
            throw new BusinessException("Gelecek bir tarihe puantaj girişi yapılamaz.", "ATTENDANCE_FUTURE_DATE");
        }

        if (overtimeHours < 0 || overtimeHours > 12)
        {
            throw new BusinessException("Fazla mesai saati 0 ile 12 arasında olmalıdır.", "ATTENDANCE_OVERTIME_INVALID");
        }

        var today = DateTime.Today;
        bool isPastMonth = targetDate.Year < today.Year || (targetDate.Year == today.Year && targetDate.Month < today.Month);
        if (isPastMonth && _sessionContext.CurrentRole.HasValue)
        {
            var role = _sessionContext.CurrentRole.Value;
            if (role != RoleType.Admin && role != RoleType.ProjeMuduru)
            {
                throw new BusinessException(
                    "Geçmiş aya ait puantaj kayıtlarını yalnızca Admin ve Proje Müdürü değiştirebilir.",
                    "ATTENDANCE_PAST_MONTH_FORBIDDEN");
            }
        }
    }

    private static void ValidateEmployeeEligibility(Employee employee, int projectId)
    {
        if (!employee.IsActive || employee.TerminationDate.HasValue)
        {
            throw new BusinessException("İşten çıkış yapmış veya pasif durumdaki personele puantaj girişi yapılamaz.", "ATTENDANCE_EMPLOYEE_PASSIVE");
        }

        if (employee.ProjectId != projectId)
        {
            throw new BusinessException("Personel bu şantiyeye bağlı olmadığı için puantaj girişi yapılamaz.", "ATTENDANCE_WRONG_PROJECT");
        }
    }

    private static AttendanceDto MapToDto(Attendance a, Employee? emp = null)
    {
        var employee = emp ?? a.Employee;
        return new AttendanceDto(
            a.Id,
            a.EmployeeId,
            employee?.FullName ?? string.Empty,
            employee?.Title ?? string.Empty,
            a.ProjectId,
            a.Date,
            a.Status,
            a.OvertimeHours,
            a.Notes
        );
    }
}
