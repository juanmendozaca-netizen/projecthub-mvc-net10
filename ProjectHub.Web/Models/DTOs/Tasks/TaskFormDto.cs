using System.ComponentModel.DataAnnotations;
using ProjectHub.Web.Models.Entities;

namespace ProjectHub.Web.Models.DTOs.Tasks;

public class TaskFormDto : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un proyecto.")]
    [Display(Name = "Proyecto")]
    public int ProjectId { get; set; }

    [Required(ErrorMessage = "El título es obligatorio.")]
    [StringLength(160, ErrorMessage = "El título no puede superar los 160 caracteres.")]
    [Display(Name = "Título")]
    public string Title { get; set; } = string.Empty;

    [StringLength(3000, ErrorMessage = "La descripción no puede superar los 3000 caracteres.")]
    [Display(Name = "Descripción")]
    public string? Description { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Fecha de inicio")]
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    [DataType(DataType.Date)]
    [Display(Name = "Fecha límite")]
    public DateOnly? DueDate { get; set; }

    [EnumDataType(typeof(ProjectTaskStatus))]
    [Display(Name = "Estado")]
    public ProjectTaskStatus Status { get; set; } = ProjectTaskStatus.Pending;

    [EnumDataType(typeof(TaskPriority))]
    [Display(Name = "Prioridad")]
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    [Display(Name = "Responsable")]
    public string? AssigneeId { get; set; }

    [Display(Name = "Etiquetas")]
    public List<int> SelectedTagIds { get; set; } = [];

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
