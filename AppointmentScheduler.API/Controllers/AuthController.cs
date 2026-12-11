
using AppointmentScheduler.API.Data;
using AppointmentScheduler.API.DTOs;
using AppointmentScheduler.API.Models;
using AppointmentScheduler.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AppointmentScheduler.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly AuthService _authService;

    public AuthController(
        ApplicationDbContext context,
        AuthService authService)
    {
        _context = context;
        _authService = authService;
    }

    // Register a new client account
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(
        RegisterRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        if (!string.Equals(
            request.Role,
            "Client",
            StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(
                "Public registration is only available for Client accounts.");
        }

        var existingUser = await _context.Users
            .FirstOrDefaultAsync(u => u.Email == request.Email);

        if (existingUser != null)
        {
            return Conflict("Email is already registered.");
        }

        var user = new User
        {
            FullName = request.FullName,
            Email = request.Email,
            Role = "Client"
        };

        user.PasswordHash = _authService.HashPassword(
            user,
            request.Password);

        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();

        var response = new AuthResponse
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            Token = _authService.GenerateToken(user)
        };

        return Ok(response);
    }

    // Log in an existing user
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(
        LoginRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email == request.Email);

        if (user == null ||
            !_authService.VerifyPassword(user, request.Password))
        {
            return Unauthorized("Invalid email or password.");
        }

        var response = new AuthResponse
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            Token = _authService.GenerateToken(user)
        };

        return Ok(response);
    }
}
