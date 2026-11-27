using System.ComponentModel.DataAnnotations;

namespace ProjectHub.Web.Models.Entities;

public enum ProjectStatus
{
    [Display(Name = "Activo")]
    Active,

    [Display(Name = "Completado")]
    Completed,

    [Display(Name = "Archivado")]
    Archived
}
