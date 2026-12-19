using System.Net.Mail;
using System.Text.RegularExpressions;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Business.Validators;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Enums;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.Business.Services;

/// <summary>
/// Taşeron firma CRUD ve iş kuralları servis sözleşmesi.
/// </summary>
public interface ISubcontractorService
{
    Task<IReadOnlyList<SubcontractorDto>> GetAllSubcontractorsAsync(string? searchTerm = null, CancellationToken cancellationToken = default);
    Task<SubcontractorDto?> GetSubcontractorByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<SubcontractorDto> CreateSubcontractorAsync(CreateSubcontractorDto dto, CancellationToken cancellationToken = default);
    Task<SubcontractorDto> UpdateSubcontractorAsync(UpdateSubcontractorDto dto, CancellationToken cancellationToken = default);
    Task DeleteSubcontractorAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Taşeron firma yönetimi ve doğrulama kuralları servisi.
/// </summary>
public partial class SubcontractorService : ISubcontractorService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISessionContext? _sessionContext;
    private readonly IAuthorizationService? _authorizationService;

    [GeneratedRegex(@"^(\+90|0)?5\d{9}$|^(\+90|0)?\d{10}$")]
    private static partial Regex TurkishPhoneRegex();

    public SubcontractorService(
        IUnitOfWork unitOfWork,
        ISessionContext? sessionContext = null,
        IAuthorizationService? authorizationService = null)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _sessionContext = sessionContext;
        _authorizationService = authorizationService;
    }

    public async Task<IReadOnlyList<SubcontractorDto>> GetAllSubcontractorsAsync(string? searchTerm = null, CancellationToken cancellationToken = default)
    {
        var list = await _unitOfWork.Repository<Subcontractor>().GetAsync(
            null,
            q => q.OrderBy(s => s.CompanyName),
            cancellationToken);

        IEnumerable<Subcontractor> filtered = list;
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            string term = searchTerm.Trim().ToLowerInvariant();
            filtered = filtered.Where(s =>
                s.CompanyName.ToLowerInvariant().Contains(term) ||
                s.TradeCategory.ToLowerInvariant().Contains(term) ||
                s.ContactPerson.ToLowerInvariant().Contains(term));
        }

        return filtered.Select(MapToDto).ToList();
    }

    public async Task<SubcontractorDto?> GetSubcontractorByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _unitOfWork.Repository<Subcontractor>().GetByIdAsync(id, cancellationToken);
        return entity == null ? null : MapToDto(entity);
    }

    public async Task<SubcontractorDto> CreateSubcontractorAsync(CreateSubcontractorDto dto, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        await ValidateAsync(null, dto.CompanyName, dto.ContactPerson, dto.PhoneNumber, dto.Email, dto.TaxNumber, dto.TradeCategory, cancellationToken);

        var entity = new Subcontractor
        {
            CompanyName = dto.CompanyName.Trim(),
            ContactPerson = dto.ContactPerson.Trim(),
            PhoneNumber = NormalizePhone(dto.PhoneNumber),
            Email = dto.Email?.Trim(),
            TaxOffice = dto.TaxOffice?.Trim(),
            TaxNumber = dto.TaxNumber.Trim(),
            TradeCategory = dto.TradeCategory.Trim(),
            Address = dto.Address?.Trim(),
            IsActive = true
        };

        await _unitOfWork.Repository<Subcontractor>().AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    public async Task<SubcontractorDto> UpdateSubcontractorAsync(UpdateSubcontractorDto dto, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        var entity = await _unitOfWork.Repository<Subcontractor>().GetByIdAsync(dto.Id, cancellationToken);
        if (entity == null)
        {
            throw new BusinessException("Güncellenmek istenen taşeron firma bulunamadı.", "SUBCONTRACTOR_NOT_FOUND");
        }

        await ValidateAsync(dto.Id, dto.CompanyName, dto.ContactPerson, dto.PhoneNumber, dto.Email, dto.TaxNumber, dto.TradeCategory, cancellationToken);

        entity.CompanyName = dto.CompanyName.Trim();
        entity.ContactPerson = dto.ContactPerson.Trim();
        entity.PhoneNumber = NormalizePhone(dto.PhoneNumber);
        entity.Email = dto.Email?.Trim();
        entity.TaxOffice = dto.TaxOffice?.Trim();
        entity.TaxNumber = dto.TaxNumber.Trim();
        entity.TradeCategory = dto.TradeCategory.Trim();
        entity.Address = dto.Address?.Trim();
        entity.IsActive = dto.IsActive;

        _unitOfWork.Repository<Subcontractor>().Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    public async Task DeleteSubcontractorAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        var entity = await _unitOfWork.Repository<Subcontractor>().GetByIdAsync(id, cancellationToken);
        if (entity == null)
        {
            throw new BusinessException("Silinmek istenen taşeron firma bulunamadı.", "SUBCONTRACTOR_NOT_FOUND");
        }

        bool hasActiveContracts = await _unitOfWork.Repository<Contract>().AnyAsync(
            c => c.SubcontractorId == id && (c.Status == ContractStatus.Yururlukte || c.Status == ContractStatus.Taslak),
            cancellationToken);

        bool hasActiveEmployees = await _unitOfWork.Repository<Employee>().AnyAsync(
            e => e.SubcontractorId == id && e.IsActive,
            cancellationToken);

        if (hasActiveContracts || hasActiveEmployees)
        {
            // Aktif sözleşmesi veya personeli olan taşeron silinmez, pasife alınır
            entity.IsActive = false;
            _unitOfWork.Repository<Subcontractor>().Update(entity);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return;
        }

        _unitOfWork.Repository<Subcontractor>().Delete(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private void EnsureManagePermission()
    {
        if (_sessionContext?.CurrentRole is { } role &&
            _authorizationService != null &&
            !_authorizationService.CanManageSubcontractorsAndContracts(role))
        {
            throw new BusinessException("Taşeron yönetimi için yetkiniz bulunmamaktadır.", "AUTH_FORBIDDEN");
        }
    }

    private async Task ValidateAsync(
        int? excludeId,
        string companyName,
        string contactPerson,
        string phoneNumber,
        string? email,
        string taxNumber,
        string tradeCategory,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(companyName))
            throw new BusinessException("Taşeron firma adı zorunludur.", "SUBCONTRACTOR_NAME_EMPTY");

        if (string.IsNullOrWhiteSpace(contactPerson))
            throw new BusinessException("Yetkili kişi adı zorunludur.", "SUBCONTRACTOR_CONTACT_EMPTY");

        if (string.IsNullOrWhiteSpace(tradeCategory))
            throw new BusinessException("Uzmanlık / faaliyet alanı zorunludur.", "SUBCONTRACTOR_TRADE_EMPTY");

        if (!TurkishTaxNumberValidator.IsValid(taxNumber))
            throw new BusinessException("Geçersiz Vergi Kimlik Numarası. 10 haneli resmi doğrulama kurallarına uygun bir numara giriniz.", "SUBCONTRACTOR_TAX_INVALID");

        string normalizedPhone = NormalizePhone(phoneNumber);
        if (string.IsNullOrWhiteSpace(normalizedPhone) || !TurkishPhoneRegex().IsMatch(normalizedPhone))
            throw new BusinessException("Geçerli bir telefon numarası giriniz (örn: 05321234567).", "SUBCONTRACTOR_PHONE_INVALID");

        if (!string.IsNullOrWhiteSpace(email))
        {
            try
            {
                _ = new MailAddress(email.Trim());
            }
            catch
            {
                throw new BusinessException("Geçerli bir e-posta adresi giriniz.", "SUBCONTRACTOR_EMAIL_INVALID");
            }
        }

        string trimmedName = companyName.Trim();
        bool nameExists = await _unitOfWork.Repository<Subcontractor>().AnyAsync(
            s => s.CompanyName == trimmedName && (!excludeId.HasValue || s.Id != excludeId.Value),
            cancellationToken);
        if (nameExists)
            throw new BusinessException($"'{trimmedName}' unvanına sahip başka bir taşeron firma zaten mevcut.", "SUBCONTRACTOR_NAME_DUPLICATE");

        string trimmedTax = taxNumber.Trim();
        bool taxExists = await _unitOfWork.Repository<Subcontractor>().AnyAsync(
            s => s.TaxNumber == trimmedTax && (!excludeId.HasValue || s.Id != excludeId.Value),
            cancellationToken);
        if (taxExists)
            throw new BusinessException("Bu Vergi Kimlik Numarası ile kayıtlı başka bir taşeron firma zaten mevcut.", "SUBCONTRACTOR_TAX_DUPLICATE");
    }

    private static string NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return string.Empty;
        return phone.Trim().Replace(" ", string.Empty).Replace("-", string.Empty).Replace("(", string.Empty).Replace(")", string.Empty);
    }

    private static SubcontractorDto MapToDto(Subcontractor s) => new(
        s.Id, s.CompanyName, s.ContactPerson, s.PhoneNumber, s.Email, s.TaxOffice, s.TaxNumber, s.TradeCategory, s.Address, s.IsActive);
}
