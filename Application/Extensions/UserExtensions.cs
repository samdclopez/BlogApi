using System.Security.Claims;

namespace BlogApi.Application.Extensions;

public static class UserExtensions
{
    public static int? GetCurrentUserId(this ClaimsPrincipal user)
    {
        var userIdClaim = user.FindFirst("userId")?.Value ?? 
                         user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (int.TryParse(userIdClaim, out var userId))
            return userId;
            
        return null;
    }
    
    public static string? GetCurrentUserRole(this ClaimsPrincipal user)
    {
        return user.FindFirst(ClaimTypes.Role)?.Value;
    }
    
    public static string? GetCurrentUserEmail(this ClaimsPrincipal user)
    {
        return user.FindFirst(ClaimTypes.Email)?.Value;
    }
    
    public static string? GetCurrentUsername(this ClaimsPrincipal user)
    {
        return user.FindFirst("username")?.Value ?? 
               user.FindFirst(ClaimTypes.Name)?.Value;
    }
}
