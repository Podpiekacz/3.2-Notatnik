namespace notatnik.Models;

public sealed record NoteEntry(string Timestamp, string Title, string Content)
{
    public string Header => $"## {Timestamp} — {Title}";
}
