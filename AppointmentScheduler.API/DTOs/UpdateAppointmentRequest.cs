using System.ComponentModel.DataAnnotations;

namespace AppointmentScheduler.API.DTOs;

public class UpdateAppointmentRequest
{
    [Range(1, int.MaxValue)]
    public int ProviderId { get; set; }

    [Range(1, int.MaxValue)]
    public int AppointmentTypeId { get; set; }

    [Required]
    public DateTime AppointmentDate { get; set; }

    [Required]
    public TimeSpan StartTime { get; set; }

    [Required]
    public TimeSpan EndTime { get; set; }
}
