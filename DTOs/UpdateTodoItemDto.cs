using System.ComponentModel.DataAnnotations;

namespace JoaoTodoManager.DTOs;

public record UpdateTodoItemDto(
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(100, ErrorMessage = "Title must have at most 100 characters.")]
    string Title,

    [StringLength(1000, ErrorMessage = "Description must have at most 1000 characters.")]
    string? Description);