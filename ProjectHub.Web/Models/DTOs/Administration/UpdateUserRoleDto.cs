using System.ComponentModel.DataAnnotations;

namespace ProjectHub.Web.Models.DTOs.Administration;

public class UpdateUserRoleDto
{
    [Required(ErrorMessage = "Selecciona un usuario.")]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Selecciona un rol válido.")]
    public string Role { get; set; } = string.Empty;
}
