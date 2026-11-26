internal sealed class TrackedTask
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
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
