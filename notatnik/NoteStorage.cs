using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace notatnik;

public sealed class NoteStorage
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public string FilePath { get; }

    public NoteStorage(string? filePath = null)
    {
        if (!string.IsNullOrWhiteSpace(filePath))
        {
            FilePath = filePath;
        }
        else
        {
            var appDataDir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            FilePath = Path.Combine(appDataDir, "notatnik", "notes.json");
        }
    }

    public List<Note> Load()
    {
        if (!File.Exists(FilePath))
        {
            return new List<Note>();
        }

        var json = File.ReadAllText(FilePath);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<Note>();
        }

        var notes = JsonSerializer.Deserialize<List<Note>>(json, SerializerOptions) ?? new List<Note>();
        return notes
            .OrderByDescending(n => n.UpdatedAt)
            .ToList();
    }

    public void Save(IEnumerable<Note> notes)
    {
        var directory = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(notes.ToList(), SerializerOptions);
        var tempFilePath = FilePath + ".tmp";
        File.WriteAllText(tempFilePath, json);
        File.Move(tempFilePath, FilePath, overwrite: true);
    }
}
