using JoaoTodoManager.Models;

namespace JoaoTodoManager.DTOs;

public record TodoItemDto(
    Guid Id,
    string Title,
    string? Description,
    DateTime CreatedAt,
    TodoItemStatus Status)
{
    public static TodoItemDto FromEntity(TodoItem todoItem) =>
        new(todoItem.Id, todoItem.Title, todoItem.Description, todoItem.CreatedAt, todoItem.Status);
}