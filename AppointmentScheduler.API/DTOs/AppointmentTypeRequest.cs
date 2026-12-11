using System.ComponentModel.DataAnnotations;

namespace AppointmentScheduler.API.DTOs;

public class AppointmentTypeRequest
{
    [Required]
    [StringLength(100)]
    public string TypeName { get; set; } = string.Empty;

    [Range(1, 480)]
    public int DurationMinutes { get; set; }

    public string? Description { get; set; }
}