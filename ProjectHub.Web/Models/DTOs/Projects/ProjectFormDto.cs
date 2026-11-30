using System.ComponentModel.DataAnnotations;
using ProjectHub.Web.Models.Entities;
using ProjectHub.Web.Time;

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

    [Required(ErrorMessage = "La fecha de inicio es obligatoria.")]
    [DataType(DataType.Date)]
    [Display(Name = "Fecha de inicio")]
    public DateOnly StartDate { get; set; } = AppClock.Today;

    [DataType(DataType.Date)]
    [Display(Name = "Fecha límite")]
    public DateOnly? DueDate { get; set; }

    [Required(ErrorMessage = "Selecciona un estado.")]
    [EnumDataType(typeof(ProjectStatus), ErrorMessage = "Selecciona un estado válido.")]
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
