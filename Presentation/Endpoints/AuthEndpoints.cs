using BlogApi.Application.DTOs;
using BlogApi.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace BlogApi.Presentation.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder routes)
    {
        var authGroup = routes.MapGroup("/api/auth")
            .WithTags("Authentication");

        // POST /api/auth/register
        authGroup.MapPost("/register", async (
            [FromBody] RegisterRequest request,
            IAuthService authService) =>
        {
            if (!IsValidRequest(request))
            {
                return Results.BadRequest(new { message = "Invalid registration data" });
            }

            var result = await authService.RegisterAsync(request);
            
            if (result == null)
            {
                return Results.BadRequest(new { message = "Registration failed. User might already exist." });
            }

            return Results.Ok(new { 
                message = "Registration successful", 
                data = result 
            });
        })
        .WithSummary("Register new user")
        .WithDescription("Creates a new user account")
        .Produces<AuthResponse>(200)
        .Produces(400);

        // POST /api/auth/login
        authGroup.MapPost("/login", async (
            [FromBody] LoginRequest request,
            IAuthService authService) =>
        {
            if (!IsValidLoginRequest(request))
            {
                return Results.BadRequest(new { message = "Invalid login data" });
            }

            var result = await authService.LoginAsync(request);
            
            if (result == null)
            {
                return Results.Unauthorized();
            }

            return Results.Ok(new { 
                message = "Login successful", 
                data = result 
            });
        })
        .WithSummary("User login")
        .WithDescription("Authenticates user and returns JWT token")
        .Produces<AuthResponse>(200)
        .Produces(401)
        .Produces(400);

        // GET /api/auth/me
        authGroup.MapGet("/me", async (
            ClaimsPrincipal user,
            IAuthService authService) =>
        {
            var userIdClaim = user.FindFirst("userId")?.Value ?? 
                             user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdClaim, out var userId))
            {
                return Results.Unauthorized();
            }

            var userDto = await authService.GetUserByIdAsync(userId);
            
            if (userDto == null)
            {
                return Results.NotFound(new { message = "User not found" });
            }

            return Results.Ok(new { 
                message = "User data retrieved", 
                data = userDto 
            });
        })
        .WithSummary("Get current user")
        .WithDescription("Gets the current authenticated user's information")
        .RequireAuthorization()
        .Produces<UserDto>(200)
        .Produces(401)
        .Produces(404);

        // POST /api/auth/validate
        authGroup.MapPost("/validate", async (
            [FromBody] TokenValidationRequest request,
            IAuthService authService) =>
        {
            if (string.IsNullOrWhiteSpace(request.Token))
            {
                return Results.BadRequest(new { message = "Token is required" });
            }

            var isValid = await authService.ValidateTokenAsync(request.Token);
            
            return Results.Ok(new { 
                message = isValid ? "Token is valid" : "Token is invalid", 
                isValid = isValid 
            });
        })
        .WithSummary("Validate JWT token")
        .WithDescription("Validates if a JWT token is valid and active")
        .Produces(200)
        .Produces(400);
    }

    private static bool IsValidRequest(RegisterRequest request)
    {
        return !string.IsNullOrWhiteSpace(request.Username) &&
               !string.IsNullOrWhiteSpace(request.Email) &&
               !string.IsNullOrWhiteSpace(request.Password) &&
               request.Password.Length >= 6 &&
               IsValidEmail(request.Email);
    }

    private static bool IsValidLoginRequest(LoginRequest request)
    {
        return !string.IsNullOrWhiteSpace(request.Email) &&
               !string.IsNullOrWhiteSpace(request.Password) &&
               IsValidEmail(request.Email);
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }
}

public class TokenValidationRequest
{
    public string Token { get; set; } = string.Empty;
}
