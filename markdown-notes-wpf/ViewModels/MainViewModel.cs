using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MarkdownNotes.Data;
using MarkdownNotes.Models;
using Markdig;
using Microsoft.EntityFrameworkCore;
using System.Collections.ObjectModel;
using System.Timers;

namespace MarkdownNotes.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly AppDbContext _db = new();
    private readonly System.Timers.Timer _autoSave = new(30_000);

    [ObservableProperty] private ObservableCollection<Note> _notes = new();
    [ObservableProperty] private Note? _selectedNote;
    [ObservableProperty] private string _markdownContent = string.Empty;
    [ObservableProperty] private string _previewHtml = "<p>Select a note to start editing.</p>";
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private bool _isDirty;

    public MainViewModel()
    {
        _db.Database.EnsureCreated();
        _autoSave.Elapsed += async (_, _) => { if (IsDirty) await SaveCurrentNoteAsync(); };
        _autoSave.Start();
        LoadNotesCommand.Execute(null);
    }

    partial void OnMarkdownContentChanged(string value)
    {
        IsDirty = true;
        var pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();
        PreviewHtml = $@"<html><head><style>body{{font-family:system-ui;padding:16px;line-height:1.6}} code{{background:#f4f4f4;padding:2px 6px;border-radius:3px}} pre{{background:#f4f4f4;padding:12px;border-radius:4px}} blockquote{{border-left:4px solid #ddd;margin:0;padding:0 12px;color:#666}}</style></head><body>{Markdown.ToHtml(value, pipeline)}</body></html>";
    }

    [RelayCommand]
    private async Task LoadNotes()
    {
        var notes = await _db.Notes.OrderByDescending(n => n.IsPinned).ThenByDescending(n => n.UpdatedAt).ToListAsync();
        Notes = new ObservableCollection<Note>(notes);
    }

    [RelayCommand]
    private void SelectNote(Note note)
    {
        SelectedNote = note;
        MarkdownContent = note.Content;
        IsDirty = false;
    }

    [RelayCommand]
    private async Task NewNote()
    {
        var note = new Note { Title = $"Note {DateTime.Now:HH:mm}" };
        _db.Notes.Add(note);
        await _db.SaveChangesAsync();
        await LoadNotes();
        SelectNote(note);
    }

    [RelayCommand]
    private async Task SaveCurrentNote()
    {
        if (SelectedNote is null) return;
        SelectedNote.Content = MarkdownContent;
        SelectedNote.UpdatedAt = DateTime.UtcNow;
        if (MarkdownContent.StartsWith("# "))
            SelectedNote.Title = MarkdownContent.Split('
')[0][2..].Trim();
        await _db.SaveChangesAsync();
        IsDirty = false;
        await LoadNotes();
    }

    [RelayCommand]
    private async Task DeleteNote(Note note)
    {
        _db.Notes.Remove(note);
        await _db.SaveChangesAsync();
        SelectedNote = null;
        MarkdownContent = string.Empty;
        await LoadNotes();
    }

    [RelayCommand]
    private async Task ExportHtml()
    {
        if (SelectedNote is null) return;
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), $"{SelectedNote.Title}.html");
        await File.WriteAllTextAsync(path, PreviewHtml);
    }
}
