namespace notatnik;

public sealed class NoteEntry
{
    public string Timestamp { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Content { get; set; } = string.Empty;

    public bool HasContent => !string.IsNullOrWhiteSpace(Content);
}
