using BlogApi.Application.DTOs;

namespace BlogApi.Domain.Interfaces;

public interface IAuthService
{
    Task<AuthResponse?> LoginAsync(LoginRequest request);
    Task<AuthResponse?> RegisterAsync(RegisterRequest request);
    Task<UserDto?> GetUserByIdAsync(int userId);
    Task<bool> ValidateTokenAsync(string token);
}
