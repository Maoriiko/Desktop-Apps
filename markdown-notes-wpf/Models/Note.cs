namespace MarkdownNotes.Models;

public class Note
{
    public int Id { get; set; }
    public string Title { get; set; } = "Untitled";
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string Tags { get; set; } = string.Empty;
    public bool IsPinned { get; set; } = false;
}
