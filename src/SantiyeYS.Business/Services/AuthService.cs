using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Interfaces;
using SantiyeYS.Data.Security;

namespace SantiyeYS.Business.Services;

/// <summary>
/// Kullanıcı kimlik doğrulama ve oturum kapatma sözleşmesi.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Kullanıcı adı ve parola ile giriş yapar.
    /// </summary>
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Kullanıcı kimliğine göre güncel kullanıcı bilgisini getirir.
    /// </summary>
    Task<UserDto?> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Aktif oturumu sonlandırır.
    /// </summary>
    void Logout();
}

/// <summary>
/// PBKDF2 parola doğrulama ve oturum yönetimi yapan kimlik doğrulama servisi.
/// </summary>
public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;

    public AuthService(
        IUnitOfWork unitOfWork,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
    }

    /// <inheritdoc />
    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new BusinessException("Kullanıcı adı ve parola boş bırakılamaz.", "AUTH_EMPTY_CREDENTIALS");
        }

        var users = await _unitOfWork.Repository<User>().GetAsync(
            u => u.Username == request.Username.Trim(),
            null,
            cancellationToken,
            u => u.Role);

        var user = users.FirstOrDefault();
        if (user == null)
        {
            return new LoginResponseDto(false, "Kullanıcı adı veya parola hatalı.", null);
        }

        if (!user.IsActive)
        {
            throw new BusinessException("Kullanıcı hesabı devre dışı bırakılmıştır. Lütfen yöneticinizle görüşün.", "AUTH_USER_INACTIVE");
        }

        bool isPasswordValid = PasswordHasher.VerifyPassword(request.Password, user.PasswordHash, user.PasswordSalt);
        if (!isPasswordValid)
        {
            return new LoginResponseDto(false, "Kullanıcı adı veya parola hatalı.", null);
        }

        var roleType = _authorizationService.ParseRole(user.Role.Name);
        var userDto = new UserDto(
            user.Id,
            user.Username,
            user.FullName,
            user.Email,
            user.RoleId,
            _authorizationService.GetRoleDisplayName(roleType),
            roleType,
            user.IsActive
        );

        _sessionContext.SetUser(userDto);
        return new LoginResponseDto(true, "Giriş başarılı.", userDto);
    }

    /// <inheritdoc />
    public async Task<UserDto?> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        var users = await _unitOfWork.Repository<User>().GetAsync(
            u => u.Id == userId,
            null,
            cancellationToken,
            u => u.Role);

        var user = users.FirstOrDefault();
        if (user == null)
        {
            return null;
        }

        var roleType = _authorizationService.ParseRole(user.Role.Name);
        return new UserDto(
            user.Id,
            user.Username,
            user.FullName,
            user.Email,
            user.RoleId,
            _authorizationService.GetRoleDisplayName(roleType),
            roleType,
            user.IsActive
        );
    }

    /// <inheritdoc />
    public void Logout()
    {
        _sessionContext.Clear();
    }
}
