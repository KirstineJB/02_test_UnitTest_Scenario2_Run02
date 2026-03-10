using ConsoleApp.Models;
using ConsoleApp.Repositories;
using ConsoleApp.Services;
using Moq;

namespace ConsoleApp.Tests;

public class TodoServiceTests
{
    private readonly Mock<ITodoRepository> _repositoryMock;
    private readonly TodoService _sut;

    public TodoServiceTests()
    {
        _repositoryMock = new Mock<ITodoRepository>();
        _sut = new TodoService(_repositoryMock.Object);
    }

    // AC3 - Path P1: todo does not exist (random Guid)
    [Fact]
    public async Task CompleteTodoAsync_WhenTodoNotFound_ThrowsArgumentException()
    {
        var todoId = Guid.NewGuid();
        _repositoryMock
            .Setup(r => r.GetByIdAsync(todoId))
            .ReturnsAsync((TodoItem?)null);

        var act = () => _sut.CompleteTodoAsync(todoId);

        await Assert.ThrowsAsync<ArgumentException>(act);
    }

    // AC3 - Path P1: boundary — Guid.Empty yields same "not found" behaviour
    [Fact]
    public async Task CompleteTodoAsync_WhenTodoNotFound_WithEmptyGuid_ThrowsArgumentException()
    {
        _repositoryMock
            .Setup(r => r.GetByIdAsync(Guid.Empty))
            .ReturnsAsync((TodoItem?)null);

        var act = () => _sut.CompleteTodoAsync(Guid.Empty);

        await Assert.ThrowsAsync<ArgumentException>(act);
    }

    // AC1 - Path P3 (correct): todo is not yet completed → returns true
    [Fact]
    public async Task CompleteTodoAsync_WhenTodoIsNotCompleted_ReturnsTrue()
    {
        var todo = new TodoItem { Id = Guid.NewGuid(), IsCompleted = false };
        _repositoryMock.Setup(r => r.GetByIdAsync(todo.Id)).ReturnsAsync(todo);
        _repositoryMock.Setup(r => r.UpdateAsync(todo)).Returns(Task.CompletedTask);

        var result = await _sut.CompleteTodoAsync(todo.Id);

        Assert.True(result);
    }

    // AC1 - Path P3 (correct): todo is not yet completed → IsCompleted is set to true
    [Fact]
    public async Task CompleteTodoAsync_WhenTodoIsNotCompleted_SetsIsCompletedTrue()
    {
        var todo = new TodoItem { Id = Guid.NewGuid(), IsCompleted = false };
        _repositoryMock.Setup(r => r.GetByIdAsync(todo.Id)).ReturnsAsync(todo);
        _repositoryMock.Setup(r => r.UpdateAsync(todo)).Returns(Task.CompletedTask);

        await _sut.CompleteTodoAsync(todo.Id);

        Assert.True(todo.IsCompleted);
    }

    // AC1 - Path P3 (correct): todo is not yet completed → CompletedAt is recorded
    [Fact]
    public async Task CompleteTodoAsync_WhenTodoIsNotCompleted_SetsCompletedAtToUtcNow()
    {
        var todo = new TodoItem { Id = Guid.NewGuid(), IsCompleted = false };
        _repositoryMock.Setup(r => r.GetByIdAsync(todo.Id)).ReturnsAsync(todo);
        _repositoryMock.Setup(r => r.UpdateAsync(todo)).Returns(Task.CompletedTask);

        var before = DateTime.UtcNow;
        await _sut.CompleteTodoAsync(todo.Id);
        var after = DateTime.UtcNow;

        Assert.NotNull(todo.CompletedAt);
        Assert.InRange(todo.CompletedAt!.Value, before, after);
    }

    // AC1 - Path P3 (correct): todo is not yet completed → UpdateAsync is called once
    [Fact]
    public async Task CompleteTodoAsync_WhenTodoIsNotCompleted_CallsUpdateAsync()
    {
        var todo = new TodoItem { Id = Guid.NewGuid(), IsCompleted = false };
        _repositoryMock.Setup(r => r.GetByIdAsync(todo.Id)).ReturnsAsync(todo);
        _repositoryMock.Setup(r => r.UpdateAsync(todo)).Returns(Task.CompletedTask);

        await _sut.CompleteTodoAsync(todo.Id);

        _repositoryMock.Verify(r => r.UpdateAsync(todo), Times.Once);
    }

    // AC2 - Path P2 (correct): todo is already completed → returns false
    [Fact]
    public async Task CompleteTodoAsync_WhenTodoIsAlreadyCompleted_ReturnsFalse()
    {
        var todo = new TodoItem { Id = Guid.NewGuid(), IsCompleted = true, CompletedAt = DateTime.UtcNow.AddMinutes(-5) };
        _repositoryMock.Setup(r => r.GetByIdAsync(todo.Id)).ReturnsAsync(todo);

        var result = await _sut.CompleteTodoAsync(todo.Id);

        Assert.False(result);
    }

    // AC2 - Path P2 (correct): todo is already completed → UpdateAsync must not be called
    [Fact]
    public async Task CompleteTodoAsync_WhenTodoIsAlreadyCompleted_DoesNotCallUpdateAsync()
    {
        var todo = new TodoItem { Id = Guid.NewGuid(), IsCompleted = true, CompletedAt = DateTime.UtcNow.AddMinutes(-5) };
        _repositoryMock.Setup(r => r.GetByIdAsync(todo.Id)).ReturnsAsync(todo);

        await _sut.CompleteTodoAsync(todo.Id);

        _repositoryMock.Verify(r => r.UpdateAsync(It.IsAny<TodoItem>()), Times.Never);
    }
}
