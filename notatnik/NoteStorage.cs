using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace notatnik;

public sealed class NoteStorage
{
    private const string NotesFileName = "notatki.md";
    private const string ProjectFileName = "notatnik.csproj";

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly Regex HeaderRegex = new(
        @"^##\s+(\d{4}-\d{2}-\d{2}\s+\d{2}:\d{2})\s+—\s*(.*)$",
        RegexOptions.Compiled);

    public string FilePath { get; }

    public NoteStorage(string? filePath = null)
    {
        FilePath = string.IsNullOrWhiteSpace(filePath)
            ? ResolveNotesFilePath()
            : filePath;
    }

    public static string ResolveNotesFilePath()
    {
        var baseDir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var dir = baseDir; dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, ProjectFileName)))
            {
                return Path.Combine(dir.FullName, NotesFileName);
            }
        }

        var currentDir = Environment.CurrentDirectory;
        if (File.Exists(Path.Combine(currentDir, ProjectFileName)))
        {
            return Path.Combine(currentDir, NotesFileName);
        }

        var nestedProjectDir = Path.Combine(currentDir, "notatnik");
        if (File.Exists(Path.Combine(nestedProjectDir, ProjectFileName)))
        {
            return Path.Combine(nestedProjectDir, NotesFileName);
        }

        return Path.Combine(AppContext.BaseDirectory, NotesFileName);
    }

    public List<NoteEntry> LoadNotes()
    {
        var notes = new List<NoteEntry>();
        if (!File.Exists(FilePath))
        {
            return notes;
        }

        var rawText = File.ReadAllText(FilePath, Encoding.UTF8);
        var normalized = rawText.Replace("\r\n", "\n").Replace("\r", "\n");
        var lines = normalized.Split('\n');

        NoteEntry? current = null;
        var contentLines = new List<string>();

        foreach (var line in lines)
        {
            var match = HeaderRegex.Match(line);
            if (match.Success)
            {
                if (current is not null)
                {
                    FinalizeNote(current, contentLines);
                    notes.Add(current);
                    contentLines.Clear();
                }

                current = new NoteEntry
                {
                    Timestamp = match.Groups[1].Value,
                    Title = match.Groups[2].Value.Trim()
                };
            }
            else if (current is not null)
            {
                contentLines.Add(line);
            }
        }

        if (current is not null)
        {
            FinalizeNote(current, contentLines);
            notes.Add(current);
        }

        return notes;
    }

    public List<NoteEntry> AddNote(string title, string content, DateTime? timestamp = null)
    {
        var cleanTitle = NormalizeTitle(title);
        var cleanContent = NormalizeContent(content);
        var when = (timestamp ?? DateTime.Now).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

        var entry = new NoteEntry
        {
            Timestamp = when,
            Title = cleanTitle,
            Content = cleanContent
        };

        var notes = LoadNotes();
        notes.Insert(0, entry);
        SaveNotes(notes);
        return notes;
    }

    public void SaveNotes(IEnumerable<NoteEntry> notes)
    {
        var directory = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var formattedEntries = notes.Select(FormatEntry).ToList();
        var output = formattedEntries.Count == 0
            ? string.Empty
            : string.Join("\n\n", formattedEntries) + "\n";

        File.WriteAllText(FilePath, output, Utf8NoBom);
    }

    public static string FormatEntry(NoteEntry note)
    {
        var header = $"## {note.Timestamp} — {NormalizeTitle(note.Title)}";
        var content = NormalizeContent(note.Content);

        return string.IsNullOrEmpty(content)
            ? header
            : $"{header}\n{content}";
    }

    private static string NormalizeTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return string.Empty;
        }

        return title
            .Replace("\r\n", " ")
            .Replace("\r", " ")
            .Replace("\n", " ")
            .Trim();
    }

    private static string NormalizeContent(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return string.Empty;
        }

        return content
            .Replace("\r\n", "\n")
            .Replace("\r", "\n")
            .TrimEnd('\n');
    }

    private static void FinalizeNote(NoteEntry note, List<string> lines)
    {
        while (lines.Count > 0 && lines[^1].Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        note.Content = string.Join("\n", lines);
    }
}
