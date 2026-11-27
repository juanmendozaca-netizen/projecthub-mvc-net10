namespace ProjectHub.Web.Models.DTOs.Tags;

public class TagListDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int TaskCount { get; set; }
}
