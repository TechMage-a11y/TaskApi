using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TaskClient.Models;

namespace TaskClient.Services;

public interface ITaskApiClient
{
    Task<IReadOnlyList<TaskItem>> GetAllAsync(CancellationToken ct = default);
    Task<TaskItem> CreateAsync(TaskItem task, CancellationToken ct = default);
    Task<bool> UpdateAsync(TaskItem task, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}