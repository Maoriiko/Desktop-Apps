using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FileOrganizer.Services;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;

namespace FileOrganizer.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly DuplicateFinderService _svc = new();

    [ObservableProperty] private string _scanPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    [ObservableProperty] private ObservableCollection<DuplicateGroup> _duplicates = new();
    [ObservableProperty] private int _progress;
    [ObservableProperty] private bool _isScanning;
    [ObservableProperty] private string _statusText = "Ready. Select a folder and click Scan.";
    [ObservableProperty] private long _reclaimableBytes;

    [RelayCommand]
    private void BrowseFolder()
    {
        var dialog = new System.Windows.Forms.FolderBrowserDialog();
        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            ScanPath = dialog.SelectedPath;
    }

    [RelayCommand]
    private async Task Scan()
    {
        IsScanning = true;
        Duplicates.Clear();
        Progress = 0;
        StatusText = "Scanning...";
        var prog = new Progress<int>(p => { Progress = p; StatusText = $"Scanning... {p}%"; });
        try
        {
            var results = await _svc.FindDuplicatesAsync(ScanPath, prog);
            Duplicates = new ObservableCollection<DuplicateGroup>(results);
            ReclaimableBytes = _svc.GetReclaimableBytes(results);
            StatusText = $"Found {results.Count} duplicate groups. {ReclaimableBytes / 1024 / 1024} MB reclaimable.";
        }
        catch (Exception ex) { StatusText = $"Error: {ex.Message}"; }
        finally { IsScanning = false; }
    }

    [RelayCommand]
    private void DeleteDuplicate(string filePath)
    {
        if (MessageBox.Show($"Delete {Path.GetFileName(filePath)}?", "Confirm", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
        {
            File.Delete(filePath);
            foreach (var group in Duplicates)
                group.Files.Remove(filePath);
            StatusText = $"Deleted: {filePath}";
        }
    }
}
