
using System.ComponentModel.DataAnnotations;

namespace AppointmentScheduler.API.Models;

public class User
{
    public int UserId { get; set; }

    [Required]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = "Client";

    public Provider? Provider { get; set; }

    public ICollection<Appointment> ClientAppointments { get; set; }
        = new List<Appointment>();
}
