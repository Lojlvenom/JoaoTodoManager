using JoaoTodoManager.DTOs;
using JoaoTodoManager.Models;

namespace JoaoTodoManager.UnitTests.DTOs;

public class TodoItemDtoTests
{
    [Fact]
    public void FromEntity_MapsAllProperties()
    {
        var entity = new TodoItem
        {
            Id = Guid.NewGuid(),
            Title = "Comprar pão",
            Description = "Na padaria da esquina",
            CreatedAt = new DateTime(2026, 12, 1, 10, 30, 0, DateTimeKind.Utc),
            Status = TodoItemStatus.InProgress
        };

        var dto = TodoItemDto.FromEntity(entity);

        Assert.Equal(entity.Id, dto.Id);
        Assert.Equal(entity.Title, dto.Title);
        Assert.Equal(entity.Description, dto.Description);
        Assert.Equal(entity.CreatedAt, dto.CreatedAt);
        Assert.Equal(entity.Status, dto.Status);
    }
}
