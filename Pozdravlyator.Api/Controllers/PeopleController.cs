using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pozdravlyator.Api.Data;
using Pozdravlyator.Api.Models;

namespace Pozdravlyator.Api.Controllers;

// Все адреса этого контроллера начинаются с /api/people
[ApiController]
[Route("api/people")]
public class PeopleController : ControllerBase
{
    private static readonly string[] AllowedPhotoExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
    private const long MaxPhotoSizeBytes = 5 * 1024 * 1024; // 5 МБ

    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public PeopleController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    // GET /api/people?sort=birthday|name - полный список для страницы "Все дни рождения"
    [HttpGet]
    public async Task<ActionResult<IEnumerable<PersonDto>>> GetAll([FromQuery] string sort = "birthday")
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var people = await _db.People.AsNoTracking().ToListAsync();
        var dtos = people.Select(p => PersonDto.FromEntity(p, today));

        dtos = sort == "name"
            ? dtos.OrderBy(p => p.FullName, StringComparer.CurrentCultureIgnoreCase)
            : dtos.OrderBy(p => p.DaysUntilBirthday).ThenBy(p => p.FullName);

        return Ok(dtos);
    }

    // GET /api/people/upcoming?days=30 - для главной страницы: сегодняшние и ближайшие ДР
    [HttpGet("upcoming")]
    public async Task<ActionResult<IEnumerable<PersonDto>>> GetUpcoming([FromQuery] int days = 30)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var people = await _db.People.AsNoTracking().ToListAsync();

        var dtos = people
            .Select(p => PersonDto.FromEntity(p, today))
            .Where(p => p.DaysUntilBirthday <= days)
            .OrderBy(p => p.DaysUntilBirthday)
            .ThenBy(p => p.FullName);

        return Ok(dtos);
    }

    // GET /api/people/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<PersonDto>> GetById(int id)
    {
        var person = await _db.People.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (person is null) return NotFound();

        return Ok(PersonDto.FromEntity(person, DateOnly.FromDateTime(DateTime.Now)));
    }

    // POST /api/people - создание новой записи (multipart/form-data, т.к. может быть файл фото)
    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<PersonDto>> Create([FromForm] PersonFormRequest request)
    {
        if (!TryParseBirthDate(request.BirthDate, out var birthDate, out var dateError))
            return BadRequest(new { message = dateError });

        string? photoFileName = null;
        if (request.Photo is not null)
        {
            var (ok, error, fileName) = await SavePhotoAsync(request.Photo);
            if (!ok) return BadRequest(new { message = error });
            photoFileName = fileName;
        }

        var person = new Person
        {
            FullName = request.FullName.Trim(),
            BirthDate = birthDate,
            Group = string.IsNullOrWhiteSpace(request.Group) ? null : request.Group.Trim(),
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            PhotoFileName = photoFileName,
        };

        _db.People.Add(person);
        await _db.SaveChangesAsync();

        var dto = PersonDto.FromEntity(person, DateOnly.FromDateTime(DateTime.Now));
        return CreatedAtAction(nameof(GetById), new { id = person.Id }, dto);
    }

    // PUT /api/people/5 - редактирование существующей записи
    [HttpPut("{id:int}")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<PersonDto>> Update(int id, [FromForm] PersonFormRequest request)
    {
        var person = await _db.People.FirstOrDefaultAsync(p => p.Id == id);
        if (person is null) return NotFound();

        if (!TryParseBirthDate(request.BirthDate, out var birthDate, out var dateError))
            return BadRequest(new { message = dateError });

        if (request.Photo is not null)
        {
            var (ok, error, fileName) = await SavePhotoAsync(request.Photo);
            if (!ok) return BadRequest(new { message = error });

            DeletePhotoFile(person.PhotoFileName);
            person.PhotoFileName = fileName;
        }
        else if (request.RemovePhoto)
        {
            DeletePhotoFile(person.PhotoFileName);
            person.PhotoFileName = null;
        }

        person.FullName = request.FullName.Trim();
        person.BirthDate = birthDate;
        person.Group = string.IsNullOrWhiteSpace(request.Group) ? null : request.Group.Trim();
        person.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

        await _db.SaveChangesAsync();

        return Ok(PersonDto.FromEntity(person, DateOnly.FromDateTime(DateTime.Now)));
    }

    // DELETE /api/people/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var person = await _db.People.FirstOrDefaultAsync(p => p.Id == id);
        if (person is null) return NotFound();

        DeletePhotoFile(person.PhotoFileName);
        _db.People.Remove(person);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    private static bool TryParseBirthDate(string raw, out DateOnly birthDate, out string? error)
    {
        // <input type="date"> в браузере всегда присылает дату в формате yyyy-MM-dd.
        if (!DateOnly.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out birthDate))
        {
            error = "Некорректная дата рождения.";
            return false;
        }

        if (birthDate > DateOnly.FromDateTime(DateTime.Now))
        {
            error = "Дата рождения не может быть в будущем.";
            return false;
        }

        error = null;
        return true;
    }

    private async Task<(bool Ok, string? Error, string? FileName)> SavePhotoAsync(IFormFile photo)
    {
        if (photo.Length == 0) return (false, "Файл фотографии пуст.", null);
        if (photo.Length > MaxPhotoSizeBytes) return (false, "Фотография не должна превышать 5 МБ.", null);

        var extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
        if (!AllowedPhotoExtensions.Contains(extension))
            return (false, "Допустимые форматы фото: JPG, PNG, GIF, WEBP.", null);

        var uploadsPath = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(uploadsPath);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var filePath = Path.Combine(uploadsPath, fileName);

        await using (var stream = System.IO.File.Create(filePath))
        {
            await photo.CopyToAsync(stream);
        }

        return (true, null, fileName);
    }

    private void DeletePhotoFile(string? fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return;

        var filePath = Path.Combine(_env.WebRootPath, "uploads", fileName);
        if (System.IO.File.Exists(filePath))
        {
            System.IO.File.Delete(filePath);
        }
    }
}
