using System;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace notatnik;

public partial class MainWindow : Window
{
    private readonly NoteStorage _storage = new();
    private readonly ObservableCollection<Note> _notes = new();
    private Note? _selectedNote;
    private bool _isUpdatingSelection;

    public MainWindow()
    {
        InitializeComponent();
        NotesListBox.ItemsSource = _notes;
        LoadNotes();
    }

    private void LoadNotes()
    {
        try
        {
            var loadedNotes = _storage.Load()
                .OrderByDescending(n => n.UpdatedAt);

            _notes.Clear();
            foreach (var note in loadedNotes)
            {
                _notes.Add(note);
            }

            StatusTextBlock.Text = _notes.Count == 0
                ? $"Brak zapisanych notatek. Plik: {_storage.FilePath}"
                : $"Wczytano notatek: {_notes.Count}";
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Błąd odczytu pliku notatek: {ex.Message}";
        }
    }

    private void OnNoteSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isUpdatingSelection)
        {
            return;
        }

        _selectedNote = NotesListBox.SelectedItem as Note;
        DeleteButton.IsEnabled = _selectedNote is not null;

        if (_selectedNote is not null)
        {
            TitleTextBox.Text = _selectedNote.Title;
            ContentTextBox.Text = _selectedNote.Content;
            StatusTextBlock.Text = $"Edytowanie: {_selectedNote.Title}";
        }
    }

    private void OnNewNoteClick(object? sender, RoutedEventArgs e)
    {
        _isUpdatingSelection = true;
        NotesListBox.SelectedItem = null;
        _isUpdatingSelection = false;

        _selectedNote = null;
        DeleteButton.IsEnabled = false;
        TitleTextBox.Text = string.Empty;
        ContentTextBox.Text = string.Empty;
        TitleTextBox.Focus();
        StatusTextBlock.Text = "Nowa notatka";
    }

    private void OnSaveNoteClick(object? sender, RoutedEventArgs e)
    {
        var rawTitle = TitleTextBox.Text?.Trim() ?? string.Empty;
        var content = ContentTextBox.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(rawTitle) && string.IsNullOrWhiteSpace(content))
        {
            StatusTextBlock.Text = "Wpisz tytuł lub treść notatki przed zapisem.";
            return;
        }

        var title = string.IsNullOrWhiteSpace(rawTitle) ? "Bez tytułu" : rawTitle;
        var now = DateTime.Now;

        Note savedNote;
        if (_selectedNote is not null)
        {
            var index = _notes.IndexOf(_selectedNote);
            savedNote = new Note
            {
                Id = _selectedNote.Id,
                Title = title,
                Content = content,
                UpdatedAt = now
            };

            _isUpdatingSelection = true;
            if (index >= 0)
            {
                _notes.RemoveAt(index);
            }
            _notes.Insert(0, savedNote);
            NotesListBox.SelectedItem = savedNote;
            _isUpdatingSelection = false;
        }
        else
        {
            savedNote = new Note
            {
                Title = title,
                Content = content,
                UpdatedAt = now
            };

            _isUpdatingSelection = true;
            _notes.Insert(0, savedNote);
            NotesListBox.SelectedItem = savedNote;
            _isUpdatingSelection = false;
        }

        _selectedNote = savedNote;
        DeleteButton.IsEnabled = true;
        TitleTextBox.Text = savedNote.Title;

        try
        {
            _storage.Save(_notes);
            StatusTextBlock.Text = $"Zapisano notatkę „{savedNote.Title}” ({savedNote.UpdatedAtFormatted}).";
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Błąd zapisu do pliku: {ex.Message}";
        }
    }

    private void OnDeleteNoteClick(object? sender, RoutedEventArgs e)
    {
        if (_selectedNote is null)
        {
            return;
        }

        var deletedTitle = _selectedNote.Title;

        _isUpdatingSelection = true;
        _notes.Remove(_selectedNote);
        NotesListBox.SelectedItem = null;
        _isUpdatingSelection = false;

        _selectedNote = null;
        DeleteButton.IsEnabled = false;
        TitleTextBox.Text = string.Empty;
        ContentTextBox.Text = string.Empty;

        try
        {
            _storage.Save(_notes);
            StatusTextBlock.Text = $"Usunięto notatkę „{deletedTitle}”.";
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Błąd zapisu po usunięciu: {ex.Message}";
        }
    }
}
