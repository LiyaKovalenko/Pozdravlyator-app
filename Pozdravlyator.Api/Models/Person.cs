namespace Pozdravlyator.Api.Models;

// Одна запись = один именинник. Это то, что хранится в базе данных (таблица People).
public class Person
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    // DateOnly хранит только дату без времени - для дня рождения время не нужно.
    public DateOnly BirthDate { get; set; }

    // Категория: "Друзья", "Семья", "Коллеги" и т.п. Необязательное поле.
    public string? Group { get; set; }

    public string? Notes { get; set; }

    // Хранится только имя файла фотографии (сам файл лежит в wwwroot/uploads).
    public string? PhotoFileName { get; set; }
}
