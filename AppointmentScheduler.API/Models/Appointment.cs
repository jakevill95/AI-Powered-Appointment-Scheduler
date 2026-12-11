
using System.ComponentModel.DataAnnotations;

namespace AppointmentScheduler.API.Models;

public class Appointment
{
    public int AppointmentId { get; set; }

    public int ClientId { get; set; }

    public int ProviderId { get; set; }

    public int AppointmentTypeId { get; set; }

    [Required]
    public DateTime AppointmentDate { get; set; }

    [Required]
    public TimeSpan StartTime { get; set; }

    [Required]
    public TimeSpan EndTime { get; set; }

    [Required]
    public string Status { get; set; } = "Pending";

    public User Client { get; set; } = null!;

    public Provider Provider { get; set; } = null!;

    public AppointmentType AppointmentType { get; set; } = null!;
}
