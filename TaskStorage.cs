using System.Text.Json;
using System.Text.Json.Serialization;

internal static class TaskStorage
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static List<TrackedTask> Load(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return [];
        }

        string json = File.ReadAllText(filePath);
        return JsonSerializer.Deserialize<List<TrackedTask>>(json, SerializerOptions)
            ?? throw new JsonException("The task file does not contain a task list.");
    }

    public static void Save(List<TrackedTask> tasks, string filePath)
    {
        string json = JsonSerializer.Serialize(tasks, SerializerOptions);
        string tempPath = $"{filePath}.{Guid.NewGuid():N}.tmp";

        try
        {
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, filePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }
}
