namespace TaskApi.Models;

public class TaskStats
{
    public int TotalTasks { get; set; }
    public int CompletedTasks { get; set; }
    public int IncompleteTasks { get; set; }
    public double AveragePriority { get; set; }
    public Dictionary<int, int> TasksByPriority { get; set; } = new();
}
