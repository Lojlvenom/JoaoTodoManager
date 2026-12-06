namespace JoaoTodoManager.Routes;

using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using JoaoTodoManager.Data;
using JoaoTodoManager.DTOs;
using JoaoTodoManager.Models;

public static class TodoItemRoutes
{
    private const int DefaultPageSize = 10;
    private const int MaxPageSize = 50;

    public static void MapTodoItemRoutes(this WebApplication app)
    {
        var todos = app.MapGroup("/api/todos").WithTags("Todos");

        todos.MapPost("/", CreateTodoItem);
        todos.MapGet("/", ListTodoItems);
        todos.MapGet("/{id:guid}", GetTodoItemById);
        todos.MapPut("/{id:guid}", UpdateTodoItem);
        todos.MapPatch("/{id:guid}/status", UpdateTodoItemStatus);
        todos.MapDelete("/{id:guid}", DeleteTodoItem);
    }

    internal static async Task<IResult> CreateTodoItem(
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
    
    internal static async Task<IResult> ListTodoItems(
        AppDbContext db,
        CancellationToken cancellationToken,
        [Range(1, int.MaxValue, ErrorMessage = "Page must be greater than or equal to 1.")]
        int page = 1,
        [Range(1, MaxPageSize, ErrorMessage = "PageSize must be between 1 and 50.")]
        int pageSize = DefaultPageSize)
    {
        var totalItems = await db.TodoItems.CountAsync(cancellationToken);
        var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
        var skip = (long)(page - 1) * pageSize;

        List<TodoItemDto> todoItems = skip >= totalItems
            ? []
            : await db.TodoItems
                .AsNoTracking()
                .OrderByDescending(t => t.CreatedAt)
                .ThenByDescending(t => t.Id)
                .Skip((int)skip)
                .Take(pageSize)
                .Select(t => TodoItemDto.FromEntity(t))
                .ToListAsync(cancellationToken);

        return TypedResults.Ok(new PagedResponseDto<TodoItemDto>(todoItems, page, pageSize, totalItems, totalPages));
    }
    
    internal static async Task<IResult> GetTodoItemById(Guid id, AppDbContext db, CancellationToken cancellationToken)
    {
        var todoItem = await db.TodoItems
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        if (todoItem is null)
            return TypedResults.NotFound();

        return TypedResults.Ok(TodoItemDto.FromEntity(todoItem));
    }
    
    internal static async Task<IResult> UpdateTodoItem(
        Guid id,
        UpdateTodoItemDto dto,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var todoItem = await db.TodoItems.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        if (todoItem is null)
            return TypedResults.NotFound();

        todoItem.Title = dto.Title.Trim();
        todoItem.Description = dto.Description?.Trim();

        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(TodoItemDto.FromEntity(todoItem));
    }
    
    internal static async Task<IResult> UpdateTodoItemStatus(
        Guid id,
        UpdateTodoItemStatusDto dto,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var todoItem = await db.TodoItems.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        if (todoItem is null)
            return TypedResults.NotFound();

        todoItem.Status = dto.Status!.Value;

        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(TodoItemDto.FromEntity(todoItem));
    }
    
    internal static async Task<IResult> DeleteTodoItem(Guid id, AppDbContext db, CancellationToken cancellationToken)
    {
        var todoItem = await db.TodoItems.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        if (todoItem is null)
            return TypedResults.NotFound();

        db.TodoItems.Remove(todoItem);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.NoContent();
    }
}