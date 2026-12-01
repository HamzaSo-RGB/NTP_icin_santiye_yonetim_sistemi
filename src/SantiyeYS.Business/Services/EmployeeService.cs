using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.Business.Services;

public interface IEmployeeService
{
    Task<IReadOnlyList<EmployeeDto>> GetAllEmployeesAsync(CancellationToken cancellationToken = default);
    Task<EmployeeDto?> GetEmployeeByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<EmployeeDto> CreateEmployeeAsync(CreateEmployeeDto dto, CancellationToken cancellationToken = default);
    Task DeleteEmployeeAsync(int id, CancellationToken cancellationToken = default);
}

public class EmployeeService : IEmployeeService
{
    private readonly IUnitOfWork _unitOfWork;

    public EmployeeService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<IReadOnlyList<EmployeeDto>> GetAllEmployeesAsync(CancellationToken cancellationToken = default)
    {
        var employees = await _unitOfWork.Repository<Employee>().GetAsync(
            null,
            q => q.OrderBy(e => e.FirstName).ThenBy(e => e.LastName),
            cancellationToken);

        return employees.Select(e => new EmployeeDto(
            e.Id,
            e.FirstName,
            e.LastName,
            e.FullName,
            e.IdentityNumber,
            e.PhoneNumber,
            e.Email,
            e.Title,
            e.DailyWage,
            e.Team,
            e.IsActive
        )).ToList();
    }

    public async Task<EmployeeDto?> GetEmployeeByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var employee = await _unitOfWork.Repository<Employee>().GetByIdAsync(id, cancellationToken);
        if (employee == null) return null;

        return new EmployeeDto(
            employee.Id,
            employee.FirstName,
            employee.LastName,
            employee.FullName,
            employee.IdentityNumber,
            employee.PhoneNumber,
            employee.Email,
            employee.Title,
            employee.DailyWage,
            employee.Team,
            employee.IsActive
        );
    }

    public async Task<EmployeeDto> CreateEmployeeAsync(CreateEmployeeDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.FirstName) || string.IsNullOrWhiteSpace(dto.LastName))
            throw new BusinessException("Personel adı ve soyadı zorunludur.", "EMPLOYEE_NAME_EMPTY");

        if (string.IsNullOrWhiteSpace(dto.IdentityNumber) || dto.IdentityNumber.Trim().Length != 11)
            throw new BusinessException("Geçerli bir 11 haneli T.C. Kimlik Numarası girilmelidir.", "EMPLOYEE_TCKN_INVALID");

        if (dto.DailyWage <= 0)
            throw new BusinessException("Günlük yevmiye tutarı sıfırdan büyük olmalıdır.", "EMPLOYEE_WAGE_INVALID");

        bool tcknExists = await _unitOfWork.Repository<Employee>().AnyAsync(e => e.IdentityNumber == dto.IdentityNumber.Trim(), cancellationToken);
        if (tcknExists)
            throw new BusinessException("Bu T.C. Kimlik Numarası ile kayıtlı personel zaten mevcuttur.", "EMPLOYEE_TCKN_DUPLICATE");

        var employee = new Employee
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            IdentityNumber = dto.IdentityNumber.Trim(),
            PhoneNumber = dto.PhoneNumber.Trim(),
            Email = dto.Email?.Trim(),
            Address = dto.Address?.Trim(),
            Title = dto.Title.Trim(),
            DailyWage = dto.DailyWage,
            Team = dto.Team?.Trim(),
            IsActive = true
        };

        await _unitOfWork.Repository<Employee>().AddAsync(employee, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new EmployeeDto(
            employee.Id,
            employee.FirstName,
            employee.LastName,
            employee.FullName,
            employee.IdentityNumber,
            employee.PhoneNumber,
            employee.Email,
            employee.Title,
            employee.DailyWage,
            employee.Team,
            employee.IsActive
        );
    }

    public async Task DeleteEmployeeAsync(int id, CancellationToken cancellationToken = default)
    {
        var employee = await _unitOfWork.Repository<Employee>().GetByIdAsync(id, cancellationToken);
        if (employee == null)
            throw new BusinessException("Silinmek istenen personel bulunamadı.", "EMPLOYEE_NOT_FOUND");

        _unitOfWork.Repository<Employee>().Delete(employee);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
