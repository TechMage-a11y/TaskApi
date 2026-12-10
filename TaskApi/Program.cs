using TaskApi.Models;
using TaskApi.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<ITaskRepository, JsonTaskRepository>();

var app = builder.Build();

app.MapGet("/", () => "Task API is running");

var taskGroup = app.MapGroup("/api/tasks");

taskGroup.MapGet("/", async (ITaskRepository repo) =>
{
    var tasks = await repo.GetAllAsync();
    return Results.Ok(tasks);
});

taskGroup.MapGet("/{id:int}", async (int id, ITaskRepository repo) =>
{
    var task = await repo.GetByIdAsync(id);
    return task is not null ? Results.Ok(task) : Results.NotFound();
});

taskGroup.MapPost("/", async (TaskItem task, ITaskRepository repo) =>
{
    var created = await repo.CreateAsync(task);
    return Results.Created($"/api/tasks/{created.Id}", created);
});

taskGroup.MapPut("/{id:int}", async (int id, TaskItem task, ITaskRepository repo) =>
{
    if (id != task.Id)
    {
        return Results.BadRequest("ID mismatch");
    }

    var updated = await repo.UpdateAsync(task);
    return updated ? Results.NoContent() : Results.NotFound();
});

taskGroup.MapDelete("/{id:int}", async (int id, ITaskRepository repo) =>
{
    var deleted = await repo.DeleteAsync(id);
    return deleted ? Results.NoContent() : Results.NotFound();
});

app.Run();
