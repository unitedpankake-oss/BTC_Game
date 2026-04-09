namespace JanIvanProject.Api.Models.Dto;

public class DrawResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int? DrawId { get; set; }
    public List<WinnerItem> Winners { get; set; } = new();
}
