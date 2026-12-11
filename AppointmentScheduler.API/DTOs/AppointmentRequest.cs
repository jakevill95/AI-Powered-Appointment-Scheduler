
using System.ComponentModel.DataAnnotations;

namespace AppointmentScheduler.API.DTOs;

public class AppointmentRequest
{
    [Required]
    public int ProviderId { get; set; }

    [Required]
    public int AppointmentTypeId { get; set; }

    [Required]
    public DateTime AppointmentDate { get; set; }

    [Required]
    public TimeSpan StartTime { get; set; }

    [Required]
    public TimeSpan EndTime { get; set; }
}
