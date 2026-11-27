using System.ComponentModel.DataAnnotations;
using ProjectHub.Web.Models.Entities;

namespace ProjectHub.Web.Models.DTOs.Projects;

public class ProjectFormDto : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre del proyecto es obligatorio.")]
    [StringLength(120, ErrorMessage = "El nombre no puede superar los 120 caracteres.")]
    [Display(Name = "Nombre")]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "La descripción no puede superar los 2000 caracteres.")]
    [Display(Name = "Descripción")]
    public string? Description { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Fecha de inicio")]
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    [DataType(DataType.Date)]
    [Display(Name = "Fecha límite")]
    public DateOnly? DueDate { get; set; }

    [EnumDataType(typeof(ProjectStatus))]
    [Display(Name = "Estado")]
    public ProjectStatus Status { get; set; } = ProjectStatus.Active;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DueDate.HasValue && DueDate.Value < StartDate)
        {
            yield return new ValidationResult(
                "La fecha límite no puede ser anterior a la fecha de inicio.",
                [nameof(DueDate)]);
        }
    }
}
