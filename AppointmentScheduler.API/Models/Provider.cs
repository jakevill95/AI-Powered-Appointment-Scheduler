
using System.ComponentModel.DataAnnotations;

namespace AppointmentScheduler.API.Models;

public class Provider
{
    public int ProviderId { get; set; }

    public int UserId { get; set; }

    [Required]
    [StringLength(100)]
    public string Specialization { get; set; } = string.Empty;

    public string? Description { get; set; }

    public User User { get; set; } = null!;

    public ICollection<Appointment> Appointments { get; set; }
        = new List<Appointment>();

    public ICollection<ProviderSchedule> Schedules { get; set; }
        = new List<ProviderSchedule>();
}
