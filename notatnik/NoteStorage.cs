using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace notatnik;

public sealed class NoteStorage
{
    public const string DefaultFileName = "notatki.md";
    private const string TimestampFormat = "yyyy-MM-dd HH:mm";
    private const string HeaderSeparator = " \u2014 ";

    private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    public string FilePath { get; }

    public NoteStorage(string? filePath = null)
    {
        if (!string.IsNullOrWhiteSpace(filePath))
        {
            FilePath = filePath;
        }
        else
        {
            FilePath = Path.Combine(ResolveProjectDirectory(), DefaultFileName);
        }
    }

    public List<Note> Load()
    {
        if (!File.Exists(FilePath))
        {
            return new List<Note>();
        }

        var lines = File.ReadAllLines(FilePath, Encoding.UTF8);
        var notes = new List<Note>();
        Note? currentNote = null;
        var contentLines = new List<string>();

        foreach (var line in lines)
        {
            if (TryParseHeader(line, out var timestamp, out var title))
            {
                if (currentNote is not null)
                {
                    FinalizeNote(currentNote, contentLines, stripSingleSeparatorLine: true);
                    notes.Add(currentNote);
                    contentLines.Clear();
                }

                currentNote = new Note
                {
                    Title = string.IsNullOrWhiteSpace(title) ? "Bez tytułu" : title,
                    UpdatedAt = timestamp
                };
            }
            else if (currentNote is not null)
            {
                contentLines.Add(line);
            }
        }

        if (currentNote is not null)
        {
            FinalizeNote(currentNote, contentLines, stripSingleSeparatorLine: false);
            notes.Add(currentNote);
        }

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

        var orderedNotes = notes
            .OrderByDescending(n => n.UpdatedAt)
            .ToList();

        var markdown = FormatMarkdown(orderedNotes);
        var tempFilePath = FilePath + ".tmp";
        File.WriteAllText(tempFilePath, markdown, Utf8NoBom);
        File.Move(tempFilePath, FilePath, overwrite: true);
    }

    private static string FormatMarkdown(IReadOnlyList<Note> notes)
    {
        if (notes.Count == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        for (var i = 0; i < notes.Count; i++)
        {
            if (i > 0)
            {
                sb.Append("\n\n");
            }

            AppendEntry(sb, notes[i]);
        }

        sb.Append('\n');
        return sb.ToString();
    }

    private static void AppendEntry(StringBuilder sb, Note note)
    {
        var cleanTitle = SanitizeTitle(note.Title);
        var timestamp = note.UpdatedAt.ToString(TimestampFormat, CultureInfo.InvariantCulture);

        sb.Append("## ");
        sb.Append(timestamp);
        sb.Append(HeaderSeparator);
        sb.Append(cleanTitle);

        var normalizedContent = (note.Content ?? string.Empty)
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .TrimEnd('\n');

        if (normalizedContent.Length > 0)
        {
            sb.Append('\n');
            sb.Append(normalizedContent);
        }
    }

    private static string SanitizeTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return "Bez tytułu";
        }

        var cleaned = title
            .Replace("\r\n", " ")
            .Replace('\n', ' ')
            .Replace('\r', ' ')
            .Trim();

        return string.IsNullOrWhiteSpace(cleaned) ? "Bez tytułu" : cleaned;
    }

    private static void FinalizeNote(Note note, List<string> contentLines, bool stripSingleSeparatorLine)
    {
        if (stripSingleSeparatorLine)
        {
            if (contentLines.Count > 0 && contentLines[^1].Length == 0)
            {
                contentLines.RemoveAt(contentLines.Count - 1);
            }
        }
        else
        {
            while (contentLines.Count > 0 && contentLines[^1].Length == 0)
            {
                contentLines.RemoveAt(contentLines.Count - 1);
            }
        }

        note.Content = string.Join(Environment.NewLine, contentLines);
    }

    private static bool TryParseHeader(string line, out DateTime timestamp, out string title)
    {
        timestamp = default;
        title = string.Empty;

        if (!line.StartsWith("## ", StringComparison.Ordinal))
        {
            return false;
        }

        const int dateStart = 3;
        const int dateLength = 16; // yyyy-MM-dd HH:mm
        const int separatorStart = dateStart + dateLength;

        if (line.Length < separatorStart + 3)
        {
            return false;
        }

        var datePart = line.AsSpan(dateStart, dateLength);
        if (!DateTime.TryParseExact(
                datePart,
                TimestampFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out timestamp))
        {
            return false;
        }

        var separator = line.AsSpan(separatorStart, 3);
        if (!separator.Equals(HeaderSeparator, StringComparison.Ordinal) &&
            !separator.Equals(" \u2013 ", StringComparison.Ordinal) &&
            !separator.Equals(" - ", StringComparison.Ordinal))
        {
            return false;
        }

        title = line[(separatorStart + 3)..].Trim();
        return true;
    }

    private static string ResolveProjectDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "notatnik.csproj")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        var currentDir = Directory.GetCurrentDirectory();
        if (File.Exists(Path.Combine(currentDir, "notatnik.csproj")))
        {
            return currentDir;
        }

        var nestedProjectDir = Path.Combine(currentDir, "notatnik");
        if (File.Exists(Path.Combine(nestedProjectDir, "notatnik.csproj")))
        {
            return nestedProjectDir;
        }

        return AppContext.BaseDirectory;
    }
}
