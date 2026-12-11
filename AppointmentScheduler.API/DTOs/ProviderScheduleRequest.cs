using System.ComponentModel.DataAnnotations;

namespace AppointmentScheduler.API.DTOs;

public class ProviderScheduleRequest
{
    [Range(1, int.MaxValue)]
    public int ProviderId { get; set; }

    [Required]
    public DayOfWeek AvailableDay { get; set; }

    [Required]
    public TimeSpan StartTime { get; set; }

    [Required]
    public TimeSpan EndTime { get; set; }
}