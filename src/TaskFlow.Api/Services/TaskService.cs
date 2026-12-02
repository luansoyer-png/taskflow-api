using TaskFlow.Api.Domain.Entities;
using TaskFlow.Api.Domain.Enums;
using TaskFlow.Api.DTOs.Common;
using TaskFlow.Api.DTOs.Tasks;
using TaskFlow.Api.Exceptions;
using TaskFlow.Api.Repositories;

namespace TaskFlow.Api.Services;

public class TaskService : ITaskService
{
    private readonly ITaskRepository _taskRepository;
    private readonly IUserRepository _userRepository;

    public TaskService(ITaskRepository taskRepository, IUserRepository userRepository)
    {
        _taskRepository = taskRepository;
        _userRepository = userRepository;
    }

    public async Task<TaskResponse> CreateAsync(CreateTaskRequest request, CancellationToken ct = default)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId, ct)
            ?? throw new NotFoundException($"User with ID '{request.UserId}' was not found.");

        if (request.DueDateUtc.HasValue && request.DueDateUtc.Value < DateTime.UtcNow.AddMinutes(-1))
        {
            throw new DomainException("DueDateUtc cannot be in the past.");
        }

        var now = DateTime.UtcNow;
        var task = new TaskItem
        {
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Status = TaskItemStatus.Pending,
            DueDateUtc = request.DueDateUtc,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            UserId = user.Id
        };

        await _taskRepository.AddAsync(task, ct);
        await _taskRepository.SaveChangesAsync(ct);

        return MapToResponse(task, user.Name);
    }

    public async Task<TaskResponse> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var task = await _taskRepository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"Task with ID '{id}' was not found.");

        return MapToResponse(task, task.User?.Name);
    }

    public async Task<PagedResult<TaskResponse>> GetPagedAsync(TaskQueryParameters query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var (items, totalCount) = await _taskRepository.GetPagedAsync(
            query.Status,
            query.UserId,
            query.Search,
            page,
            pageSize,
            ct);

        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        var mapped = items.Select(t => MapToResponse(t, t.User?.Name)).ToList();

        return new PagedResult<TaskResponse>(mapped, page, pageSize, totalCount, totalPages);
    }

    public async Task<TaskResponse> UpdateAsync(Guid id, UpdateTaskRequest request, CancellationToken ct = default)
    {
        var task = await _taskRepository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"Task with ID '{id}' was not found.");

        task.Title = request.Title.Trim();
        task.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        task.Status = request.Status;
        task.DueDateUtc = request.DueDateUtc;
        task.UpdatedAtUtc = DateTime.UtcNow;

        _taskRepository.Update(task);
        await _taskRepository.SaveChangesAsync(ct);

        return MapToResponse(task, task.User?.Name);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var task = await _taskRepository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"Task with ID '{id}' was not found.");

        _taskRepository.Remove(task);
        await _taskRepository.SaveChangesAsync(ct);
    }

    private static TaskResponse MapToResponse(TaskItem task, string? userName) =>
        new(
            task.Id,
            task.Title,
            task.Description,
            task.Status,
            task.DueDateUtc,
            task.CreatedAtUtc,
            task.UpdatedAtUtc,
            task.UserId,
            userName);
}
