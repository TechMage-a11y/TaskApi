using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using TaskApi.Models;

namespace TaskApi.Repositories;

public class JsonTaskRepository : ITaskRepository
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    public JsonTaskRepository(IWebHostEnvironment env)
    {
        _filePath = Path.Combine(env.ContentRootPath, "tasks.json");
    }

    public async Task<IEnumerable<TaskItem>> GetAllAsync()
    {
        return await ReadFromFileAsync();
    }

    public async Task<TaskItem?> GetByIdAsync(int id)
    {
        var tasks = await ReadFromFileAsync();
        return tasks.FirstOrDefault(t => t.Id == id);
    }

    public async Task<TaskItem> CreateAsync(TaskItem task)
    {
        var tasks = await ReadFromFileAsync();
        task.Id = tasks.Any() ? tasks.Max(t => t.Id) + 1 : 1;
        tasks.Add(task);
        await WriteToFileAsync(tasks);
        return task;
    }

    public async Task<bool> UpdateAsync(TaskItem task)
    {
        var tasks = await ReadFromFileAsync();
        var existing = tasks.FirstOrDefault(t => t.Id == task.Id);
        if (existing is null) return false;

        existing.Title = task.Title;
        existing.IsCompleted = task.IsCompleted;

        await WriteToFileAsync(tasks);
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var tasks = await ReadFromFileAsync();
        var taskToRemove = tasks.FirstOrDefault(t => t.Id == id);
        if (taskToRemove is null) return false;

        tasks.Remove(taskToRemove);
        await WriteToFileAsync(tasks);
        return true;
    }

    private async Task<List<TaskItem>> ReadFromFileAsync()
    {
        if (!File.Exists(_filePath))
        {
            return new List<TaskItem>();
        }

        await using var stream = File.OpenRead(_filePath);
        var tasks = await JsonSerializer.DeserializeAsync<List<TaskItem>>(stream, _jsonOptions);
        return tasks ?? new List<TaskItem>();
    }

    private async Task WriteToFileAsync(List<TaskItem> tasks)
    {
        await using var stream = File.Create(_filePath);
        await JsonSerializer.SerializeAsync(stream, tasks, _jsonOptions);
    }
}
