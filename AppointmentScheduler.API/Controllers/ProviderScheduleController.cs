using AutoMapper;
using AppointmentScheduler.API.Data;
using AppointmentScheduler.API.DTOs;
using AppointmentScheduler.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AppointmentScheduler.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class ProviderScheduleController : ControllerBase
{
    private readonly IMapper _mapper;
    private readonly ApplicationDbContext _context;

    public ProviderScheduleController(ApplicationDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    // Get all provider schedules
    [HttpGet]
    public async Task<IActionResult> GetSchedules()
    {
        var schedules = await _context.ProviderSchedules
            .Include(s => s.Provider)
                .ThenInclude(p => p.User)
            .Select(s => new
            {
                s.ProviderScheduleId,
                s.ProviderId,
                ProviderName = s.Provider.User.FullName,
                s.AvailableDay,
                s.StartTime,
                s.EndTime
            })
            .ToListAsync();

        return Ok(schedules);
    }

    // Get schedules for a specific provider
    [HttpGet("provider/{providerId}")]
    public async Task<IActionResult> GetProviderSchedules(int providerId)
    {
        var providerExists = await _context.Providers
            .AnyAsync(p => p.ProviderId == providerId);

        if (!providerExists)
            return NotFound("Provider not found.");

        var schedules = await _context.ProviderSchedules
            .Where(s => s.ProviderId == providerId)
            .OrderBy(s => s.AvailableDay)
            .Select(s => new
            {
                s.ProviderScheduleId,
                s.ProviderId,
                s.AvailableDay,
                s.StartTime,
                s.EndTime
            })
            .ToListAsync();

        return Ok(schedules);
    }

    // Create a provider schedule
    [HttpPost]
    public async Task<IActionResult> CreateSchedule(
        ProviderScheduleRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (request.StartTime >= request.EndTime)
            return BadRequest("End time must be later than start time.");

        if (!Enum.IsDefined(typeof(DayOfWeek), request.AvailableDay))
            return BadRequest("Invalid day of the week.");

        var providerExists = await _context.Providers
            .AnyAsync(p => p.ProviderId == request.ProviderId);

        if (!providerExists)
            return NotFound("Provider not found.");

        var hasConflict = await _context.ProviderSchedules
            .AnyAsync(s =>
                s.ProviderId == request.ProviderId &&
                s.AvailableDay == request.AvailableDay &&
                request.StartTime < s.EndTime &&
                request.EndTime > s.StartTime);

        if (hasConflict)
            return Conflict("This schedule overlaps an existing schedule.");

        var schedule = _mapper.Map<ProviderSchedule>(request);
        {
            _mapper.Map(request, schedule);
        };

        await _context.ProviderSchedules.AddAsync(schedule);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Provider schedule created successfully.",
            schedule.ProviderScheduleId,
            schedule.ProviderId,
            schedule.AvailableDay,
            schedule.StartTime,
            schedule.EndTime
        });
    }

    // Update a provider schedule
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateSchedule(
        int id,
        ProviderScheduleRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (request.StartTime >= request.EndTime)
            return BadRequest("End time must be later than start time.");

        if (!Enum.IsDefined(typeof(DayOfWeek), request.AvailableDay))
            return BadRequest("Invalid day of the week.");

        var schedule = await _context.ProviderSchedules
            .FirstOrDefaultAsync(s => s.ProviderScheduleId == id);

        if (schedule == null)
            return NotFound("Schedule not found.");

        var providerExists = await _context.Providers
            .AnyAsync(p => p.ProviderId == request.ProviderId);

        if (!providerExists)
            return NotFound("Provider not found.");

        var hasConflict = await _context.ProviderSchedules
            .AnyAsync(s =>
                s.ProviderScheduleId != id &&
                s.ProviderId == request.ProviderId &&
                s.AvailableDay == request.AvailableDay &&
                request.StartTime < s.EndTime &&
                request.EndTime > s.StartTime);

        if (hasConflict)
            return Conflict("This schedule overlaps an existing schedule.");

        schedule.ProviderId = request.ProviderId;
        schedule.AvailableDay = request.AvailableDay;
        schedule.StartTime = request.StartTime;
        schedule.EndTime = request.EndTime;

        await _context.SaveChangesAsync();

        return Ok("Provider schedule updated successfully.");
    }

    // Delete a provider schedule
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteSchedule(int id)
    {
        var schedule = await _context.ProviderSchedules
            .FirstOrDefaultAsync(s => s.ProviderScheduleId == id);

        if (schedule == null)
            return NotFound("Schedule not found.");

        _context.ProviderSchedules.Remove(schedule);
        await _context.SaveChangesAsync();

        return Ok("Provider schedule deleted successfully.");
    }
}
