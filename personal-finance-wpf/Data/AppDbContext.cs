using Microsoft.EntityFrameworkCore;
using FinanceApp.Models;

namespace FinanceApp.Data;

public class AppDbContext : DbContext
{
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Category> Categories => Set<Category>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlite("Data Source=finance.db");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Food", Color = "#E74C3C", Type = TransactionType.Expense },
            new Category { Id = 2, Name = "Rent", Color = "#3498DB", Type = TransactionType.Expense },
            new Category { Id = 3, Name = "Salary", Color = "#2ECC71", Type = TransactionType.Income },
            new Category { Id = 4, Name = "Transport", Color = "#F39C12", Type = TransactionType.Expense }
        );
    }
}
