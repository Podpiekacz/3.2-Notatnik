using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace notatnik;

public partial class MainWindow : Window
{
    private readonly NoteStorage _storage = new();
    private readonly ObservableCollection<NoteEntry> _notes = new();

    public MainWindow()
    {
        InitializeComponent();

        NotesListBox.ItemsSource = _notes;
        FilePathTextBlock.Text = $"Plik notatek: {_storage.FilePath}";

        AddHandler(KeyDownEvent, OnWindowKeyDown, RoutingStrategies.Tunnel);

        LoadNotesFromFile();
    }

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control) && (e.Key == Key.S || e.Key == Key.Enter))
        {
            SaveCurrentNote();
            e.Handled = true;
        }
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        SaveCurrentNote();
    }

    private void SaveCurrentNote()
    {
        var title = TitleTextBox.Text?.Trim() ?? string.Empty;
        var content = ContentTextBox.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(title))
        {
            StatusTextBlock.Text = "Wpisz tytuł notatki.";
            TitleTextBox.Focus();
            return;
        }

        try
        {
            var updatedNotes = _storage.AddNote(title, content);
            ReplaceNotes(updatedNotes);

            TitleTextBox.Text = string.Empty;
            ContentTextBox.Text = string.Empty;
            StatusTextBlock.Text = "Zapisano notatkę.";
            TitleTextBox.Focus();
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Błąd zapisu: {ex.Message}";
        }
    }

    private void LoadNotesFromFile()
    {
        try
        {
            var loadedNotes = _storage.LoadNotes();
            ReplaceNotes(loadedNotes);
            StatusTextBlock.Text = string.Empty;
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Błąd odczytu: {ex.Message}";
            UpdateListState();
        }
    }

    private void ReplaceNotes(IEnumerable<NoteEntry> notes)
    {
        _notes.Clear();
        foreach (var note in notes)
        {
            _notes.Add(note);
        }

        UpdateListState();
    }

    private void UpdateListState()
    {
        var count = _notes.Count;
        EmptyStateTextBlock.IsVisible = count == 0;
        NotesCountTextBlock.Text = count switch
        {
            0 => "0 notatek",
            1 => "1 notatka",
            int n when n % 10 is >= 2 and <= 4 && n % 100 is not (>= 12 and <= 14) => $"{n} notatki",
            _ => $"{count} notatek"
        };
    }
}
