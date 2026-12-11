using AutoMapper;
using System.Security.Claims;
using AppointmentScheduler.API.Data;
using AppointmentScheduler.API.DTOs;
using AppointmentScheduler.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AppointmentScheduler.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AppointmentController : ControllerBase
{
    private readonly IMapper _mapper;
    private readonly ApplicationDbContext _context;

    public AppointmentController(ApplicationDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    // Get the logged-in user's ID from the JWT token
    private int GetCurrentUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.Parse(userId!);
    }

    // Create a new appointment
    [HttpPost]
    [Authorize(Roles = "Client")]
    public async Task<IActionResult> CreateAppointment(
        AppointmentRequest request)
    {
        var clientId = GetCurrentUserId();

        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (request.AppointmentDate.Date < DateTime.Today)
            return BadRequest("Appointment date cannot be in the past.");

        if (request.EndTime <= request.StartTime)
            return BadRequest("End time must be later than start time.");

        var provider = await _context.Providers
            .FirstOrDefaultAsync(p => p.ProviderId == request.ProviderId);

        if (provider == null)
            return NotFound("Provider not found.");

        var appointmentType = await _context.AppointmentTypes
            .FirstOrDefaultAsync(t =>
                t.AppointmentTypeId == request.AppointmentTypeId);

        if (appointmentType == null)
            return NotFound("Appointment type not found.");

        var duration = request.EndTime - request.StartTime;

        if (duration.TotalMinutes != appointmentType.DurationMinutes)
            return BadRequest(
                $"This appointment type requires {appointmentType.DurationMinutes} minutes.");

        // Check provider's availability schedule
        var day = request.AppointmentDate.DayOfWeek;

        var availableSchedule = await _context.ProviderSchedules
            .AnyAsync(s =>
                s.ProviderId == request.ProviderId &&
                s.AvailableDay == day &&
                s.StartTime <= request.StartTime &&
                s.EndTime >= request.EndTime);

        if (!availableSchedule)
            return BadRequest(
                "The provider is not available at the selected time.");

        // Check for overlapping appointments
        var hasConflict = await _context.Appointments
            .AnyAsync(a =>
                a.ProviderId == request.ProviderId &&
                a.AppointmentDate.Date == request.AppointmentDate.Date &&
                a.Status != "Cancelled" &&
                request.StartTime < a.EndTime &&
                request.EndTime > a.StartTime);

        if (hasConflict)
            return Conflict(
                "The provider already has an appointment during this time.");

        var appointment = _mapper.Map<Appointment>(request);
        appointment.ClientId = clientId;
        appointment.Status = "Pending";

        // Begin database transaction
        using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            await _context.Appointments.AddAsync(appointment);

            await _context.SaveChangesAsync();

            // Commit transaction if everything succeeds
            await transaction.CommitAsync();

            return Ok(new
            {
        message = "Appointment created successfully.",
        appointmentId = appointment.AppointmentId,
        clientId = appointment.ClientId,
        providerId = appointment.ProviderId,
        appointmentTypeId = appointment.AppointmentTypeId,
        appointmentDate = appointment.AppointmentDate,
        startTime = appointment.StartTime,
        endTime = appointment.EndTime,
        status = appointment.Status
    });
}
catch
{
    // Roll back transaction if something fails
    await transaction.RollbackAsync();

    throw;
}
    }

    // Get appointments belonging to the logged-in client
    [HttpGet("my-appointments")]
    [Authorize(Roles = "Client")]
    public async Task<IActionResult> GetMyAppointments()
    {
        var clientId = GetCurrentUserId();

        var appointments = await _context.Appointments
            .Include(a => a.Provider)
                .ThenInclude(p => p.User)
            .Include(a => a.AppointmentType)
            .Where(a => a.ClientId == clientId)
            .OrderBy(a => a.AppointmentDate)
            .ThenBy(a => a.StartTime)
            .Select(a => new
            {
                a.AppointmentId,
                ProviderName = a.Provider.User.FullName,
                a.AppointmentType.TypeName,
                a.AppointmentDate,
                a.StartTime,
                a.EndTime,
                a.Status
            })
            .ToListAsync();

        return Ok(appointments);
    }

    // Cancel an appointment belonging to the logged-in client
    [HttpPut("{id}/cancel")]
    [Authorize(Roles = "Client")]
    public async Task<IActionResult> CancelAppointment(int id)
    {
        var clientId = GetCurrentUserId();

        var appointment = await _context.Appointments
            .FirstOrDefaultAsync(a =>
                a.AppointmentId == id &&
                a.ClientId == clientId);

        if (appointment == null)
            return NotFound("Appointment not found.");

        if (appointment.Status == "Cancelled")
            return BadRequest("Appointment is already cancelled.");

        appointment.Status = "Cancelled";

        await _context.SaveChangesAsync();

        return Ok("Appointment cancelled successfully.");
    }

    // Update or reschedule an appointment
[HttpPut("{id}")]
[Authorize(Roles = "Client")]
public async Task<IActionResult> UpdateAppointment(
    int id,
    UpdateAppointmentRequest request)
{
    var clientId = GetCurrentUserId();

    if (!ModelState.IsValid)
        return BadRequest(ModelState);

    if (request.AppointmentDate.Date < DateTime.Today)
        return BadRequest("Appointment date cannot be in the past.");

    if (request.EndTime <= request.StartTime)
        return BadRequest("End time must be later than start time.");

    var appointment = await _context.Appointments
        .FirstOrDefaultAsync(a =>
            a.AppointmentId == id &&
            a.ClientId == clientId);

    if (appointment == null)
        return NotFound("Appointment not found.");

    if (appointment.Status == "Cancelled")
        return BadRequest("Cancelled appointments cannot be updated.");

    var provider = await _context.Providers
        .FirstOrDefaultAsync(p => p.ProviderId == request.ProviderId);

    if (provider == null)
        return NotFound("Provider not found.");

    var appointmentType = await _context.AppointmentTypes
        .FirstOrDefaultAsync(t =>
            t.AppointmentTypeId == request.AppointmentTypeId);

    if (appointmentType == null)
        return NotFound("Appointment type not found.");

    var duration = request.EndTime - request.StartTime;

    if (duration.TotalMinutes != appointmentType.DurationMinutes)
        return BadRequest(
            $"This appointment type requires {appointmentType.DurationMinutes} minutes.");

    var day = request.AppointmentDate.DayOfWeek;

    var availableSchedule = await _context.ProviderSchedules
        .AnyAsync(s =>
            s.ProviderId == request.ProviderId &&
            s.AvailableDay == day &&
            s.StartTime <= request.StartTime &&
            s.EndTime >= request.EndTime);

    if (!availableSchedule)
        return BadRequest(
            "The provider is not available at the selected time.");

    var hasConflict = await _context.Appointments
        .AnyAsync(a =>
            a.AppointmentId != id &&
            a.ProviderId == request.ProviderId &&
            a.AppointmentDate.Date == request.AppointmentDate.Date &&
            a.Status != "Cancelled" &&
            request.StartTime < a.EndTime &&
            request.EndTime > a.StartTime);

    if (hasConflict)
        return Conflict(
            "The provider already has an appointment during this time.");

    appointment.ProviderId = request.ProviderId;
    appointment.AppointmentTypeId = request.AppointmentTypeId;
    appointment.AppointmentDate = request.AppointmentDate.Date;
    appointment.StartTime = request.StartTime;
    appointment.EndTime = request.EndTime;
    appointment.Status = "Pending";

    await _context.SaveChangesAsync();

    return Ok(new
    {
        message = "Appointment updated successfully.",
        appointmentId = appointment.AppointmentId,
        appointmentDate = appointment.AppointmentDate,
        startTime = appointment.StartTime,
        endTime = appointment.EndTime,
        status = appointment.Status
    });
    }
// Get all appointments (Admin only)
[HttpGet("all")]
[Authorize(Roles = "Admin")]
public async Task<IActionResult> GetAllAppointments()
{
    var appointments = await _context.Appointments
        .Include(a => a.Client)
        .Include(a => a.Provider)
            .ThenInclude(p => p.User)
        .Include(a => a.AppointmentType)
        .OrderBy(a => a.AppointmentDate)
        .ThenBy(a => a.StartTime)
        .Select(a => new
        {
            a.AppointmentId,
            ClientName = a.Client.FullName,
            ProviderName = a.Provider.User.FullName,
            AppointmentType = a.AppointmentType.TypeName,
            a.AppointmentDate,
            a.StartTime,
            a.EndTime,
            a.Status
        })
        .ToListAsync();

    return Ok(appointments);
}
    // Approve an appointment (Admin only)
[HttpPut("{id}/approve")]
[Authorize(Roles = "Admin")]
public async Task<IActionResult> ApproveAppointment(int id)
{
    var appointment = await _context.Appointments
        .FirstOrDefaultAsync(a => a.AppointmentId == id);

    if (appointment == null)
        return NotFound("Appointment not found.");

    if (appointment.Status != "Pending")
        return BadRequest("Only pending appointments can be approved.");

    var hasConflict = await _context.Appointments
        .AnyAsync(a =>
            a.AppointmentId != id &&
            a.ProviderId == appointment.ProviderId &&
            a.AppointmentDate.Date == appointment.AppointmentDate.Date &&
            a.Status != "Cancelled" &&
            a.Status != "Rejected" &&
            appointment.StartTime < a.EndTime &&
            appointment.EndTime > a.StartTime);

    if (hasConflict)
        return Conflict(
            "This provider already has another appointment during this time.");

    appointment.Status = "Approved";

    await _context.SaveChangesAsync();

    return Ok("Appointment approved successfully.");
}
// Reject an appointment (Admin only)
[HttpPut("{id}/reject")]
[Authorize(Roles = "Admin")]
public async Task<IActionResult> RejectAppointment(int id)
{
    var appointment = await _context.Appointments
        .FirstOrDefaultAsync(a => a.AppointmentId == id);

    if (appointment == null)
        return NotFound("Appointment not found.");

    if (appointment.Status != "Pending")
        return BadRequest("Only pending appointments can be rejected.");

    appointment.Status = "Rejected";

    await _context.SaveChangesAsync();

    return Ok("Appointment rejected successfully.");
    }
[HttpPut("{id}/no-show")]
[Authorize(Roles = "Admin")]
public async Task<IActionResult> MarkNoShow(int id)
{
    var appointment = await _context.Appointments
        .FirstOrDefaultAsync(a => a.AppointmentId == id);

    if (appointment == null)
        return NotFound("Appointment not found.");

    if (appointment.Status != "Approved")
        return BadRequest(
            "Only approved appointments can be marked as no-show.");

    if (appointment.AppointmentDate.Date >= DateTime.Today)
        return BadRequest(
            "Only past appointments can be marked as no-show.");

    appointment.Status = "No-Show";

    await _context.SaveChangesAsync();

    return Ok("Appointment marked as no-show successfully.");
}
[HttpPut("{id}/complete")]
[Authorize(Roles = "Admin")]
public async Task<IActionResult> CompleteAppointment(int id)
{
    var appointment = await _context.Appointments
        .FirstOrDefaultAsync(a => a.AppointmentId == id);

    if (appointment == null)
        return NotFound("Appointment not found.");

    if (appointment.Status != "Approved")
        return BadRequest(
            "Only approved appointments can be marked as completed.");

    if (appointment.AppointmentDate.Date > DateTime.Today)
        return BadRequest(
            "Future appointments cannot be marked as completed.");

    appointment.Status = "Completed";

    await _context.SaveChangesAsync();

    return Ok("Appointment marked as completed successfully.");
}

// Get appointments assigned to the logged-in provider
[HttpGet("provider-appointments")]
[Authorize(Roles = "Provider")]
public async Task<IActionResult> GetProviderAppointments()
{
    var userId = GetCurrentUserId();

    var appointments = await _context.Appointments
        .Include(a => a.Client)
        .Include(a => a.Provider)
            .ThenInclude(p => p.User)
        .Include(a => a.AppointmentType)
        .Where(a => a.Provider.UserId == userId)
        .OrderBy(a => a.AppointmentDate)
        .ThenBy(a => a.StartTime)
        .Select(a => new
        {
            a.AppointmentId,
            ClientName = a.Client.FullName,
            ProviderName = a.Provider.User.FullName,
            AppointmentType = a.AppointmentType.TypeName,
            a.AppointmentDate,
            a.StartTime,
            a.EndTime,
            a.Status
        })
        .ToListAsync();

    return Ok(appointments);
}
// Get historical appointment statistics for AI recommendations
[HttpGet("historical-statistics")]
[Authorize(Roles = "Client")]
public async Task<IActionResult> GetHistoricalStatistics(int providerId)
{
    var appointments = await _context.Appointments
        .Where(a => a.ProviderId == providerId)
        .ToListAsync();

    var totalAppointments = appointments.Count;

    var completedAppointments = appointments.Count(
        a => a.Status == "Completed");

    var noShowAppointments = appointments.Count(
        a => a.Status == "No-Show");

    var noShowRate = totalAppointments == 0
        ? 0
        : Math.Round(
            (double)noShowAppointments / totalAppointments * 100, 2);

    return Ok(new
    {
        ProviderId = providerId,
        TotalAppointments = totalAppointments,
        CompletedAppointments = completedAppointments,
        NoShowAppointments = noShowAppointments,
        NoShowRate = noShowRate
    });
}

// Get available appointment time suggestions
[HttpGet("suggestions")]
[Authorize(Roles = "Client")]
public async Task<IActionResult> GetAppointmentSuggestions(
    int providerId,
    int appointmentTypeId,
    DateTime date)
{
    if (date.Date < DateTime.Today)
        return BadRequest("Appointment date cannot be in the past.");

    var provider = await _context.Providers
        .FirstOrDefaultAsync(p => p.ProviderId == providerId);

    if (provider == null)
        return NotFound("Provider not found.");

    var appointmentType = await _context.AppointmentTypes
        .FirstOrDefaultAsync(t =>
            t.AppointmentTypeId == appointmentTypeId);

    if (appointmentType == null)
        return NotFound("Appointment type not found.");

    var duration = TimeSpan.FromMinutes(
        appointmentType.DurationMinutes);

    var schedules = await _context.ProviderSchedules
        .Where(s =>
            s.ProviderId == providerId &&
            s.AvailableDay == date.DayOfWeek)
        .ToListAsync();

    var bookedAppointments = await _context.Appointments
        .Where(a =>
            a.ProviderId == providerId &&
            a.AppointmentDate.Date == date.Date &&
            a.Status != "Cancelled" &&
            a.Status != "Rejected")
        .Select(a => new
        {
            a.StartTime,
            a.EndTime
        })
        .ToListAsync();

    var suggestions = new List<object>();

    foreach (var schedule in schedules)
    {
        var start = schedule.StartTime;

        while (start + duration <= schedule.EndTime)
        {
            var end = start + duration;

            var hasConflict = bookedAppointments.Any(a =>
                start < a.EndTime &&
                end > a.StartTime);

            if (!hasConflict)
            {
                suggestions.Add(new
                {
                    StartTime = start,
                    EndTime = end
                });
            }

            start = start.Add(TimeSpan.FromMinutes(15));
        }
    }

    return Ok(suggestions.Take(10));
}


}