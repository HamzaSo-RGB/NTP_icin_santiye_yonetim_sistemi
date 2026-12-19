using System.Text.RegularExpressions;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Business.Validators;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.Business.Services;

/// <summary>
/// Personel CRUD, arama ve iş kuralları servis sözleşmesi.
/// </summary>
public interface IEmployeeService
{
    /// <summary>
    /// Personelleri şantiye ve arama terimine göre filtreleyerek listeler.
    /// </summary>
    Task<IReadOnlyList<EmployeeDto>> GetAllEmployeesAsync(int? projectId = null, string? searchTerm = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Kimliğe göre personel getirir.
    /// </summary>
    Task<EmployeeDto?> GetEmployeeByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Yeni personel kaydı oluşturur.
    /// </summary>
    Task<EmployeeDto> CreateEmployeeAsync(CreateEmployeeDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Mevcut personel kaydını günceller.
    /// </summary>
    Task<EmployeeDto> UpdateEmployeeAsync(UpdateEmployeeDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Personeli mantıksal olarak siler (Soft Delete).
    /// </summary>
    Task DeleteEmployeeAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Personel yönetimi ve doğrulama kuralları servisi.
/// </summary>
public partial class EmployeeService : IEmployeeService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISessionContext? _sessionContext;
    private readonly IAuthorizationService? _authorizationService;

    [GeneratedRegex(@"^(\+90|0)?5\d{9}$|^(\+90|0)?\d{10}$")]
    private static partial Regex TurkishPhoneRegex();

    public EmployeeService(
        IUnitOfWork unitOfWork,
        ISessionContext? sessionContext = null,
        IAuthorizationService? authorizationService = null)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _sessionContext = sessionContext;
        _authorizationService = authorizationService;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EmployeeDto>> GetAllEmployeesAsync(int? projectId = null, string? searchTerm = null, CancellationToken cancellationToken = default)
    {
        var employees = await _unitOfWork.Repository<Employee>().GetAsync(
            projectId.HasValue && projectId.Value > 0 ? e => e.ProjectId == projectId.Value : null,
            q => q.OrderBy(e => e.FirstName).ThenBy(e => e.LastName),
            cancellationToken,
            e => e.Project!,
            e => e.Subcontractor!);

        IEnumerable<Employee> filtered = employees;
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            string term = searchTerm.Trim().ToLowerInvariant();
            filtered = filtered.Where(e =>
                e.FirstName.ToLowerInvariant().Contains(term) ||
                e.LastName.ToLowerInvariant().Contains(term) ||
                e.Title.ToLowerInvariant().Contains(term) ||
                (e.Team != null && e.Team.ToLowerInvariant().Contains(term)));
        }

        return filtered.Select(MapToDto).ToList();
    }

    /// <inheritdoc />
    public async Task<EmployeeDto?> GetEmployeeByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var employees = await _unitOfWork.Repository<Employee>().GetAsync(
            e => e.Id == id,
            null,
            cancellationToken,
            e => e.Project!,
            e => e.Subcontractor!);

        var employee = employees.FirstOrDefault();
        return employee == null ? null : MapToDto(employee);
    }

    /// <inheritdoc />
    public async Task<EmployeeDto> CreateEmployeeAsync(CreateEmployeeDto dto, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        DateTime hireDate = (dto.HireDate ?? DateTime.Today).Date;

        await ValidateEmployeeAsync(
            excludeId: null,
            dto.FirstName,
            dto.LastName,
            dto.IdentityNumber,
            dto.PhoneNumber,
            dto.Title,
            dto.DailyWage,
            hireDate,
            terminationDate: null,
            dto.ProjectId,
            dto.SubcontractorId,
            cancellationToken);

        var employee = new Employee
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            IdentityNumber = dto.IdentityNumber.Trim(),
            PhoneNumber = NormalizePhone(dto.PhoneNumber),
            Email = dto.Email?.Trim(),
            Address = dto.Address?.Trim(),
            Title = dto.Title.Trim(),
            DailyWage = dto.DailyWage,
            Team = dto.Team?.Trim(),
            ProjectId = dto.ProjectId,
            SubcontractorId = dto.SubcontractorId,
            HireDate = hireDate,
            TerminationDate = null,
            IsActive = true
        };

        await _unitOfWork.Repository<Employee>().AddAsync(employee, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetEmployeeByIdAsync(employee.Id, cancellationToken) ?? MapToDto(employee);
    }

    /// <inheritdoc />
    public async Task<EmployeeDto> UpdateEmployeeAsync(UpdateEmployeeDto dto, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        var employee = await _unitOfWork.Repository<Employee>().GetByIdAsync(dto.Id, cancellationToken);
        if (employee == null)
        {
            throw new BusinessException("Güncellenmek istenen personel bulunamadı.", "EMPLOYEE_NOT_FOUND");
        }

        await ValidateEmployeeAsync(
            excludeId: dto.Id,
            dto.FirstName,
            dto.LastName,
            dto.IdentityNumber,
            dto.PhoneNumber,
            dto.Title,
            dto.DailyWage,
            dto.HireDate.Date,
            dto.TerminationDate?.Date,
            dto.ProjectId,
            dto.SubcontractorId,
            cancellationToken);

        employee.FirstName = dto.FirstName.Trim();
        employee.LastName = dto.LastName.Trim();
        employee.IdentityNumber = dto.IdentityNumber.Trim();
        employee.PhoneNumber = NormalizePhone(dto.PhoneNumber);
        employee.Email = dto.Email?.Trim();
        employee.Address = dto.Address?.Trim();
        employee.Title = dto.Title.Trim();
        employee.DailyWage = dto.DailyWage;
        employee.Team = dto.Team?.Trim();
        employee.ProjectId = dto.ProjectId;
        employee.SubcontractorId = dto.SubcontractorId;
        employee.HireDate = dto.HireDate.Date;
        employee.TerminationDate = dto.TerminationDate?.Date;
        employee.IsActive = !dto.TerminationDate.HasValue;

        _unitOfWork.Repository<Employee>().Update(employee);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetEmployeeByIdAsync(employee.Id, cancellationToken) ?? MapToDto(employee);
    }

    /// <inheritdoc />
    public async Task DeleteEmployeeAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        var employee = await _unitOfWork.Repository<Employee>().GetByIdAsync(id, cancellationToken);
        if (employee == null)
        {
            throw new BusinessException("Silinmek istenen personel bulunamadı.", "EMPLOYEE_NOT_FOUND");
        }

        _unitOfWork.Repository<Employee>().Delete(employee);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private void EnsureManagePermission()
    {
        if (_sessionContext?.CurrentRole is { } role &&
            _authorizationService != null &&
            !_authorizationService.CanManageEmployeesAndAdvances(role))
        {
            throw new BusinessException(
                "Bu işlem için yetkiniz bulunmamaktadır. Yalnızca Admin ve Proje Müdürü personel ekleyebilir, düzenleyebilir veya silebilir.",
                "AUTH_FORBIDDEN");
        }
    }

    private async Task ValidateEmployeeAsync(
        int? excludeId,
        string firstName,
        string lastName,
        string identityNumber,
        string phoneNumber,
        string title,
        decimal dailyWage,
        DateTime hireDate,
        DateTime? terminationDate,
        int? projectId,
        int? subcontractorId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
        {
            throw new BusinessException("Personel adı ve soyadı zorunludur.", "EMPLOYEE_NAME_EMPTY");
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new BusinessException("Personel unvanı zorunludur.", "EMPLOYEE_TITLE_EMPTY");
        }

        if (!TurkishIdentityValidator.IsValid(identityNumber))
        {
            throw new BusinessException("Geçersiz T.C. Kimlik Numarası. 11 haneli resmi doğrulama kurallarına uygun bir numara giriniz.", "EMPLOYEE_TCKN_INVALID");
        }

        string normalizedPhone = NormalizePhone(phoneNumber);
        if (string.IsNullOrWhiteSpace(normalizedPhone) || !TurkishPhoneRegex().IsMatch(normalizedPhone))
        {
            throw new BusinessException("Geçerli bir telefon numarası giriniz (örn: 05321234567).", "EMPLOYEE_PHONE_INVALID");
        }

        if (dailyWage <= 0)
        {
            throw new BusinessException("Günlük yevmiye tutarı sıfırdan büyük olmalıdır.", "EMPLOYEE_WAGE_INVALID");
        }

        if (hireDate.Date > DateTime.Today)
        {
            throw new BusinessException("İşe giriş tarihi bugünden ileri bir tarih olamaz.", "EMPLOYEE_HIRE_DATE_FUTURE");
        }

        if (terminationDate.HasValue && terminationDate.Value.Date < hireDate.Date)
        {
            throw new BusinessException("İşten çıkış tarihi işe giriş tarihinden önce olamaz.", "EMPLOYEE_TERMINATION_DATE_INVALID");
        }

        string trimmedTckn = identityNumber.Trim();
        bool tcknExists = await _unitOfWork.Repository<Employee>().AnyAsync(
            e => e.IdentityNumber == trimmedTckn && (!excludeId.HasValue || e.Id != excludeId.Value),
            cancellationToken);

        if (tcknExists)
        {
            throw new BusinessException("Bu T.C. Kimlik Numarası ile kayıtlı başka bir personel zaten mevcuttur.", "EMPLOYEE_TCKN_DUPLICATE");
        }

        if (projectId.HasValue)
        {
            bool projectExists = await _unitOfWork.Repository<Project>().AnyAsync(p => p.Id == projectId.Value, cancellationToken);
            if (!projectExists)
            {
                throw new BusinessException("Seçilen şantiye projesi bulunamadı.", "EMPLOYEE_PROJECT_NOT_FOUND");
            }
        }

        if (subcontractorId.HasValue)
        {
            bool subExists = await _unitOfWork.Repository<Subcontractor>().AnyAsync(s => s.Id == subcontractorId.Value, cancellationToken);
            if (!subExists)
            {
                throw new BusinessException("Seçilen taşeron firma bulunamadı.", "EMPLOYEE_SUBCONTRACTOR_NOT_FOUND");
            }
        }
    }

    private static string NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return string.Empty;
        }

        return phone.Trim()
            .Replace(" ", string.Empty)
            .Replace("-", string.Empty)
            .Replace("(", string.Empty)
            .Replace(")", string.Empty);
    }

    private static EmployeeDto MapToDto(Employee e)
    {
        return new EmployeeDto(
            e.Id,
            e.FirstName,
            e.LastName,
            e.FullName,
            e.IdentityNumber,
            e.PhoneNumber,
            e.Email,
            e.Address,
            e.Title,
            e.DailyWage,
            e.Team,
            e.ProjectId,
            e.Project?.Name,
            e.SubcontractorId,
            e.Subcontractor?.CompanyName,
            e.HireDate,
            e.TerminationDate,
            e.IsActive && !e.TerminationDate.HasValue
        );
    }
}
