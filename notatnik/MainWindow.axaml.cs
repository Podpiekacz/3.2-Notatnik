using System;
using System.Collections.ObjectModel;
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
            _notes.Clear();
            foreach (var note in _storage.Load())
            {
                _notes.Add(note);
            }

            UpdateEmptyState();
            StatusTextBlock.Text = $"Plik: {_storage.FilePath}";
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Błąd wczytywania notatek: {ex.Message}";
        }
    }

    private void NotesListBox_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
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
            StatusTextBlock.Text = $"Wybrano: {_selectedNote.Title}";
        }
    }

    private void NewNoteButton_OnClick(object? sender, RoutedEventArgs e)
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

    private void SaveButton_OnClick(object? sender, RoutedEventArgs e)
    {
        var rawTitle = (TitleTextBox.Text ?? string.Empty)
            .Replace("\r\n", " ")
            .Replace('\n', ' ')
            .Replace('\r', ' ')
            .Trim();
        var content = ContentTextBox.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(rawTitle) && string.IsNullOrWhiteSpace(content))
        {
            StatusTextBlock.Text = "Wpisz tytuł lub treść, aby zapisać notatkę.";
            TitleTextBox.Focus();
            return;
        }

        var title = string.IsNullOrWhiteSpace(rawTitle) ? "Bez tytułu" : rawTitle;
        var now = DateTime.Now;

        Note savedNote;
        if (_selectedNote is null)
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

            _selectedNote = savedNote;
        }
        else
        {
            savedNote = _selectedNote;
            savedNote.Title = title;
            savedNote.Content = content;
            savedNote.UpdatedAt = now;

            var currentIndex = _notes.IndexOf(savedNote);
            if (currentIndex > 0)
            {
                _isUpdatingSelection = true;
                _notes.Move(currentIndex, 0);
                NotesListBox.SelectedItem = savedNote;
                _isUpdatingSelection = false;
            }
        }

        TitleTextBox.Text = savedNote.Title;
        DeleteButton.IsEnabled = true;
        UpdateEmptyState();

        try
        {
            _storage.Save(_notes);
            StatusTextBlock.Text = $"Zapisano notatkę ({savedNote.UpdatedAt:HH:mm:ss}).";
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Błąd zapisu do pliku: {ex.Message}";
        }
    }

    private void DeleteButton_OnClick(object? sender, RoutedEventArgs e)
    {
        if (_selectedNote is null)
        {
            return;
        }

        var noteToDelete = _selectedNote;

        _isUpdatingSelection = true;
        _notes.Remove(noteToDelete);
        NotesListBox.SelectedItem = null;
        _isUpdatingSelection = false;

        _selectedNote = null;
        DeleteButton.IsEnabled = false;
        TitleTextBox.Text = string.Empty;
        ContentTextBox.Text = string.Empty;
        UpdateEmptyState();

        try
        {
            _storage.Save(_notes);
            StatusTextBlock.Text = "Usunięto notatkę.";
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = $"Błąd zapisu po usunięciu: {ex.Message}";
        }
    }

    private void UpdateEmptyState()
    {
        EmptyListTextBlock.IsVisible = _notes.Count == 0;
    }
}
