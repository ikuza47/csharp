namespace Csharp_Rojko_4;

public static class RaceRules
{
    public const int MinLapSeconds = 30;
    public const int MaxLapSeconds = 600;

    public static readonly string[] Cars = ["Street", "Sport", "Prototype"];
    public static readonly string[] Tracks = ["Учебный овал", "Городское кольцо", "Спринт"];

    public static void Validate(RaceResult entry)
    {
        if (entry is null)
            throw new ArgumentException("Запись отсутствует");

        if (string.IsNullOrWhiteSpace(entry.Driver))
            throw new ArgumentException("Укажите имя пилота");

        if (!Cars.Contains(entry.Car))
            throw new ArgumentException("Неизвестная категория автомобиля");

        if (!Tracks.Contains(entry.Track))
            throw new ArgumentException("Неизвестная трасса");

        if (entry.LapSeconds is < MinLapSeconds or > MaxLapSeconds)
            throw new ArgumentException($"Время круга должно быть в диапазоне {MinLapSeconds}–{MaxLapSeconds} с");
    }

    public static void ValidateImport(List<RaceResult> entries)
    {
        if (entries is null)
            throw new ArgumentException("Файл импорта пуст");

        var uniqueIds = new HashSet<long>();
        foreach (var entry in entries)
        {
            Validate(entry);
            if (entry.Id <= 0)
                throw new ArgumentException($"Некорректный Id: {entry.Id}");
            if (!uniqueIds.Add(entry.Id))
                throw new ArgumentException($"Дублирующийся Id: {entry.Id}");
        }
    }
}
