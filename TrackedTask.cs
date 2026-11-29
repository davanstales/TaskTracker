internal sealed class TrackedTask
{
    private string _title = "";

    public int Id { get; set; }
    public string Title
    {
        get => _title;
        set => _title = value?.Trim() ?? "";
    }
    public DateOnly? DueDate { get; set; }
    public TaskPriority Priority { get; set; }
    public bool IsCompleted { get; set; }
}

internal enum TaskPriority
{
    Low,
    Medium,
    High
}
