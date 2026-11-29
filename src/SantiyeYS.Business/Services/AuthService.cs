using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Interfaces;
using SantiyeYS.Data.Security;

namespace SantiyeYS.Business.Services;

public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);
    Task<UserDto?> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default);
}

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;

    public AuthService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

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
            return new LoginResponseDto(false, "Kullanıcı adı veya şifre hatalı.", null);
        }

        if (!user.IsActive)
        {
            throw new BusinessException("Kullanıcı hesabı devre dışı bırakılmıştır. Lütfen yöneticinizle görüşün.", "AUTH_USER_INACTIVE");
        }

        bool isPasswordValid = PasswordHasher.VerifyPassword(request.Password, user.PasswordHash, user.PasswordSalt);
        if (!isPasswordValid)
        {
            return new LoginResponseDto(false, "Kullanıcı adı veya şifre hatalı.", null);
        }

        var userDto = new UserDto(
            user.Id,
            user.Username,
            user.FullName,
            user.Email,
            user.RoleId,
            user.Role.Name,
            user.IsActive
        );

        return new LoginResponseDto(true, "Giriş başarılı.", userDto);
    }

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

        return new UserDto(
            user.Id,
            user.Username,
            user.FullName,
            user.Email,
            user.RoleId,
            user.Role.Name,
            user.IsActive
        );
    }
}
