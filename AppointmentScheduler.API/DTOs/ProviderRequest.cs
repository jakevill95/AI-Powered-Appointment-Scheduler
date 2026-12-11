using System.ComponentModel.DataAnnotations;

namespace AppointmentScheduler.API.DTOs;

public class ProviderRequest
{
    [Range(1, int.MaxValue)]
    public int UserId { get; set; }

    [Required]
    [StringLength(100)]
    public string Specialization { get; set; } = string.Empty;

    public string? Description { get; set; }
}