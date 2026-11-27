using System.ComponentModel.DataAnnotations;

namespace ProjectHub.Web.Models.DTOs.Tags;

public class TagFormDto
{
    [Required(ErrorMessage = "El nombre de la etiqueta es obligatorio.")]
    [StringLength(50, ErrorMessage = "El nombre no puede superar los 50 caracteres.")]
    [Display(Name = "Nombre")]
    public string Name { get; set; } = string.Empty;
}
