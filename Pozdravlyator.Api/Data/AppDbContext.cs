using Microsoft.EntityFrameworkCore;
using Pozdravlyator.Api.Models;

namespace Pozdravlyator.Api.Data;

// EF Core DbContext - объект, через который всё приложение общается с базой данных.
// People - это таблица "People" в SQLite-файле.
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Person> People => Set<Person>();
}
