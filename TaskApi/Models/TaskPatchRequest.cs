namespace TaskApi.Models;

public class TaskPatchRequest
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public bool? IsCompleted { get; set; }
    public int? Priority { get; set; }
}
