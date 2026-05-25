using Microsoft.EntityFrameworkCore;
using MarkdownNotes.Models;

namespace MarkdownNotes.Data;

public class AppDbContext : DbContext
{
    public DbSet<Note> Notes => Set<Note>();

    protected override void OnConfiguring(DbContextOptionsBuilder opt)
        => opt.UseSqlite("Data Source=notes.db");
}
