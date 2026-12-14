using System.Text.RegularExpressions;

namespace AnimalHotel.Helpers;

public static class Validation
{
    private static readonly Regex EmailRegex = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static string Required(string value, string fieldName, int maxLength)
    {
        value = (value ?? string.Empty).Trim();
        if (value.Length == 0)
            throw new ArgumentException($"Поле «{fieldName}» обязательно для заполнения.");
        if (value.Length > maxLength)
            throw new ArgumentException($"Поле «{fieldName}» не должно превышать {maxLength} символов.");
        return value;
    }

    public static string Optional(string value, string fieldName, int maxLength)
    {
        value = (value ?? string.Empty).Trim();
        if (value.Length > maxLength)
            throw new ArgumentException($"Поле «{fieldName}» не должно превышать {maxLength} символов.");
        return value.Length == 0 ? null : value;
    }

    public static void ValidateClient(string fullName, string phone, string email, string animalName, string species)
    {
        Required(fullName, "ФИО владельца", 200);
        Required(phone, "Телефон", 50);
        Required(animalName, "Кличка животного", 100);
        Required(species, "Вид животного", 100);

        var normalizedEmail = Optional(email, "Email", 200);
        if (normalizedEmail != null && !EmailRegex.IsMatch(normalizedEmail))
            throw new ArgumentException("Укажите корректный адрес электронной почты или оставьте поле пустым.");
    }

    public static void ValidateRoom(string name, decimal price)
    {
        Required(name, "Название номера", 100);
        if (price <= 0)
            throw new ArgumentException("Цена за сутки должна быть больше нуля.");
        if (price > 99999999.99m)
            throw new ArgumentException("Цена за сутки слишком велика.");
    }

    public static string ToDbString(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
