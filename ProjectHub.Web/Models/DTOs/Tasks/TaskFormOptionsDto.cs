namespace ProjectHub.Web.Models.DTOs.Tasks;

public class TaskFormOptionsDto
{
    public IReadOnlyList<SelectOptionDto> Projects { get; set; } = [];

    public IReadOnlyList<SelectOptionDto> Users { get; set; } = [];

    public IReadOnlyList<SelectOptionDto> Tags { get; set; } = [];
}
