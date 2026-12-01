namespace Restaurant.Domain.Entities;

public class SystemSettingsRecord
{
    public const int SingletonId = 1;

    public int Id { get; set; }
    public string Json { get; set; } = "{}";
}
