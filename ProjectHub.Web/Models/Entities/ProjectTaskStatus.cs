using System.ComponentModel.DataAnnotations;

namespace ProjectHub.Web.Models.Entities;

public enum ProjectTaskStatus
{
    [Display(Name = "Pendiente")]
    Pending,

    [Display(Name = "En progreso")]
    InProgress,

    [Display(Name = "Completada")]
    Completed
}
