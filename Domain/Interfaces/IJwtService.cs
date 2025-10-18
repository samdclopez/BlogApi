using BlogApi.Domain.Entities;
using System.Security.Claims;

namespace BlogApi.Domain.Interfaces;

public interface IJwtService
{
    string GenerateToken(User user);
    string GenerateRefreshToken();
    ClaimsPrincipal? ValidateToken(string token);
    int? GetUserIdFromToken(string token);
}
