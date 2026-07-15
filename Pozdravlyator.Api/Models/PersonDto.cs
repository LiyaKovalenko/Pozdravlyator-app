namespace Pozdravlyator.Api.Models;

// DTO (Data Transfer Object) - то, что API реально отдаёт наружу в JSON.
// В отличие от Person, здесь есть уже посчитанные поля (возраст, дни до ДР),
// чтобы фронтенду не пришлось самому заниматься арифметикой с датами.
public class PersonDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateOnly BirthDate { get; set; }
    public string? Group { get; set; }
    public string? Notes { get; set; }
    public string? PhotoUrl { get; set; }

    public int Age { get; set; }
    public int TurningAge { get; set; }
    public int DaysUntilBirthday { get; set; }
    public bool IsToday { get; set; }
    public bool AlreadyCelebratedThisYear { get; set; }

    public static PersonDto FromEntity(Person p, DateOnly today)
    {
        var nextBirthday = NextBirthday(p.BirthDate, today);

        return new PersonDto
        {
            Id = p.Id,
            FullName = p.FullName,
            BirthDate = p.BirthDate,
            Group = p.Group,
            Notes = p.Notes,
            PhotoUrl = p.PhotoFileName is null ? null : $"/uploads/{p.PhotoFileName}",
            Age = CurrentAge(p.BirthDate, today),
            TurningAge = nextBirthday.Year - p.BirthDate.Year,
            DaysUntilBirthday = nextBirthday.DayNumber - today.DayNumber,
            IsToday = nextBirthday == today,
            AlreadyCelebratedThisYear = nextBirthday.Year > today.Year,
        };
    }

    private static int CurrentAge(DateOnly birthDate, DateOnly today)
    {
        var age = today.Year - birthDate.Year;
        if (birthDate.AddYears(age) > today) age--;
        return age;
    }

    // Ближайший день рождения считая от today (может быть сегодня, либо в этом
    // или в следующем году). 29 февраля у некоторых - на такой случай в невисокосный
    // год праздник переносится на 28 февраля.
    private static DateOnly NextBirthday(DateOnly birthDate, DateOnly today)
    {
        var next = SafeDate(today.Year, birthDate.Month, birthDate.Day);
        if (next < today)
        {
            next = SafeDate(today.Year + 1, birthDate.Month, birthDate.Day);
        }
        return next;
    }

    private static DateOnly SafeDate(int year, int month, int day)
    {
        var daysInMonth = DateTime.DaysInMonth(year, month);
        return new DateOnly(year, month, Math.Min(day, daysInMonth));
    }
}
