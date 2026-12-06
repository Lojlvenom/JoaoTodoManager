using JoaoTodoManager.DTOs;
using JoaoTodoManager.Models;
using JoaoTodoManager.Routes;
using JoaoTodoManager.UnitTests.Infrastructure;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace JoaoTodoManager.UnitTests.Routes;

public sealed class TodoItemRoutesTests : IDisposable
{
    private readonly SqliteInMemoryDatabase _database = new();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public void Dispose() => _database.Dispose();

    private async Task<TodoItem> SeedAsync(
        string title = "Tarefa",
        string? description = null,
        TodoItemStatus status = TodoItemStatus.Pending,
        DateTime? createdAt = null,
        Guid? id = null)
    {
        var item = new TodoItem
        {
            Id = id ?? Guid.CreateVersion7(),
            Title = title,
            Description = description,
            Status = status,
            CreatedAt = createdAt ?? DateTime.UtcNow
        };

        await using var db = _database.CreateContext();
        db.TodoItems.Add(item);
        await db.SaveChangesAsync(_ct);
        return item;
    }

    private async Task<TodoItem?> FindAsync(Guid id)
    {
        await using var db = _database.CreateContext();
        return await db.TodoItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, _ct);
    }

    [Fact]
    public async Task CreateTodoItem_PersistsItemAndReturnsCreated()
    {
        var before = DateTime.UtcNow;
        await using var db = _database.CreateContext();

        var result = await TodoItemRoutes.CreateTodoItem(
            new CreateTodoItemDto("  Estudar testes  ", "  xUnit v3  "), db, _ct);

        var created = Assert.IsType<Created<TodoItemDto>>(result);
        var dto = Assert.IsType<TodoItemDto>(created.Value);
        Assert.Equal("Estudar testes", dto.Title);
        Assert.Equal("xUnit v3", dto.Description);
        Assert.Equal(TodoItemStatus.Pending, dto.Status);
        Assert.InRange(dto.CreatedAt, before, DateTime.UtcNow);
        Assert.Equal($"/api/todos/{dto.Id}", created.Location);

        var persisted = await FindAsync(dto.Id);
        Assert.NotNull(persisted);
        Assert.Equal("Estudar testes", persisted.Title);
    }

    [Fact]
    public async Task ListTodoItems_WithoutPaginationParameters_ReturnsFirstPageWithTenItems()
    {
        for (var day = 1; day <= 12; day++)
            await SeedAsync($"Tarefa {day}", createdAt: new DateTime(2026, 1, day, 0, 0, 0, DateTimeKind.Utc));
        await using var db = _database.CreateContext();

        var result = await TodoItemRoutes.ListTodoItems(db, _ct);

        var response = Assert.IsType<Ok<PagedResponseDto<TodoItemDto>>>(result).Value!;
        Assert.Equal(10, response.Items.Count);
        Assert.Equal(1, response.Page);
        Assert.Equal(10, response.PageSize);
        Assert.Equal(12, response.TotalItems);
        Assert.Equal(2, response.TotalPages);
    }

    [Fact]
    public async Task ListTodoItems_ReturnsRequestedPage()
    {
        var january = await SeedAsync("Janeiro", createdAt: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var march = await SeedAsync("Março", createdAt: new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc));
        var february = await SeedAsync("Fevereiro", createdAt: new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));
        var may = await SeedAsync("Maio", createdAt: new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc));
        var april = await SeedAsync("Abril", createdAt: new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc));
        await using var db = _database.CreateContext();

        var result = await TodoItemRoutes.ListTodoItems(db, _ct, page: 2, pageSize: 2);

        var response = Assert.IsType<Ok<PagedResponseDto<TodoItemDto>>>(result).Value!;
        Assert.Equal([march.Id, february.Id], response.Items.Select(i => i.Id));
        Assert.Equal(5, response.TotalItems);
        Assert.Equal(3, response.TotalPages);
    }

    [Fact]
    public async Task ListTodoItems_WhenPageIsBeyondLast_ReturnsEmptyItems()
    {
        await SeedAsync("Primeira");
        await SeedAsync("Segunda");
        await using var db = _database.CreateContext();

        var result = await TodoItemRoutes.ListTodoItems(db, _ct, page: 5);

        var response = Assert.IsType<Ok<PagedResponseDto<TodoItemDto>>>(result).Value!;
        Assert.Empty(response.Items);
        Assert.Equal(2, response.TotalItems);
        Assert.Equal(1, response.TotalPages);
    }

    [Fact]
    public async Task ListTodoItems_WithSameCreatedAt_OrdersByIdDescending()
    {
        var createdAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var lowerId = await SeedAsync("Id menor", createdAt: createdAt, id: Guid.Parse("00000000-0000-0000-0000-000000000001"));
        var higherId = await SeedAsync("Id maior", createdAt: createdAt, id: Guid.Parse("00000000-0000-0000-0000-000000000002"));
        await using var db = _database.CreateContext();

        var result = await TodoItemRoutes.ListTodoItems(db, _ct);

        var response = Assert.IsType<Ok<PagedResponseDto<TodoItemDto>>>(result).Value!;
        Assert.Equal([higherId.Id, lowerId.Id], response.Items.Select(i => i.Id));
    }

    [Fact]
    public async Task UpdateTodoItem_UpdatesTitleAndDescriptionOnly()
    {
        var item = await SeedAsync("Antigo", "desc antiga", TodoItemStatus.InProgress);
        await using var db = _database.CreateContext();

        var result = await TodoItemRoutes.UpdateTodoItem(
            item.Id, new UpdateTodoItemDto("  Novo  ", "  nova desc  "), db, _ct);

        Assert.IsType<Ok<TodoItemDto>>(result);
        var persisted = (await FindAsync(item.Id))!;
        Assert.Equal("Novo", persisted.Title);
        Assert.Equal("nova desc", persisted.Description);
        Assert.Equal(TodoItemStatus.InProgress, persisted.Status);
        Assert.Equal(item.CreatedAt, persisted.CreatedAt);
    }

    [Fact]
    public async Task UpdateTodoItemStatus_UpdatesStatusOnly()
    {
        var item = await SeedAsync("Tarefa", "desc");
        await using var db = _database.CreateContext();

        var result = await TodoItemRoutes.UpdateTodoItemStatus(
            item.Id, new UpdateTodoItemStatusDto(TodoItemStatus.Completed), db, _ct);

        Assert.IsType<Ok<TodoItemDto>>(result);
        var persisted = (await FindAsync(item.Id))!;
        Assert.Equal(TodoItemStatus.Completed, persisted.Status);
        Assert.Equal("Tarefa", persisted.Title);
        Assert.Equal("desc", persisted.Description);
    }

    [Fact]
    public async Task DeleteTodoItem_RemovesOnlyThatItem()
    {
        var item = await SeedAsync();
        var other = await SeedAsync("Outra");
        await using var db = _database.CreateContext();

        var result = await TodoItemRoutes.DeleteTodoItem(item.Id, db, _ct);

        Assert.IsType<NoContent>(result);
        Assert.Null(await FindAsync(item.Id));
        Assert.NotNull(await FindAsync(other.Id));
    }
}
