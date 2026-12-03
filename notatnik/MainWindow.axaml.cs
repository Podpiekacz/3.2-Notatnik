using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using notatnik.Models;
using notatnik.Services;

namespace notatnik;

public partial class MainWindow : Window
{
    private enum StatusKind
    {
        Success,
        Warning,
        Error
    }

    private readonly NotesRepository _repository;
    private readonly ObservableCollection<Note> _notes = new();
    private readonly DispatcherTimer _statusTimer;

    private string? _editingNoteId;
    private bool _isUpdatingSelection;

    public MainWindow()
    {
        InitializeComponent();

        _repository = new NotesRepository();
        NotesListBox.ItemsSource = _notes;

        _statusTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(4)
        };
        _statusTimer.Tick += (_, _) =>
        {
            _statusTimer.Stop();
            HideStatus();
        };

        LoadNotesFromDisk();
        SwitchToNewNoteMode(clearStatus: false);
        Opened += (_, _) => TitleTextBox.Focus();
    }

    private void LoadNotesFromDisk()
    {
        try
        {
            var loadedNotes = _repository.LoadNotes();
            RefreshNotesCollection(loadedNotes);
        }
        catch (Exception ex)
        {
            RefreshNotesCollection(Array.Empty<Note>());
            ShowStatus($"Błąd odczytu pliku notatek ({_repository.FilePath}): {ex.Message}", StatusKind.Error, autoHide: false);
        }
    }

    private void RefreshNotesCollection(IEnumerable<Note> notes)
    {
        _isUpdatingSelection = true;
        try
        {
            _notes.Clear();
            foreach (var note in NotesRepository.SortNotes(notes))
            {
                _notes.Add(note);
            }

            UpdateListChrome();
        }
        finally
        {
            _isUpdatingSelection = false;
        }
    }

    private void UpdateListChrome()
    {
        NotesCountTextBlock.Text = $"({_notes.Count})";
        EmptyListPlaceholder.IsVisible = _notes.Count == 0;
    }

    private void SwitchToNewNoteMode(bool clearStatus = true)
    {
        _isUpdatingSelection = true;
        try
        {
            NotesListBox.SelectedItem = null;
        }
        finally
        {
            _isUpdatingSelection = false;
        }

        _editingNoteId = null;
        TitleTextBox.Text = string.Empty;
        ContentTextBox.Text = string.Empty;
        FormModeTextBlock.Text = "Nowa notatka";
        NoteMetadataTextBlock.Text = string.Empty;
        NoteMetadataTextBlock.IsVisible = false;
        DeleteNoteButton.IsEnabled = false;

        if (clearStatus)
        {
            HideStatus();
        }

        TitleTextBox.Focus();
    }

    private void SwitchToEditMode(Note note, bool clearStatus = true)
    {
        _editingNoteId = note.Id;
        TitleTextBox.Text = note.Title;
        ContentTextBox.Text = note.Content;
        FormModeTextBlock.Text = "Edycja notatki";
        NoteMetadataTextBlock.Text = $"Utworzono: {note.FormattedCreatedAt}  •  Zmodyfikowano: {note.FormattedUpdatedAt}";
        NoteMetadataTextBlock.IsVisible = true;
        DeleteNoteButton.IsEnabled = true;

        if (clearStatus)
        {
            HideStatus();
        }
    }

    private void NotesListBox_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isUpdatingSelection)
        {
            return;
        }

        if (NotesListBox.SelectedItem is Note selectedNote)
        {
            SwitchToEditMode(selectedNote);
        }
    }

    private void NewNoteButton_OnClick(object? sender, RoutedEventArgs e)
    {
        SwitchToNewNoteMode(clearStatus: true);
    }

    private void SaveNoteButton_OnClick(object? sender, RoutedEventArgs e)
    {
        var trimmedTitle = (TitleTextBox.Text ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmedTitle))
        {
            ShowStatus("Tytuł notatki nie może być pusty.", StatusKind.Warning, autoHide: false);
            TitleTextBox.Focus();
            return;
        }

        var content = ContentTextBox.Text ?? string.Empty;
        var now = DateTimeOffset.UtcNow;

        // Przygotowujemy kopię listy, aby w razie błędu zapisu I/O nie utracić spójności stanu w pamięci.
        var updatedNotes = _notes.Select(n => n.Clone()).ToList();
        Note savedNote;
        bool wasNew;

        if (_editingNoteId is null)
        {
            wasNew = true;
            savedNote = new Note
            {
                Id = Guid.NewGuid().ToString(),
                Title = trimmedTitle,
                Content = content,
                CreatedAt = now,
                UpdatedAt = now
            };
            updatedNotes.Add(savedNote);
        }
        else
        {
            var existing = updatedNotes.FirstOrDefault(n => n.Id == _editingNoteId);
            if (existing is not null)
            {
                wasNew = false;
                existing.Title = trimmedTitle;
                existing.Content = content;
                existing.UpdatedAt = now;
                savedNote = existing;
            }
            else
            {
                wasNew = true;
                savedNote = new Note
                {
                    Id = Guid.NewGuid().ToString(),
                    Title = trimmedTitle,
                    Content = content,
                    CreatedAt = now,
                    UpdatedAt = now
                };
                updatedNotes.Add(savedNote);
            }
        }

        try
        {
            _repository.SaveNotes(updatedNotes);
        }
        catch (Exception ex)
        {
            ShowStatus($"Nie udało się zapisać notatki: {ex.Message}", StatusKind.Error, autoHide: false);
            return;
        }

        RefreshNotesCollection(updatedNotes);

        var selectedInList = _notes.FirstOrDefault(n => n.Id == savedNote.Id);
        if (selectedInList is not null)
        {
            _isUpdatingSelection = true;
            try
            {
                NotesListBox.SelectedItem = selectedInList;
            }
            finally
            {
                _isUpdatingSelection = false;
            }

            SwitchToEditMode(selectedInList, clearStatus: false);
        }

        var confirmation = wasNew ? "Dodano i zapisano nową notatkę." : "Zapisano zmiany w notatce.";
        ShowStatus(confirmation, StatusKind.Success, autoHide: true);
    }

    private void DeleteNoteButton_OnClick(object? sender, RoutedEventArgs e)
    {
        if (_editingNoteId is null)
        {
            ShowStatus("Wybierz notatkę z listy, aby ją usunąć.", StatusKind.Warning, autoHide: false);
            return;
        }

        var updatedNotes = _notes
            .Where(n => n.Id != _editingNoteId)
            .Select(n => n.Clone())
            .ToList();

        if (updatedNotes.Count == _notes.Count)
        {
            SwitchToNewNoteMode(clearStatus: true);
            return;
        }

        try
        {
            _repository.SaveNotes(updatedNotes);
        }
        catch (Exception ex)
        {
            ShowStatus($"Nie udało się usunąć notatki: {ex.Message}", StatusKind.Error, autoHide: false);
            return;
        }

        RefreshNotesCollection(updatedNotes);
        SwitchToNewNoteMode(clearStatus: false);
        ShowStatus("Usunięto notatkę.", StatusKind.Success, autoHide: true);
    }

    private void ShowStatus(string message, StatusKind kind, bool autoHide)
    {
        _statusTimer.Stop();

        StatusTextBlock.Text = message;

        switch (kind)
        {
            case StatusKind.Success:
                StatusBorder.Background = new SolidColorBrush(Color.FromArgb(35, 34, 197, 94));
                StatusBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(160, 22, 163, 74));
                break;
            case StatusKind.Warning:
                StatusBorder.Background = new SolidColorBrush(Color.FromArgb(40, 245, 158, 11));
                StatusBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(180, 217, 119, 6));
                break;
            case StatusKind.Error:
                StatusBorder.Background = new SolidColorBrush(Color.FromArgb(40, 239, 68, 68));
                StatusBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(180, 220, 38, 38));
                break;
        }

        StatusBorder.IsVisible = true;

        if (autoHide)
        {
            _statusTimer.Start();
        }
    }

    private void HideStatus()
    {
        _statusTimer.Stop();
        StatusBorder.IsVisible = false;
        StatusTextBlock.Text = string.Empty;
    }
}
