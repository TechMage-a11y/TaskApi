using System.ComponentModel.DataAnnotations;

namespace TaskApi.Models;

public class TaskItem
{
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    [RegularExpression(@"(?s).*\S.*", ErrorMessage = "Title cannot consist only of whitespace.")]
    public string Title { get; set; } = string.Empty;

    public bool IsCompleted { get; set; }
    public string Description { get; set; } = string.Empty;

    [Range(1, 5)]
    public int Priority { get; set; } = 1;

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
