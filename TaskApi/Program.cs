using TaskApi.Models;
using TaskApi.Repositories;
using TaskApi.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<ITaskRepository, JsonTaskRepository>();
builder.Services.ConfigureHttpJsonOptions(options =>
    JsonOptionsFactory.Configure(options.SerializerOptions));

var app = builder.Build();

app.MapGet("/", () => "Task API is running");

var taskGroup = app.MapGroup("/api/tasks");

taskGroup.MapGet("/", async (
    ITaskRepository repo,
    bool? isCompleted,
    int? minPriority,
    string? search,
    string? sortBy,
    string? sortDir,
    int? page,
    int? pageSize) =>
{
    var errors = new List<string>();

    if (minPriority is < 1 or > 5)
    {
        errors.Add("minPriority must be between 1 and 5.");
    }

    if (page is < 1)
    {
        errors.Add("page must be at least 1.");
    }

    if (pageSize is < 1 or > 100)
    {
        errors.Add("pageSize must be between 1 and 100.");
    }

    var normalizedSortBy = sortBy?.ToLowerInvariant();
    if (normalizedSortBy is not null && normalizedSortBy is not ("id" or "title" or "priority" or "createdat"))
    {
        errors.Add("sortBy must be id, title, priority, or createdAt.");
    }

    var normalizedSortDir = sortDir?.ToLowerInvariant();
    if (normalizedSortDir is not null && normalizedSortDir is not ("asc" or "desc"))
    {
        errors.Add("sortDir must be asc or desc.");
    }

    if (errors.Count > 0)
    {
        return Results.BadRequest(new { errors });
    }

    var allTasks = await repo.GetAllAsync();

    // File storage has no query engine, so filtering and sorting happen after reading the full file.
    // This loads all records into memory and becomes inefficient as the data set grows; a database can filter and page at the source.
    var filteredTasks = allTasks
        .Where(task => !isCompleted.HasValue || task.IsCompleted == isCompleted.Value)
        .Where(task => !minPriority.HasValue || task.Priority >= minPriority.Value)
        .Where(task => string.IsNullOrEmpty(search)
            || task.Title.Contains(search, StringComparison.OrdinalIgnoreCase)
            || (task.Description?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false))
        .ToList();

    IEnumerable<TaskItem> sortedTasks = filteredTasks;
    var descending = normalizedSortDir == "desc";
    switch (normalizedSortBy)
    {
        case "id":
            sortedTasks = descending ? filteredTasks.OrderByDescending(task => task.Id) : filteredTasks.OrderBy(task => task.Id);
            break;
        case "title":
            sortedTasks = descending
                ? filteredTasks.OrderByDescending(task => task.Title, StringComparer.OrdinalIgnoreCase)
                : filteredTasks.OrderBy(task => task.Title, StringComparer.OrdinalIgnoreCase);
            break;
        case "priority":
            sortedTasks = descending ? filteredTasks.OrderByDescending(task => task.Priority) : filteredTasks.OrderBy(task => task.Priority);
            break;
        case "createdat":
            sortedTasks = descending ? filteredTasks.OrderByDescending(task => task.CreatedAt) : filteredTasks.OrderBy(task => task.CreatedAt);
            break;
    }

    var sortedList = sortedTasks.ToList();
    if (!page.HasValue && !pageSize.HasValue)
    {
        return Results.Ok(sortedList);
    }

    var requestedPage = page ?? 1;
    var requestedPageSize = pageSize ?? 10;
    var totalCount = sortedList.Count;
    var totalPages = (int)Math.Ceiling(totalCount / (double)requestedPageSize);
    var skip = (int)Math.Min((long)(requestedPage - 1) * requestedPageSize, int.MaxValue);
    var items = sortedList.Skip(skip).Take(requestedPageSize).ToList();

    return Results.Ok(new
    {
        items,
        totalCount,
        page = requestedPage,
        pageSize = requestedPageSize,
        totalPages
    });
});

taskGroup.MapGet("/stats", async (ITaskRepository repo) =>
{
    var tasks = (await repo.GetAllAsync()).ToList();
    var stats = new TaskStats
    {
        TotalTasks = tasks.Count,
        CompletedTasks = tasks.Count(task => task.IsCompleted),
        IncompleteTasks = tasks.Count(task => !task.IsCompleted),
        AveragePriority = tasks.Count == 0 ? 0 : tasks.Average(task => task.Priority),
        TasksByPriority = Enumerable.Range(1, 5)
            .ToDictionary(priority => priority, priority => tasks.Count(task => task.Priority == priority))
    };

    return Results.Ok(stats);
});

taskGroup.MapGet("/{id:int}", async (int id, ITaskRepository repo) =>
{
    var task = await repo.GetByIdAsync(id);
    return task is not null ? Results.Ok(task) : Results.NotFound();
});

taskGroup.MapPost("/", async (TaskItem task, ITaskRepository repo) =>
{
    var errors = ValidateTask(task);
    if (errors.Length > 0)
    {
        return Results.BadRequest(new { errors });
    }

    var created = await repo.CreateAsync(task);
    return Results.Created($"/api/tasks/{created.Id}", created);
});

taskGroup.MapPut("/{id:int}", async (int id, TaskItem task, ITaskRepository repo) =>
{
    if (id != task.Id)
    {
        return Results.BadRequest(new { errors = new[] { "ID mismatch." } });
    }

    var errors = ValidateTask(task);
    if (errors.Length > 0)
    {
        return Results.BadRequest(new { errors });
    }

    var updated = await repo.UpdateAsync(task);
    return updated ? Results.NoContent() : Results.NotFound();
});

taskGroup.MapPatch("/{id:int}", async (int id, TaskPatchRequest patch, ITaskRepository repo) =>
{
    var errors = ValidatePatch(patch);
    if (errors.Length > 0)
    {
        return Results.BadRequest(new { errors });
    }

    var updated = await repo.PatchAsync(id, patch);
    return updated is not null ? Results.Ok(updated) : Results.NotFound();
});

taskGroup.MapDelete("/{id:int}", async (int id, ITaskRepository repo) =>
{
    var deleted = await repo.DeleteAsync(id);
    return deleted ? Results.NoContent() : Results.NotFound();
});

app.Run();

static string[] ValidatePatch(TaskPatchRequest patch)
{
    var errors = new List<string>();

    if (patch.Title is not null)
    {
        if (string.IsNullOrWhiteSpace(patch.Title))
        {
            errors.Add("Title cannot consist only of whitespace.");
        }

        if (patch.Title.Length > 200)
        {
            errors.Add("Title must not exceed 200 characters.");
        }
    }

    if (patch.Priority is < 1 or > 5)
    {
        errors.Add("Priority must be between 1 and 5.");
    }

    return errors.ToArray();
}

static string[] ValidateTask(TaskItem task)
{
    var errors = new List<string>();

    if (string.IsNullOrWhiteSpace(task.Title))
    {
        errors.Add("Title is required and cannot consist only of whitespace.");
    }

    if (task.Title is { Length: > 200 })
    {
        errors.Add("Title must not exceed 200 characters.");
    }

    if (task.Priority is < 1 or > 5)
    {
        errors.Add("Priority must be between 1 and 5.");
    }

    /*
    Alternative using the DataAnnotations on TaskItem:
    var results = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
    var context = new System.ComponentModel.DataAnnotations.ValidationContext(task);
    System.ComponentModel.DataAnnotations.Validator.TryValidateObject(
        task, context, results, validateAllProperties: true);
    return results.Select(result => result.ErrorMessage ?? "Invalid task.").ToArray();

    Manual checks are active because they handle whitespace-only titles explicitly and make it easy to
    return concise, consistent error messages. DataAnnotations centralize constraints on the model but
    need extra care for whitespace rules and formatting endpoint responses.
    */
    return errors.ToArray();
}
