using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanceApp.Data;
using FinanceApp.Models;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using Microsoft.EntityFrameworkCore;
using System.Collections.ObjectModel;

namespace FinanceApp.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly AppDbContext _db;

    [ObservableProperty] private ObservableCollection<Transaction> _transactions = new();
    [ObservableProperty] private ObservableCollection<Category> _categories = new();
    [ObservableProperty] private decimal _totalIncome;
    [ObservableProperty] private decimal _totalExpenses;
    [ObservableProperty] private decimal _netBalance;
    [ObservableProperty] private ISeries[] _chartSeries = Array.Empty<ISeries>();
    [ObservableProperty] private string _selectedMonth = DateTime.Today.ToString("yyyy-MM");

    // New transaction form fields
    [ObservableProperty] private decimal _newAmount;
    [ObservableProperty] private string _newDescription = string.Empty;
    [ObservableProperty] private string _newCategory = string.Empty;
    [ObservableProperty] private TransactionType _newType = TransactionType.Expense;
    [ObservableProperty] private DateTime _newDate = DateTime.Today;

    public MainViewModel()
    {
        _db = new AppDbContext();
        _db.Database.EnsureCreated();
        LoadDataCommand.Execute(null);
    }

    [RelayCommand]
    private async Task LoadData()
    {
        var parts = SelectedMonth.Split('-');
        var year = int.Parse(parts[0]);
        var month = int.Parse(parts[1]);

        var txs = await _db.Transactions
            .Where(t => t.Date.Year == year && t.Date.Month == month)
            .OrderByDescending(t => t.Date)
            .ToListAsync();

        Transactions = new ObservableCollection<Transaction>(txs);
        TotalIncome = txs.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);
        TotalExpenses = txs.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount);
        NetBalance = TotalIncome - TotalExpenses;

        var cats = await _db.Categories.ToListAsync();
        Categories = new ObservableCollection<Category>(cats);

        // Build pie chart for expenses by category
        var byCategory = txs
            .Where(t => t.Type == TransactionType.Expense)
            .GroupBy(t => t.Category)
            .Select(g => new PieSeries<decimal>
            {
                Name = g.Key,
                Values = new[] { g.Sum(t => t.Amount) }
            }).ToArray<ISeries>();

        ChartSeries = byCategory.Length > 0 ? byCategory : new ISeries[]
        {
            new PieSeries<decimal> { Name = "No data", Values = new[] { 1m } }
        };
    }

    [RelayCommand]
    private async Task AddTransaction()
    {
        if (NewAmount <= 0 || string.IsNullOrWhiteSpace(NewCategory)) return;

        var tx = new Transaction
        {
            Amount = NewAmount,
            Category = NewCategory,
            Description = NewDescription,
            Type = NewType,
            Date = NewDate
        };
        _db.Transactions.Add(tx);
        await _db.SaveChangesAsync();

        NewAmount = 0;
        NewDescription = string.Empty;
        await LoadData();
    }

    [RelayCommand]
    private async Task DeleteTransaction(Transaction tx)
    {
        _db.Transactions.Remove(tx);
        await _db.SaveChangesAsync();
        await LoadData();
    }
}
