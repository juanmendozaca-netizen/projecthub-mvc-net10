using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using ProjectHub.Web.Time;

namespace ProjectHub.Web.Models.Entities;

public class Project
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [DataType(DataType.Date)]
    public DateOnly StartDate { get; set; } = AppClock.Today;

    [DataType(DataType.Date)]
    public DateOnly? DueDate { get; set; }

    public ProjectStatus Status { get; set; } = ProjectStatus.Active;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    [Required]
    public string OwnerId { get; set; } = string.Empty;

    public IdentityUser Owner { get; set; } = null!;

    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
}
