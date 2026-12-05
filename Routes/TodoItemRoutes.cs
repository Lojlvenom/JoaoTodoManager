using JoaoTodoManager.Data;
using JoaoTodoManager.DTOs;
using JoaoTodoManager.Models;

namespace JoaoTodoManager.Routes;

public static class TodoItemRoutes
{
    public static void MapTodoItemRoutes(this WebApplication app)
    {
        var todos = app.MapGroup("/api/todos").WithTags("Todos");

        todos.MapPost("/", CreateTodoItem);
    }

    static async Task<IResult> CreateTodoItem(
        CreateTodoItemDto dto,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var todoItem = new TodoItem
        {
            Id = Guid.CreateVersion7(),
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim(),
            CreatedAt = DateTime.UtcNow,
            Status = TodoItemStatus.Pending
        };

        db.TodoItems.Add(todoItem);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Created($"/api/todos/{todoItem.Id}", TodoItemDto.FromEntity(todoItem));
    }
}