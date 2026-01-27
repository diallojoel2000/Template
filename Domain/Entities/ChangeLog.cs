namespace Domain.Entities;

public record ChangeLog
{
    public long Id { get; set; }
    public string EntityName { get; set; } = null!;
    public string PropertyName { get; set; } = null!;
    public string PrimaryKeyValue { get; set; } = null!;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public DateTime DateChanged { get; set; }
}
