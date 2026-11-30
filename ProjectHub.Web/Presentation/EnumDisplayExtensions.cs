using System.ComponentModel.DataAnnotations;
using System.Reflection;
using ProjectHub.Web.Models.Entities;

namespace ProjectHub.Web.Presentation;

public static class EnumDisplayExtensions
{
    // El texto sale del atributo [Display] de cada enum, igual que en las listas desplegables.
    public static string DisplayName(this Enum value)
    {
        return value.GetType()
            .GetField(value.ToString())?
            .GetCustomAttribute<DisplayAttribute>()?
            .GetName() ?? "Desconocido";
    }

    public static string CssClass(this ProjectStatus status) => status switch
    {
        ProjectStatus.Active => "status-info",
        ProjectStatus.Completed => "status-success",
        _ => "status-neutral"
    };

    public static string CssClass(this ProjectTaskStatus status) => status switch
    {
        ProjectTaskStatus.Pending => "status-warning",
        ProjectTaskStatus.InProgress => "status-info",
        ProjectTaskStatus.Completed => "status-success",
        _ => "status-neutral"
    };

    public static string CssClass(this TaskPriority priority) => priority switch
    {
        TaskPriority.High => "priority-high",
        TaskPriority.Medium => "priority-medium",
        TaskPriority.Low => "priority-low",
        _ => string.Empty
    };
}
