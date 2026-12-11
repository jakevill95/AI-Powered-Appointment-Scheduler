
using System.ComponentModel.DataAnnotations;

namespace AppointmentScheduler.API.Models;

public class AppointmentType
{
    public int AppointmentTypeId { get; set; }

    [Required]
    [StringLength(100)]
    public string TypeName { get; set; } = string.Empty;

    public int DurationMinutes { get; set; }

    public string? Description { get; set; }

    public ICollection<Appointment> Appointments { get; set; }
        = new List<Appointment>();
}
