using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace Pozdravlyator.Api.Models;

// То, что приходит от браузера при создании/редактировании записи.
// Данные приходят как multipart/form-data, потому что вместе с текстовыми
// полями может ехать файл фотографии.
public class PersonFormRequest
{
    [Required(ErrorMessage = "Укажите имя")]
    [MaxLength(200)]
    public string FullName { get; set; } = string.Empty;

    // Дата рождения в виде строки "yyyy-MM-dd" (так её присылает <input type="date">).
    [Required(ErrorMessage = "Укажите дату рождения")]
    public string BirthDate { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Group { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    // Необязательный файл фотографии.
    public IFormFile? Photo { get; set; }

    // При редактировании: true, если пользователь нажал "удалить фото".
    public bool RemovePhoto { get; set; }
}
