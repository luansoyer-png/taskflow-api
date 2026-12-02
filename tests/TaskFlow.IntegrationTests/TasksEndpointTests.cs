using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskFlow.Api.Domain.Enums;
using TaskFlow.Api.DTOs.Common;
using TaskFlow.Api.DTOs.Tasks;
using TaskFlow.Api.DTOs.Users;

namespace TaskFlow.IntegrationTests;

public class TasksEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public TasksEndpointTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<UserResponse> CreateUserAsync(string name, string email)
    {
        var response = await _client.PostAsJsonAsync("/api/users", new CreateUserRequest
        {
            Name = name,
            Email = email
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<UserResponse>(JsonOptions))!;
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsOk()
    {
        var response = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateUser_ReturnsConflict_WhenEmailIsDuplicated()
    {
        var email = $"dup-{Guid.NewGuid():N}@example.com";
        var first = await _client.PostAsJsonAsync("/api/users", new CreateUserRequest { Name = "User 1", Email = email });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await _client.PostAsJsonAsync("/api/users", new CreateUserRequest { Name = "User 2", Email = email });
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task TaskLifecycle_CreateFilterSearchPaginateUpdateAndDelete_WorksEndToEnd()
    {
        var user = await CreateUserAsync("Dev Junior", $"dev-{Guid.NewGuid():N}@example.com");

        // Create 3 tasks
        var t1Resp = await _client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest
        {
            Title = "Configurar PostgreSQL",
            Description = "Criar migrations iniciais",
            UserId = user.Id
        });
        Assert.Equal(HttpStatusCode.Created, t1Resp.StatusCode);
        var task1 = (await t1Resp.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions))!;

        var t2Resp = await _client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest
        {
            Title = "Criar testes de integração",
            UserId = user.Id
        });
        Assert.Equal(HttpStatusCode.Created, t2Resp.StatusCode);
        var task2 = (await t2Resp.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions))!;

        var t3Resp = await _client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest
        {
            Title = "Documentar endpoints no Swagger",
            UserId = user.Id
        });
        Assert.Equal(HttpStatusCode.Created, t3Resp.StatusCode);

        // Update task2 status to Completed
        var updateResp = await _client.PutAsJsonAsync($"/api/tasks/{task2.Id}", new UpdateTaskRequest
        {
            Title = "Criar testes de integração",
            Description = "Concluído com xUnit",
            Status = TaskItemStatus.Completed
        });
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
        var updated = (await updateResp.Content.ReadFromJsonAsync<TaskResponse>(JsonOptions))!;
        Assert.Equal(TaskItemStatus.Completed, updated.Status);

        // Filter by status=Completed & userId
        var completedPage = await _client.GetFromJsonAsync<PagedResult<TaskResponse>>(
            $"/api/tasks?userId={user.Id}&status=Completed", JsonOptions);
        Assert.NotNull(completedPage);
        Assert.Single(completedPage!.Items);
        Assert.Equal(task2.Id, completedPage.Items[0].Id);

        // Search by title (case-insensitive)
        var searchPage = await _client.GetFromJsonAsync<PagedResult<TaskResponse>>(
            $"/api/tasks?userId={user.Id}&search=postgresql", JsonOptions);
        Assert.NotNull(searchPage);
        Assert.Single(searchPage!.Items);
        Assert.Equal(task1.Id, searchPage.Items[0].Id);

        // Pagination
        var page1 = await _client.GetFromJsonAsync<PagedResult<TaskResponse>>(
            $"/api/tasks?userId={user.Id}&page=1&pageSize=2", JsonOptions);
        Assert.NotNull(page1);
        Assert.Equal(2, page1!.Items.Count);
        Assert.Equal(3, page1.TotalCount);
        Assert.Equal(2, page1.TotalPages);

        // Delete task1 and verify 404 afterwards
        var deleteResp = await _client.DeleteAsync($"/api/tasks/{task1.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResp.StatusCode);

        var getDeleted = await _client.GetAsync($"/api/tasks/{task1.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getDeleted.StatusCode);
    }

    [Fact]
    public async Task CreateTask_ReturnsBadRequest_WhenTitleIsTooShort()
    {
        var user = await CreateUserAsync("Validator", $"val-{Guid.NewGuid():N}@example.com");

        var response = await _client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest
        {
            Title = "ab",
            UserId = user.Id
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateTask_ReturnsNotFound_WhenUserDoesNotExist()
    {
        var response = await _client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest
        {
            Title = "Tarefa sem dono",
            UserId = Guid.NewGuid()
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
