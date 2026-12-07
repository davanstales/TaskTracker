using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Json;

internal sealed record TaskRequest(
    string? Title,
    string? DueDate,
    string? Priority,
    bool? IsCompleted);

internal static class Program
{
    private static readonly string DataFilePath =
        Path.Combine(Environment.CurrentDirectory, "tasks.json");
    private static readonly object Sync = new();
    private static List<TrackedTask> _tasks = [];
    private static int _nextId = 1;

    private static void Main(string[] args)
    {
        try
        {
            _tasks = NormalizeTasks(TaskStorage.Load(DataFilePath));
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Could not load tasks: {ex.Message}");
            return;
        }

        _nextId = _tasks.Count == 0 ? 1 : _tasks.Max(task => task.Id) + 1;

        var builder = WebApplication.CreateBuilder(args);
        builder.Services.Configure<JsonOptions>(options =>
            options.SerializerOptions.Converters.Add(
                new System.Text.Json.Serialization.JsonStringEnumConverter()));

        var app = builder.Build();
        app.UseDefaultFiles();
        app.UseStaticFiles();

        app.MapGet("/api/tasks", (string? search) =>
        {
            lock (Sync)
            {
                IEnumerable<TrackedTask> tasks = _tasks;
                if (!string.IsNullOrWhiteSpace(search))
                {
                    tasks = tasks.Where(task =>
                        task.Title.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase));
                }

                return Results.Ok(tasks
                    .OrderBy(task => task.IsCompleted)
                    .ThenByDescending(task => task.Priority)
                    .ThenBy(task => task.DueDate ?? DateOnly.MaxValue)
                    .ToList());
            }
        });

        app.MapPost("/api/tasks", (TaskRequest request) =>
        {
            string title = request.Title?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(title))
                return Results.BadRequest(new { error = "Task title cannot be empty." });

            if (!TryParsePriority(request.Priority, out TaskPriority priority))
                return Results.BadRequest(new { error = "Choose Low, Medium, or High priority." });

            if (!TryParseDueDate(request.DueDate, out DateOnly? dueDate))
                return Results.BadRequest(new { error = "Due date must use YYYY-MM-DD format." });

            lock (Sync)
            {
                var task = new TrackedTask
                {
                    Id = _nextId++,
                    Title = title,
                    DueDate = dueDate,
                    Priority = priority
                };
                _tasks.Add(task);
                if (!TrySave())
                    return Results.Problem("Could not save the task.");
                return Results.Created($"/api/tasks/{task.Id}", task);
            }
        });

        app.MapPut("/api/tasks/{id:int}", (int id, TaskRequest request) =>
        {
            lock (Sync)
            {
                TrackedTask? task = _tasks.FirstOrDefault(item => item.Id == id);
                if (task is null)
                    return Results.NotFound();

                string title = request.Title?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(title))
                    return Results.BadRequest(new { error = "Task title cannot be empty." });
                if (!TryParsePriority(request.Priority, out TaskPriority priority))
                    return Results.BadRequest(new { error = "Choose Low, Medium, or High priority." });
                if (!TryParseDueDate(request.DueDate, out DateOnly? dueDate))
                    return Results.BadRequest(new { error = "Due date must use YYYY-MM-DD format." });

                task.Title = title;
                task.DueDate = dueDate;
                task.Priority = priority;
                if (!TrySave())
                    return Results.Problem("Could not save the task.");
                return Results.Ok(task);
            }
        });

        app.MapPatch("/api/tasks/{id:int}/toggle", (int id) =>
        {
            lock (Sync)
            {
                TrackedTask? task = _tasks.FirstOrDefault(item => item.Id == id);
                if (task is null)
                    return Results.NotFound();

                task.IsCompleted = !task.IsCompleted;
                if (!TrySave())
                    return Results.Problem("Could not save the task.");
                return Results.Ok(task);
            }
        });

        app.MapDelete("/api/tasks/{id:int}", (int id) =>
        {
            lock (Sync)
            {
                TrackedTask? task = _tasks.FirstOrDefault(item => item.Id == id);
                if (task is null)
                    return Results.NotFound();

                _tasks.Remove(task);
                if (!TrySave())
                    return Results.Problem("Could not save the task.");
                return Results.NoContent();
            }
        });

        app.MapDelete("/api/tasks/completed", () =>
        {
            lock (Sync)
            {
                int removed = _tasks.RemoveAll(task => task.IsCompleted);
                if (!TrySave())
                    return Results.Problem("Could not save the tasks.");
                return Results.Ok(new { removed });
            }
        });

        app.Run();
    }

    private static bool TryParsePriority(string? value, out TaskPriority priority)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            priority = TaskPriority.Medium;
            return true;
        }

        return Enum.TryParse(value.Trim(), ignoreCase: true, out priority) &&
               Enum.IsDefined(priority);
    }

    private static bool TryParseDueDate(string? value, out DateOnly? dueDate)
    {
        dueDate = null;
        if (string.IsNullOrWhiteSpace(value))
            return true;

        if (DateOnly.TryParseExact(value.Trim(), "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly parsed))
        {
            dueDate = parsed;
            return true;
        }

        return false;
    }

    private static bool TrySave()
    {
        try
        {
            TaskStorage.Save(_tasks, DataFilePath);
            return true;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Could not save tasks: {ex.Message}");
            return false;
        }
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
                    nextId++;
                task.Id = nextId++;
            }

            usedIds.Add(task.Id);
            task.Title = task.Title.Trim();
        }

        return tasks.Where(task => !string.IsNullOrWhiteSpace(task.Title)).ToList();
    }
}
