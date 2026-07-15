using Microsoft.EntityFrameworkCore;
using Pozdravlyator.Api.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// База данных: SQLite - это один файл на диске, сервер БД устанавливать не нужно.
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Data Source=pozdravlyator.db";
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

var app = builder.Build();

// При каждом запуске приложение само создаёт файл базы данных и применяет
// миграции, если их ещё не было - вручную ничего настраивать не нужно.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Отдаём статические файлы SPA из wwwroot (index.html, all.html, edit.html, css, js)
// и загруженные фотографии из wwwroot/uploads.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthorization();

app.MapControllers();

app.Run();
