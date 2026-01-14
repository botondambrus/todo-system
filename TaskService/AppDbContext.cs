using Microsoft.EntityFrameworkCore;
using TaskService.Models;

namespace TaskService;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<TodoTask> Tasks => Set<TodoTask>();
}
