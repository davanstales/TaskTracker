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

        _nextId = _tasks.Count == 0 ? 1 : _tasks.Max(task => task.Id) + 1;
        RunMenu();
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
                default:
                    Console.WriteLine("Please choose a number from 1 to 5.");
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
        while (true)
        {
            Console.Write("Due date (YYYY-MM-DD, or press Enter for none): ");
            string? input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input))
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
        while (true)
        {
            Console.Write("Priority (1 = Low, 2 = Medium, 3 = High): ");
            string? input = Console.ReadLine()?.Trim();
            if (input is null)
            {
                return null;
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

        Console.WriteLine("\nYour tasks:");
        foreach (TrackedTask task in _tasks)
        {
            string status = task.IsCompleted ? "Done" : "To do";
            string dueDate = task.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "none";
            Console.WriteLine(
                $"#{task.Id} [{status}] {task.Title} | Due: {dueDate} | Priority: {task.Priority}");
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
        Console.WriteLine($"Completed: {task.Title}");
        SaveTasks();
    }

    private static void DeleteTask()
    {
        TrackedTask? task = SelectTask("delete");
        if (task is null)
        {
            return;
        }

        _tasks.Remove(task);
        Console.WriteLine($"Deleted: {task.Title}");
        SaveTasks();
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

    private static void SaveTasks()
    {
        try
        {
            TaskStorage.Save(_tasks, DataFilePath);
        }
        catch (IOException ex)
        {
            Console.WriteLine($"Could not save tasks: {ex.Message}");
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.WriteLine($"Access to the task file was denied: {ex.Message}");
        }
    }
}
