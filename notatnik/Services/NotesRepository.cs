using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using notatnik.Models;

namespace notatnik.Services;

public sealed class NotesRepository
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public string FilePath { get; }

    public NotesRepository(string? filePath = null)
    {
        FilePath = string.IsNullOrWhiteSpace(filePath)
            ? ResolveDefaultNotesPath()
            : Path.GetFullPath(filePath);
    }

    public static string ResolveDefaultNotesPath()
    {
        var projectDir = FindProjectDirectory(AppContext.BaseDirectory)
                         ?? FindProjectDirectory(Directory.GetCurrentDirectory())
                         ?? AppContext.BaseDirectory;

        return Path.Combine(projectDir, "data", "notes.json");
    }

    private static string? FindProjectDirectory(string? startDirectory)
    {
        if (string.IsNullOrWhiteSpace(startDirectory))
        {
            return null;
        }

        var current = new DirectoryInfo(startDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "notatnik.csproj")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        return null;
    }

    public List<Note> LoadNotes()
    {
        EnsureStorageExists();

        var json = File.ReadAllText(FilePath, Utf8NoBom);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<Note>();
        }

        var notes = JsonSerializer.Deserialize<List<Note>>(json, JsonOptions)
                    ?? throw new InvalidDataException("Plik notatek ma nieprawidłową strukturę JSON (oczekiwano tablicy).");

        foreach (var note in notes)
        {
            if (string.IsNullOrWhiteSpace(note.Id))
            {
                note.Id = Guid.NewGuid().ToString();
            }

            note.Title ??= string.Empty;
            note.Content ??= string.Empty;
        }

        return SortNotes(notes);
    }

    public void SaveNotes(IEnumerable<Note> notes)
    {
        var sorted = SortNotes(notes);
        var json = JsonSerializer.Serialize(sorted, JsonOptions);
        WriteFileAtomically(json);
    }

    public static List<Note> SortNotes(IEnumerable<Note> notes)
    {
        return notes
            .OrderByDescending(n => n.UpdatedAt)
            .ThenByDescending(n => n.CreatedAt)
            .ToList();
    }

    private void EnsureStorageExists()
    {
        var directory = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        if (!File.Exists(FilePath))
        {
            WriteFileAtomically("[]");
        }
    }

    private void WriteFileAtomically(string content)
    {
        var directory = Path.GetDirectoryName(FilePath);
        if (string.IsNullOrEmpty(directory))
        {
            throw new IOException("Nie można określić katalogu docelowego dla pliku notatek.");
        }

        Directory.CreateDirectory(directory);

        var tempFilePath = Path.Combine(directory, $".notes.{Guid.NewGuid():N}.tmp");
        try
        {
            var bytes = Utf8NoBom.GetBytes(content);
            using (var stream = new FileStream(tempFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(flushToDisk: true);
            }

            File.Move(tempFilePath, FilePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempFilePath))
            {
                try
                {
                    File.Delete(tempFilePath);
                }
                catch
                {
                    // Ignore cleanup failure when rethrowing original I/O error.
                }
            }
        }
    }
}
