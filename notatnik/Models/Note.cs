using System;
using System.Text.Json.Serialization;

namespace notatnik.Models;

public sealed class Note
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTimeOffset UpdatedAt { get; set; }

    [JsonIgnore]
    public string FormattedUpdatedAt => UpdatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm");

    [JsonIgnore]
    public string FormattedCreatedAt => CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm");

    public Note Clone() => new()
    {
        Id = Id,
        Title = Title,
        Content = Content,
        CreatedAt = CreatedAt,
        UpdatedAt = UpdatedAt
    };
}
