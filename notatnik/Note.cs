using System;
using System.Text.Json.Serialization;

namespace notatnik;

public class Note
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    [JsonIgnore]
    public string UpdatedAtFormatted => UpdatedAt.ToString("dd.MM.yyyy HH:mm");

    [JsonIgnore]
    public string Preview
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Content))
            {
                return "(brak treści)";
            }

            var singleLine = Content
                .Replace("\r\n", " ")
                .Replace("\n", " ")
                .Replace("\r", " ")
                .Trim();

            return singleLine.Length > 60 ? singleLine[..60] + "..." : singleLine;
        }
    }
}
