using System.Globalization;
using System.Text.Json;

internal static class Program
{
    private static readonly string DataFilePath =
        Path.Combine(Environment.CurrentDirectory, "tasks.json");

    private static List<TrackedTask> _tasks = [];
    private static int _nextId;

    private static void Main()
    {
        try
        {
            _tasks = TaskStorage.Load(DataFilePath);
        }
        catch (JsonException ex)
        {
            Console.WriteLine($"Could not read the task file because its JSON is invalid: {ex.Message}");
            return;
        }
        catch (IOException ex)
        {
            Console.WriteLine($"Could not read the task file: {ex.Message}");
            return;
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.WriteLine($"Access to the task file was denied: {ex.Message}");
            return;
        }

        _tasks = NormalizeTasks(_tasks);
        _nextId = _tasks.Count == 0 ? 1 : _tasks.Max(task => task.Id) + 1;
        RunMenu();
    }

    private static List<TrackedTask> NormalizeTasks(List<TrackedTask> tasks)
    {
        HashSet<int> usedIds = [];
        int nextId = 1;

        foreach (TrackedTask task in tasks)
        {
            if (task.Id < 1 || usedIds.Contains(task.Id))
            {
                while (usedIds.Contains(nextId))
                {
                    nextId++;
                }

                task.Id = nextId++;
            }

            usedIds.Add(task.Id);
            task.Title = task.Title.Trim();
        }

        return tasks.Where(task => !string.IsNullOrWhiteSpace(task.Title)).ToList();
    }

    private static void RunMenu()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("====================");
            Console.WriteLine("    TASK TRACKER");
            Console.WriteLine("====================");
            Console.WriteLine("1. Add a task");
            Console.WriteLine("2. View tasks");
            Console.WriteLine("3. Complete a task");
            Console.WriteLine("4. Delete a task");
            Console.WriteLine("5. Exit");
            Console.WriteLine("6. Reopen a task");
            Console.WriteLine("7. Edit a task");
            Console.WriteLine("8. Search tasks");
            Console.WriteLine("9. Clear completed tasks");
            Console.Write("Choose an option: ");

            string? choice = Console.ReadLine()?.Trim();
            if (choice is null)
            {
                Console.WriteLine("\nGoodbye!");
                return;
            }

            switch (choice)
            {
                case "1":
                    AddTask();
                    break;
                case "2":
                    ViewTasks();
                    break;
                case "3":
                    CompleteTask();
                    break;
                case "4":
                    DeleteTask();
                    break;
                case "5":
                    Console.WriteLine("Goodbye!");
                    return;
                case "6":
                    ReopenTask();
                    break;
                case "7":
                    EditTask();
                    break;
                case "8":
                    SearchTasks();
                    break;
                case "9":
                    ClearCompletedTasks();
                    break;
                default:
                    Console.WriteLine("Please choose a number from 1 to 9.");
                    break;
            }
        }
    }

    private static void AddTask()
    {
        Console.Write("Task title: ");
        string? title = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            Console.WriteLine("A task title cannot be empty.");
            return;
        }

        DateOnly? dueDate = ReadDueDate();
        TaskPriority? priority = ReadPriority();
        if (priority is null)
        {
            Console.WriteLine("Task was not added because input ended.");
            return;
        }

        _tasks.Add(new TrackedTask
        {
            Id = _nextId++,
            Title = title,
            DueDate = dueDate,
            Priority = priority.Value
        });

        Console.WriteLine("Task added.");
        SaveTasks();
    }

    private static DateOnly? ReadDueDate()
    {
        return ReadDueDate(null);
    }

    private static DateOnly? ReadDueDate(DateOnly? currentValue)
    {
        while (true)
        {
            string current = currentValue.HasValue
                ? $" (current: {currentValue.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)})"
                : "";
            Console.Write($"Due date (YYYY-MM-DD, or press Enter for none){current}: ");
            string? input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input))
            {
                return currentValue;
            }

            if (string.Equals(input.Trim(), "none", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (DateOnly.TryParseExact(
                    input.Trim(),
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateOnly dueDate))
            {
                return dueDate;
            }

            Console.WriteLine("Enter a date like 2026-12-31, or leave it blank.");
        }
    }

    private static TaskPriority? ReadPriority()
    {
        return ReadPriority(null);
    }

    private static TaskPriority? ReadPriority(TaskPriority? currentValue)
    {
        while (true)
        {
            string current = currentValue.HasValue ? $" (current: {currentValue.Value})" : "";
            Console.Write($"Priority (1 = Low, 2 = Medium, 3 = High){current}: ");
            string? input = Console.ReadLine()?.Trim();
            if (input is null)
            {
                return null;
            }
            if (input.Length == 0 && currentValue.HasValue)
            {
                return currentValue;
            }

            switch (input)
            {
                case "1":
                    return TaskPriority.Low;
                case "2":
                    return TaskPriority.Medium;
                case "3":
                    return TaskPriority.High;
                default:
                    Console.WriteLine("Choose 1, 2, or 3.");
                    break;
            }
        }
    }

    private static void ViewTasks()
    {
        if (_tasks.Count == 0)
        {
            Console.WriteLine("No tasks yet.");
            return;
        }

        int completedCount = _tasks.Count(task => task.IsCompleted);
        Console.WriteLine(
            $"\nSummary: {_tasks.Count} total, {_tasks.Count - completedCount} to do, {completedCount} done");
        Console.WriteLine("\nYour tasks:");
        foreach (TrackedTask task in _tasks)
        {
            string status = task.IsCompleted ? "Done" : "To do";
            string dueDate = task.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "none";
            string dueStatus = !task.IsCompleted && task.DueDate.HasValue &&
                               task.DueDate.Value < DateOnly.FromDateTime(DateTime.Today)
                ? " (overdue)"
                : "";
            Console.WriteLine(
                $"#{task.Id} [{status}] {task.Title} | Due: {dueDate}{dueStatus} | Priority: {task.Priority}");
        }
    }

    private static void CompleteTask()
    {
        TrackedTask? task = SelectTask("complete");
        if (task is null)
        {
            return;
        }

        if (task.IsCompleted)
        {
            Console.WriteLine("That task is already complete.");
            return;
        }

        task.IsCompleted = true;
        if (SaveTasks())
        {
            Console.WriteLine($"Completed: {task.Title}");
        }
        else
        {
            task.IsCompleted = false;
        }
    }

    private static void DeleteTask()
    {
        TrackedTask? task = SelectTask("delete");
        if (task is null)
        {
            return;
        }

        Console.Write($"Delete \"{task.Title}\"? (y/N): ");
        if (!string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Delete cancelled.");
            return;
        }

        int index = _tasks.IndexOf(task);
        _tasks.Remove(task);
        if (SaveTasks())
        {
            Console.WriteLine($"Deleted: {task.Title}");
        }
        else
        {
            _tasks.Insert(index, task);
        }
    }

    private static void ReopenTask()
    {
        TrackedTask? task = SelectTask("reopen");
        if (task is null)
        {
            return;
        }

        if (!task.IsCompleted)
        {
            Console.WriteLine("That task is already to do.");
            return;
        }

        task.IsCompleted = false;
        if (SaveTasks())
        {
            Console.WriteLine($"Reopened: {task.Title}");
        }
        else
        {
            task.IsCompleted = true;
        }
    }

    private static void EditTask()
    {
        TrackedTask? task = SelectTask("edit");
        if (task is null)
        {
            return;
        }

        string originalTitle = task.Title;
        DateOnly? originalDueDate = task.DueDate;
        TaskPriority originalPriority = task.Priority;

        Console.Write($"New title (Enter to keep \"{task.Title}\"): ");
        string? title = Console.ReadLine()?.Trim();
        if (title is not null && title.Length > 0)
        {
            task.Title = title;
        }

        task.DueDate = ReadDueDate(task.DueDate);
        TaskPriority? priority = ReadPriority(task.Priority);
        if (priority is null)
        {
            task.Title = originalTitle;
            task.DueDate = originalDueDate;
            task.Priority = originalPriority;
            Console.WriteLine("Edit cancelled because input ended.");
            return;
        }

        task.Priority = priority.Value;
        if (SaveTasks())
        {
            Console.WriteLine($"Updated: {task.Title}");
        }
        else
        {
            task.Title = originalTitle;
            task.DueDate = originalDueDate;
            task.Priority = originalPriority;
        }
    }

    private static void SearchTasks()
    {
        Console.Write("Search: ");
        string? query = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(query))
        {
            Console.WriteLine("A search term cannot be empty.");
            return;
        }

        TrackedTask[] matches = _tasks
            .Where(task => task.Title.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (matches.Length == 0)
        {
            Console.WriteLine("No matching tasks found.");
            return;
        }

        Console.WriteLine($"\nMatches ({matches.Length}):");
        foreach (TrackedTask task in matches)
        {
            string status = task.IsCompleted ? "Done" : "To do";
            string dueDate = task.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "none";
            Console.WriteLine(
                $"#{task.Id} [{status}] {task.Title} | Due: {dueDate} | Priority: {task.Priority}");
        }
    }

    private static void ClearCompletedTasks()
    {
        int completedCount = _tasks.Count(task => task.IsCompleted);
        if (completedCount == 0)
        {
            Console.WriteLine("There are no completed tasks to clear.");
            return;
        }

        Console.Write($"Clear {completedCount} completed task(s)? (y/N): ");
        if (!string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Clear cancelled.");
            return;
        }

        List<TrackedTask> removedTasks = _tasks.Where(task => task.IsCompleted).ToList();
        _tasks.RemoveAll(task => task.IsCompleted);
        if (SaveTasks())
        {
            Console.WriteLine($"Cleared {removedTasks.Count} completed task(s).");
        }
        else
        {
            _tasks.AddRange(removedTasks);
            _tasks = _tasks.OrderBy(task => task.Id).ToList();
        }
    }

    private static TrackedTask? SelectTask(string action)
    {
        if (_tasks.Count == 0)
        {
            Console.WriteLine("There are no tasks to select.");
            return null;
        }

        ViewTasks();
        while (true)
        {
            Console.Write($"Enter the ID of the task to {action}: ");
            string? input = Console.ReadLine()?.Trim();
            if (input is null)
            {
                return null;
            }

            if (int.TryParse(input, out int id))
            {
                TrackedTask? task = _tasks.FirstOrDefault(item => item.Id == id);
                if (task is not null)
                {
                    return task;
                }
            }

            Console.WriteLine("That task ID was not found. Try again.");
        }
    }

    private static bool SaveTasks()
    {
        try
        {
            TaskStorage.Save(_tasks, DataFilePath);
            return true;
        }
        catch (JsonException ex)
        {
            Console.WriteLine($"Could not encode tasks: {ex.Message}");
        }
        catch (IOException ex)
        {
            Console.WriteLine($"Could not save tasks: {ex.Message}");
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.WriteLine($"Access to the task file was denied: {ex.Message}");
        }

        return false;
    }
}
