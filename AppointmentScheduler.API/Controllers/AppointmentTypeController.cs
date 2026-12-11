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
[Authorize]
public class AppointmentTypeController : ControllerBase
{
    private readonly IMapper _mapper;
    private readonly ApplicationDbContext _context;

    public AppointmentTypeController(ApplicationDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    // Get all appointment types
    [HttpGet]
    public async Task<IActionResult> GetAppointmentTypes()
    {
        var types = await _context.AppointmentTypes
            .Select(t => new
            {
                t.AppointmentTypeId,
                t.TypeName,
                t.DurationMinutes,
                t.Description
            })
            .ToListAsync();

        return Ok(types);
    }

    // Get one appointment type
    [HttpGet("{id}")]
    public async Task<IActionResult> GetAppointmentType(int id)
    {
        var type = await _context.AppointmentTypes
            .Where(t => t.AppointmentTypeId == id)
            .Select(t => new
            {
                t.AppointmentTypeId,
                t.TypeName,
                t.DurationMinutes,
                t.Description
            })
            .FirstOrDefaultAsync();

        if (type == null)
            return NotFound("Appointment type not found.");

        return Ok(type);
    }

    // Create an appointment type
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateAppointmentType(
        AppointmentTypeRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var existingType = await _context.AppointmentTypes
            .AnyAsync(t => t.TypeName == request.TypeName);

        if (existingType)
            return Conflict("This appointment type already exists.");

        var appointmentType = _mapper.Map<AppointmentType>(request);

        await _context.AppointmentTypes.AddAsync(appointmentType);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Appointment type created successfully.",
            appointmentType.AppointmentTypeId,
            appointmentType.TypeName,
            appointmentType.DurationMinutes,
            appointmentType.Description
        });
    }

    // Update an appointment type
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateAppointmentType(
        int id,
        AppointmentTypeRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var appointmentType = await _context.AppointmentTypes
            .FirstOrDefaultAsync(t => t.AppointmentTypeId == id);

        if (appointmentType == null)
            return NotFound("Appointment type not found.");

        var existingType = await _context.AppointmentTypes
            .AnyAsync(t =>
                t.TypeName == request.TypeName &&
                t.AppointmentTypeId != id);

        if (existingType)
            return Conflict("This appointment type already exists.");

        appointmentType.TypeName = request.TypeName;
        appointmentType.DurationMinutes = request.DurationMinutes;
        appointmentType.Description = request.Description;

        await _context.SaveChangesAsync();

        return Ok("Appointment type updated successfully.");
    }

    // Delete an appointment type
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteAppointmentType(int id)
    {
        var appointmentType = await _context.AppointmentTypes
            .FirstOrDefaultAsync(t => t.AppointmentTypeId == id);

        if (appointmentType == null)
            return NotFound("Appointment type not found.");

        var hasAppointments = await _context.Appointments
            .AnyAsync(a => a.AppointmentTypeId == id);

        if (hasAppointments)
            return BadRequest(
                "Cannot delete an appointment type with existing appointment records.");

        _context.AppointmentTypes.Remove(appointmentType);
        await _context.SaveChangesAsync();

        return Ok("Appointment type deleted successfully.");
    }
}
