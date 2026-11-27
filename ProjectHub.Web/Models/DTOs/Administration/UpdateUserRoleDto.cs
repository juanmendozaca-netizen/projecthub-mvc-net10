using System.ComponentModel.DataAnnotations;

namespace ProjectHub.Web.Models.DTOs.Administration;

public class UpdateUserRoleDto
{
    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Selecciona un rol válido.")]
    public string Role { get; set; } = string.Empty;
}
