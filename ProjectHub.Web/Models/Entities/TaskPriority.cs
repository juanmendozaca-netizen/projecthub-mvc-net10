using System.ComponentModel.DataAnnotations;

namespace ProjectHub.Web.Models.Entities;

public enum TaskPriority
{
    [Display(Name = "Baja")]
    Low,

    [Display(Name = "Media")]
    Medium,

    [Display(Name = "Alta")]
    High
}
