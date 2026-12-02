using TaskFlow.Api.DTOs.Common;
using TaskFlow.Api.DTOs.Tasks;

namespace TaskFlow.Api.Services;

public interface ITaskService
{
    Task<TaskResponse> CreateAsync(CreateTaskRequest request, CancellationToken ct = default);
    Task<TaskResponse> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<PagedResult<TaskResponse>> GetPagedAsync(TaskQueryParameters query, CancellationToken ct = default);
    Task<TaskResponse> UpdateAsync(Guid id, UpdateTaskRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
