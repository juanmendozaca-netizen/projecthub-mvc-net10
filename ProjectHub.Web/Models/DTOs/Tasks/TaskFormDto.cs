using System.ComponentModel.DataAnnotations;
using ProjectHub.Web.Models.Entities;
using ProjectHub.Web.Time;

namespace ProjectHub.Web.Models.DTOs.Tasks;

public class TaskFormDto : IValidatableObject
{
    [Required(ErrorMessage = "Selecciona un proyecto.")]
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

    [Required(ErrorMessage = "La fecha de inicio es obligatoria.")]
    [DataType(DataType.Date)]
    [Display(Name = "Fecha de inicio")]
    public DateOnly StartDate { get; set; } = AppClock.Today;

    [DataType(DataType.Date)]
    [Display(Name = "Fecha límite")]
    public DateOnly? DueDate { get; set; }

    [Required(ErrorMessage = "Selecciona un estado.")]
    [EnumDataType(typeof(ProjectTaskStatus), ErrorMessage = "Selecciona un estado válido.")]
    [Display(Name = "Estado")]
    public ProjectTaskStatus Status { get; set; } = ProjectTaskStatus.Pending;

    [Required(ErrorMessage = "Selecciona una prioridad.")]
    [EnumDataType(typeof(TaskPriority), ErrorMessage = "Selecciona una prioridad válida.")]
    [Display(Name = "Prioridad")]
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    // Se asigna por correo exacto para no exponer la lista de usuarios registrados.
    [EmailAddress(ErrorMessage = "Introduce un correo electrónico válido.")]
    [StringLength(256, ErrorMessage = "El correo no puede superar los 256 caracteres.")]
    [Display(Name = "Correo del responsable")]
    public string? AssigneeEmail { get; set; }

    [Display(Name = "Etiquetas")]
    // Nullable a propósito: las etiquetas son opcionales. Sin "?", MVC las marca como obligatorias.
    public List<int>? SelectedTagIds { get; set; } = [];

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
