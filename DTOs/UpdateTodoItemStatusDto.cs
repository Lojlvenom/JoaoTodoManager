using System.ComponentModel.DataAnnotations;
using JoaoTodoManager.Models;

namespace JoaoTodoManager.DTOs;

public record UpdateTodoItemStatusDto(
    [Required(ErrorMessage = "Status is required.")]
    [EnumDataType(typeof(TodoItemStatus), ErrorMessage = "Status must be Pending, InProgress or Completed.")]
    TodoItemStatus? Status);