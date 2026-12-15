using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using TaskClient.Models;

namespace TaskClient.Services;

public class TaskApiClient : ITaskApiClient
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public TaskApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<IReadOnlyList<TaskItem>> GetAllAsync(CancellationToken ct = default)
    {
        var tasks = await _http.GetFromJsonAsync<List<TaskItem>>("api/tasks", JsonOptions, ct);
        return tasks ?? [];
    }

    public async Task<TaskItem> CreateAsync(TaskItem task, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync("api/tasks", task, JsonOptions, ct);
        response.EnsureSuccessStatusCode();
        var created = await response.Content.ReadFromJsonAsync<TaskItem>(JsonOptions, ct);
        return created ?? throw new InvalidOperationException("Сервер не вернул созданную задачу.");
    }

    public async Task<bool> UpdateAsync(TaskItem task, CancellationToken ct = default)
    {
        var response = await _http.PutAsJsonAsync($"api/tasks/{task.Id}", task, JsonOptions, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return false;
        response.EnsureSuccessStatusCode();
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var response = await _http.DeleteAsync($"api/tasks/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return false;
        response.EnsureSuccessStatusCode();
        return true;
    }
}