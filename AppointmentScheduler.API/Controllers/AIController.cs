using System.Security.Claims;
using AppointmentScheduler.API.Models;
using AppointmentScheduler.API.Data;
using AppointmentScheduler.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AppointmentScheduler.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Client")]
public class AIController : ControllerBase
{
    private readonly GroqService _groqService;
    private readonly ApplicationDbContext _context;

    public AIController(
    GroqService groqService,
    ApplicationDbContext context)
{
    _groqService = groqService;
    _context = context;
}

    [HttpPost("recommendations")]
    public async Task<IActionResult> GetRecommendations(
        [FromBody] RecommendationRequest request)
    {
        if (request.ProviderName == null ||
            request.AppointmentType == null ||
            request.AvailableSlots == null ||
            request.AvailableSlots.Count == 0)
        {
            return BadRequest("Please provide available appointment slots.");
        }

        try
        {
            var slots = string.Join(", ", request.AvailableSlots);
            var appointments = await _context.Appointments
                .Where(a => a.ProviderId == request.ProviderId)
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

            var prompt = $"""
                Recommend the most suitable appointment time for a client.

                Provider: {request.ProviderName}
                Appointment type: {request.AppointmentType}
                Preferred date: {request.AppointmentDate:MMMM dd, yyyy}

                Available time slots:
                {slots}
                Historical appointment statistics:
                Total appointments: {totalAppointments}
                Completed appointments: {completedAppointments}
                No-show appointments: {noShowAppointments}
                No-show rate: {noShowRate}%

                Recommend up to three suitable slots from the list.
                Do not invent times or suggest unavailable slots.
                Use the historical no-show rate only as general provider-level information.
                Do not assume that certain times have lower patient traffic.
                Do not claim that a particular time has a lower no-show rate unless time-specific data is provided.
                Do not invent reasons or statistics.
                Explain briefly why each is a suitable option.
                Keep the response clear and easy to understand.
                """;

            var recommendation =
                await _groqService.GenerateResponseAsync(prompt);

            return Ok(new
            {
                recommendation
            });
        }
        catch (HttpRequestException ex)
{
    return StatusCode(502, new
    {
        message = "Groq API request failed.",
        details = ex.Message
    });
}
        catch (InvalidOperationException)
        {
            return StatusCode(500,
                "The AI service is not configured correctly.");
        }
        catch
        {
            return StatusCode(500,
                "An unexpected error occurred while generating recommendations.");
        }
    }
    // Generate an appointment confirmation email
[HttpGet("confirmation-email/{appointmentId}")]
public async Task<IActionResult> GenerateConfirmationEmail(int appointmentId)
{
    var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

    if (!int.TryParse(userIdClaim, out var userId))
        return Unauthorized();

    var appointment = await _context.Appointments
        .Include(a => a.Client)
        .Include(a => a.Provider)
            .ThenInclude(p => p.User)
        .Include(a => a.AppointmentType)
        .FirstOrDefaultAsync(a =>
            a.AppointmentId == appointmentId &&
            a.ClientId == userId);

    if (appointment == null)
        return NotFound("Appointment not found.");

    if (appointment.Status != "Approved")
        return BadRequest(
            "Only approved appointments can have confirmation emails generated.");

    try
    {
        var email = await _groqService.GenerateConfirmationEmailAsync(
            appointment.Client.FullName,
            appointment.Provider.User.FullName,
            appointment.AppointmentType.TypeName,
            appointment.AppointmentDate,
            appointment.StartTime.ToString(@"hh\:mm"),
            appointment.EndTime.ToString(@"hh\:mm"));

        return Ok(new { email });
    }
    catch (HttpRequestException)
    {
        return StatusCode(502, "Unable to generate the confirmation email.");
    }
    catch (InvalidOperationException)
    {
        return StatusCode(500, "The AI service is not configured correctly.");
    }
}
}

public class RecommendationRequest
{
    public string ProviderName { get; set; } = string.Empty;
    public int ProviderId { get; set; }
    public string AppointmentType { get; set; } = string.Empty;
    public DateTime AppointmentDate { get; set; }
    public List<string> AvailableSlots { get; set; } = new();
}
