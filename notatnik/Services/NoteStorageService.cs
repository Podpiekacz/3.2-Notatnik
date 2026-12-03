using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using notatnik.Models;

namespace notatnik.Services;

public sealed class NoteStorageService
{
    private const string NotesFileName = "notatki.md";
    private const string ProjectFileName = "notatnik.csproj";

    private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    private static readonly Regex HeaderRegex = new(
        @"^## (\d{4}-\d{2}-\d{2} \d{2}:\d{2}) — (.*)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public NoteStorageService(string? filePath = null)
    {
        FilePath = string.IsNullOrWhiteSpace(filePath)
            ? ResolveProjectNotesFilePath()
            : Path.GetFullPath(filePath);
    }

    public string FilePath { get; }

    public static string ResolveProjectNotesFilePath()
    {
        var projectDir = FindDirectoryContainingProjectFile(AppContext.BaseDirectory)
                         ?? FindDirectoryContainingProjectFile(Directory.GetCurrentDirectory())
                         ?? FindChildProjectDirectory(Directory.GetCurrentDirectory())
                         ?? AppContext.BaseDirectory;

        return Path.Combine(projectDir, NotesFileName);
    }

    public IReadOnlyList<NoteEntry> LoadNotes()
    {
        if (!File.Exists(FilePath))
        {
            return Array.Empty<NoteEntry>();
        }

        var markdown = File.ReadAllText(FilePath, Encoding.UTF8);
        return ParseMarkdown(markdown);
    }

    public NoteEntry AddNote(string title, string content, DateTime? timestamp = null)
    {
        var normalizedTitle = NormalizeTitle(title);
        if (string.IsNullOrWhiteSpace(normalizedTitle))
        {
            throw new ArgumentException("Tytuł notatki nie może być pusty.", nameof(title));
        }

        var normalizedContent = NormalizeContent(content);
        if (string.IsNullOrWhiteSpace(normalizedContent))
        {
            throw new ArgumentException("Treść notatki nie może być pusta.", nameof(content));
        }

        var formattedTimestamp = (timestamp ?? DateTime.Now).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        var entry = new NoteEntry(formattedTimestamp, normalizedTitle, normalizedContent);
        var newEntryBlock = FormatEntry(entry);

        var existingContent = File.Exists(FilePath)
            ? NormalizeExistingFileContent(File.ReadAllText(FilePath, Encoding.UTF8))
            : string.Empty;

        var updatedMarkdown = string.IsNullOrEmpty(existingContent)
            ? newEntryBlock + "\n"
            : newEntryBlock + "\n\n" + existingContent + "\n";

        WriteAllTextAtomically(FilePath, updatedMarkdown);
        return entry;
    }

    public static string FormatEntry(NoteEntry entry)
    {
        var normalizedTitle = NormalizeTitle(entry.Title);
        var normalizedContent = NormalizeContent(entry.Content);
        return $"## {entry.Timestamp} — {normalizedTitle}\n{normalizedContent}";
    }

    public static IReadOnlyList<NoteEntry> ParseMarkdown(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return Array.Empty<NoteEntry>();
        }

        var normalized = markdown
            .TrimStart('\uFEFF')
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');

        var lines = normalized.Split('\n');
        var entries = new List<NoteEntry>();

        string? currentTimestamp = null;
        string? currentTitle = null;
        var currentBodyLines = new List<string>();

        void FlushCurrent()
        {
            if (currentTimestamp is null || currentTitle is null)
            {
                return;
            }

            while (currentBodyLines.Count > 0 && currentBodyLines[^1].Length == 0)
            {
                currentBodyLines.RemoveAt(currentBodyLines.Count - 1);
            }

            var body = string.Join("\n", currentBodyLines);
            entries.Add(new NoteEntry(currentTimestamp, currentTitle, body));
            currentBodyLines.Clear();
        }

        foreach (var line in lines)
        {
            if (TryParseHeader(line, out var timestamp, out var title))
            {
                FlushCurrent();
                currentTimestamp = timestamp;
                currentTitle = title;
            }
            else if (currentTimestamp is not null)
            {
                currentBodyLines.Add(line);
            }
        }

        FlushCurrent();
        return entries;
    }

    private static bool TryParseHeader(string line, out string timestamp, out string title)
    {
        var match = HeaderRegex.Match(line);
        if (match.Success)
        {
            var candidateTimestamp = match.Groups[1].Value;
            var candidateTitle = match.Groups[2].Value.Trim();

            if (!string.IsNullOrWhiteSpace(candidateTitle) &&
                DateTime.TryParseExact(
                    candidateTimestamp,
                    "yyyy-MM-dd HH:mm",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out _))
            {
                timestamp = candidateTimestamp;
                title = candidateTitle;
                return true;
            }
        }

        timestamp = string.Empty;
        title = string.Empty;
        return false;
    }

    private static string NormalizeTitle(string title)
    {
        return (title ?? string.Empty)
            .Replace("\r\n", " ", StringComparison.Ordinal)
            .Replace('\r', ' ')
            .Replace('\n', ' ')
            .Trim();
    }

    private static string NormalizeContent(string content)
    {
        return (content ?? string.Empty)
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .TrimEnd('\n');
    }

    private static string NormalizeExistingFileContent(string existing)
    {
        var normalized = existing
            .TrimStart('\uFEFF')
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Trim('\n');

        return string.IsNullOrWhiteSpace(normalized) ? string.Empty : normalized;
    }

    private static void WriteAllTextAtomically(string path, string content)
    {
        EnsureTargetIsWritable(path);

        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = Path.Combine(
            directory ?? AppContext.BaseDirectory,
            $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");

        try
        {
            File.WriteAllText(tempPath, content, Utf8NoBom);
            EnsureTargetIsWritable(path);
            File.Move(tempPath, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    private static void EnsureTargetIsWritable(string path)
    {
        if (!File.Exists(path))
        {
            return;
        }

        if ((File.GetAttributes(path) & FileAttributes.ReadOnly) != 0)
        {
            throw new UnauthorizedAccessException($"Plik '{path}' jest tylko do odczytu i nie może zostać nadpisany.");
        }

        using var _ = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);
    }

    private static string? FindDirectoryContainingProjectFile(string? startPath)
    {
        if (string.IsNullOrWhiteSpace(startPath))
        {
            return null;
        }

        var directory = new DirectoryInfo(startPath);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, ProjectFileName)))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return null;
    }

    private static string? FindChildProjectDirectory(string? startPath)
    {
        if (string.IsNullOrWhiteSpace(startPath))
        {
            return null;
        }

        var candidate = Path.Combine(startPath, "notatnik");
        return File.Exists(Path.Combine(candidate, ProjectFileName))
            ? candidate
            : null;
    }
}
