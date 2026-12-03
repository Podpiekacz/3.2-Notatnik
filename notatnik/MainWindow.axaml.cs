using System;
using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using notatnik.Models;
using notatnik.Services;

namespace notatnik;

public partial class MainWindow : Window
{
    private readonly NoteStorageService _storage;
    private readonly ObservableCollection<NoteEntry> _notes = new();

    public MainWindow()
    {
        InitializeComponent();

        _storage = new NoteStorageService();
        NotesListBox.ItemsSource = _notes;
        FilePathTextBlock.Text = $"Plik: {_storage.FilePath}";
        ToolTip.SetTip(FilePathTextBlock, _storage.FilePath);

        LoadNotesFromFile();
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        SaveCurrentNote();
    }

    private void OnClearClick(object? sender, RoutedEventArgs e)
    {
        ClearForm();
        ShowStatus("Wyczyszczono formularz.", isError: false);
        TitleTextBox.Focus();
    }

    private void OnRefreshClick(object? sender, RoutedEventArgs e)
    {
        LoadNotesFromFile();
        ShowStatus("Odświeżono listę notatek.", isError: false);
    }

    private void OnNoteSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (NotesListBox.SelectedItem is NoteEntry selectedNote)
        {
            LoadNoteIntoForm(selectedNote);
        }
    }

    private void OnNoteCardTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Control { DataContext: NoteEntry tappedNote })
        {
            LoadNoteIntoForm(tappedNote);
        }
    }

    private void OnEditorKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            e.Handled = true;
            SaveCurrentNote();
        }
    }

    private void SaveCurrentNote()
    {
        var title = TitleTextBox.Text ?? string.Empty;
        var content = ContentTextBox.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(title))
        {
            ShowStatus("Podaj tytuł notatki.", isError: true);
            TitleTextBox.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            ShowStatus("Podaj treść notatki.", isError: true);
            ContentTextBox.Focus();
            return;
        }

        try
        {
            _storage.AddNote(title, content);
            ClearForm();
            LoadNotesFromFile();
            StatusText.Text = "Zapisano";
            StatusText.ClearValue(TextBlock.ForegroundProperty);
            TitleTextBox.Focus();
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Nie udało się zapisać: {ex.Message}";
            StatusText.Foreground = Brushes.IndianRed;
        }
    }

    private void LoadNoteIntoForm(NoteEntry note)
    {
        FormHeaderTextBlock.Text = "Podgląd notatki";
        TitleTextBox.Text = note.Title;
        ContentTextBox.Text = note.Content;
        ShowStatus($"Wczytano notatkę z {note.Timestamp}.", isError: false);
    }

    private void ClearForm()
    {
        NotesListBox.SelectedItem = null;
        FormHeaderTextBlock.Text = "Nowa notatka";
        TitleTextBox.Text = string.Empty;
        ContentTextBox.Text = string.Empty;
    }

    private void LoadNotesFromFile()
    {
        try
        {
            var loaded = _storage.LoadNotes();
            _notes.Clear();
            foreach (var note in loaded)
            {
                _notes.Add(note);
            }

            NotesCountTextBlock.Text = $"({_notes.Count})";
            EmptyStateTextBlock.IsVisible = _notes.Count == 0;
            NotesListBox.IsVisible = _notes.Count > 0;
        }
        catch (Exception ex)
        {
            ShowStatus($"Błąd odczytu pliku: {ex.Message}", isError: true);
        }
    }

    private void ShowStatus(string message, bool isError)
    {
        StatusText.Text = message;
        if (isError)
        {
            StatusText.Foreground = Brushes.IndianRed;
        }
        else
        {
            StatusText.ClearValue(TextBlock.ForegroundProperty);
        }
    }
}
