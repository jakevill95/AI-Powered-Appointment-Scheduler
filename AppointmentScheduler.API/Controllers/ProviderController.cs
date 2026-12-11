
using AppointmentScheduler.API.Data;
using AppointmentScheduler.API.DTOs;
using AppointmentScheduler.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AutoMapper;

namespace AppointmentScheduler.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProviderController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IMapper _mapper;

    public ProviderController(
        ApplicationDbContext context,
        IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    // Get all providers
    [HttpGet]
    public async Task<IActionResult> GetProviders()
    {
        var providers = await _context.Providers
            .Include(p => p.User)
            .Select(p => new
            {
                p.ProviderId,
                p.UserId,
                ProviderName = p.User.FullName,
                p.User.Email,
                p.Specialization,
                p.Description
            })
            .ToListAsync();

        return Ok(providers);
    }

    // Get one provider
    [HttpGet("{id}")]
    public async Task<IActionResult> GetProvider(int id)
    {
        var provider = await _context.Providers
            .Include(p => p.User)
            .Where(p => p.ProviderId == id)
            .Select(p => new
            {
                p.ProviderId,
                p.UserId,
                ProviderName = p.User.FullName,
                p.User.Email,
                p.Specialization,
                p.Description
            })
            .FirstOrDefaultAsync();

        if (provider == null)
            return NotFound("Provider not found.");

        return Ok(provider);
    }

    // Create a provider profile
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateProvider(
        ProviderRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.UserId == request.UserId);

        if (user == null)
            return NotFound("User not found.");

        if (user.Role != "Provider")
            return BadRequest(
                "The selected user must have the Provider role.");

        var existingProvider = await _context.Providers
            .AnyAsync(p => p.UserId == request.UserId);

        if (existingProvider)
            return Conflict(
                "This user already has a provider profile.");

        var provider = _mapper.Map<Provider>(request);

        await _context.Providers.AddAsync(provider);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Provider created successfully.",
            providerId = provider.ProviderId,
            provider.UserId,
            provider.Specialization,
            provider.Description
        });
    }

    // Update a provider profile
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateProvider(
        int id,
        ProviderRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var provider = await _context.Providers
            .FirstOrDefaultAsync(p => p.ProviderId == id);

        if (provider == null)
            return NotFound("Provider not found.");

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.UserId == request.UserId);

        if (user == null)
            return NotFound("User not found.");

        if (user.Role != "Provider")
            return BadRequest(
                "The selected user must have the Provider role.");

        var existingProvider = await _context.Providers
            .AnyAsync(p =>
                p.UserId == request.UserId &&
                p.ProviderId != id);

        if (existingProvider)
            return Conflict(
                "This user already has another provider profile.");

        provider.UserId = request.UserId;
        provider.Specialization = request.Specialization;
        provider.Description = request.Description;

        await _context.SaveChangesAsync();

        return Ok("Provider updated successfully.");
    }

    // Delete a provider profile
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteProvider(int id)
    {
        var provider = await _context.Providers
            .FirstOrDefaultAsync(p => p.ProviderId == id);

        if (provider == null)
            return NotFound("Provider not found.");

        var hasAppointments = await _context.Appointments
            .AnyAsync(a => a.ProviderId == id);

        if (hasAppointments)
            return BadRequest(
                "Cannot delete a provider who has appointment records.");

        _context.Providers.Remove(provider);
        await _context.SaveChangesAsync();

        return Ok("Provider deleted successfully.");
    }
}
