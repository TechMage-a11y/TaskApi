using System.Text.Json;
using TaskApi.Models;
using TaskApi.Serialization;

namespace TaskApi.Repositories;

public class JsonTaskRepository : ITaskRepository
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _jsonOptions = JsonOptionsFactory.Create(writeIndented: true);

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
        var now = DateTimeOffset.UtcNow;
        task.Id = tasks.Any() ? tasks.Max(t => t.Id) + 1 : 1;
        task.CreatedAt = now;
        task.UpdatedAt = now;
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
        existing.Description = task.Description;
        existing.Priority = task.Priority;
        existing.UpdatedAt = DateTimeOffset.UtcNow;

        await WriteToFileAsync(tasks);
        return true;
    }

    public async Task<TaskItem?> PatchAsync(int id, TaskPatchRequest patch)
    {
        var tasks = await ReadFromFileAsync();
        var existing = tasks.FirstOrDefault(t => t.Id == id);
        if (existing is null) return null;

        if (patch.Title is not null) existing.Title = patch.Title;
        if (patch.Description is not null) existing.Description = patch.Description;
        if (patch.IsCompleted.HasValue) existing.IsCompleted = patch.IsCompleted.Value;
        if (patch.Priority.HasValue) existing.Priority = patch.Priority.Value;
        existing.UpdatedAt = DateTimeOffset.UtcNow;

        await WriteToFileAsync(tasks);
        return existing;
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
