
using System.ComponentModel.DataAnnotations;

namespace AppointmentScheduler.API.Models;

public class ProviderSchedule
{
    public int ProviderScheduleId { get; set; }

    public int ProviderId { get; set; }

    [Required]
    public DayOfWeek AvailableDay { get; set; }

    [Required]
    public TimeSpan StartTime { get; set; }

    [Required]
    public TimeSpan EndTime { get; set; }

    public Provider Provider { get; set; } = null!;
}
