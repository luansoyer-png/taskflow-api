using TaskFlow.Api.Domain.Entities;
using TaskFlow.Api.Domain.Enums;
using TaskFlow.Api.DTOs.Tasks;
using TaskFlow.Api.Exceptions;
using TaskFlow.Api.Repositories;
using TaskFlow.Api.Services;

namespace TaskFlow.UnitTests.Services;

public class TaskServiceTests
{
    private sealed class FakeUserRepository : IUserRepository
    {
        private readonly Dictionary<Guid, User> _users = new();

        public void Seed(User user) => _users[user.Id] = user;

        public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(_users.TryGetValue(id, out var user) ? user : null);

        public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default) =>
            Task.FromResult(_users.Values.FirstOrDefault(u => u.Email == normalizedEmail));

        public Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<User>>(_users.Values.ToList());

        public Task AddAsync(User user, CancellationToken ct = default)
        {
            _users[user.Id] = user;
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeTaskRepository : ITaskRepository
    {
        private readonly List<TaskItem> _tasks = new();

        public Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(_tasks.FirstOrDefault(t => t.Id == id));

        public Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> GetPagedAsync(
            TaskItemStatus? status,
            Guid? userId,
            string? search,
            int page,
            int pageSize,
            CancellationToken ct = default)
        {
            IEnumerable<TaskItem> query = _tasks;
            if (status.HasValue) query = query.Where(t => t.Status == status.Value);
            if (userId.HasValue) query = query.Where(t => t.UserId == userId.Value);
            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(t => t.Title.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase));

            var list = query.OrderByDescending(t => t.CreatedAtUtc).ToList();
            var paged = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            return Task.FromResult<(IReadOnlyList<TaskItem>, int)>((paged, list.Count));
        }

        public Task AddAsync(TaskItem task, CancellationToken ct = default)
        {
            _tasks.Add(task);
            return Task.CompletedTask;
        }

        public void Update(TaskItem task) { }
        public void Remove(TaskItem task) => _tasks.Remove(task);
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    [Fact]
    public async Task CreateAsync_CreatesTaskWithPendingStatus_WhenUserExists()
    {
        var userRepo = new FakeUserRepository();
        var user = new User { Name = "Carlos", Email = "carlos@example.com" };
        userRepo.Seed(user);

        var taskRepo = new FakeTaskRepository();
        var service = new TaskService(taskRepo, userRepo);

        var created = await service.CreateAsync(new CreateTaskRequest
        {
            Title = "Implementar paginação",
            Description = "Adicionar suporte a page e pageSize",
            UserId = user.Id,
            DueDateUtc = DateTime.UtcNow.AddDays(3)
        });

        Assert.Equal("Implementar paginação", created.Title);
        Assert.Equal(TaskItemStatus.Pending, created.Status);
        Assert.Equal(user.Id, created.UserId);
        Assert.Equal("Carlos", created.UserName);
    }

    [Fact]
    public async Task CreateAsync_ThrowsNotFoundException_WhenUserDoesNotExist()
    {
        var service = new TaskService(new FakeTaskRepository(), new FakeUserRepository());

        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateAsync(new CreateTaskRequest
        {
            Title = "Tarefa órfã",
            UserId = Guid.NewGuid()
        }));
    }

    [Fact]
    public async Task CreateAsync_ThrowsDomainException_WhenDueDateIsInThePast()
    {
        var userRepo = new FakeUserRepository();
        var user = new User { Name = "Carlos", Email = "carlos@example.com" };
        userRepo.Seed(user);

        var service = new TaskService(new FakeTaskRepository(), userRepo);

        await Assert.ThrowsAsync<DomainException>(() => service.CreateAsync(new CreateTaskRequest
        {
            Title = "Tarefa atrasada",
            UserId = user.Id,
            DueDateUtc = DateTime.UtcNow.AddHours(-2)
        }));
    }

    [Fact]
    public async Task UpdateAsync_UpdatesFieldsAndStatus()
    {
        var userRepo = new FakeUserRepository();
        var user = new User { Name = "Maria", Email = "maria@example.com" };
        userRepo.Seed(user);

        var taskRepo = new FakeTaskRepository();
        var service = new TaskService(taskRepo, userRepo);

        var created = await service.CreateAsync(new CreateTaskRequest
        {
            Title = "Título inicial",
            UserId = user.Id
        });

        var updated = await service.UpdateAsync(created.Id, new UpdateTaskRequest
        {
            Title = "Título atualizado",
            Description = "Concluída com testes",
            Status = TaskItemStatus.Completed
        });

        Assert.Equal("Título atualizado", updated.Title);
        Assert.Equal(TaskItemStatus.Completed, updated.Status);
    }

    [Fact]
    public async Task DeleteAsync_RemovesTask_AndSubsequentGetThrowsNotFound()
    {
        var userRepo = new FakeUserRepository();
        var user = new User { Name = "Maria", Email = "maria@example.com" };
        userRepo.Seed(user);

        var service = new TaskService(new FakeTaskRepository(), userRepo);
        var created = await service.CreateAsync(new CreateTaskRequest { Title = "Temporária", UserId = user.Id });

        await service.DeleteAsync(created.Id);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetByIdAsync(created.Id));
    }

    [Fact]
    public async Task GetPagedAsync_CalculatesTotalPagesCorrectly()
    {
        var userRepo = new FakeUserRepository();
        var user = new User { Name = "Lucas", Email = "lucas@example.com" };
        userRepo.Seed(user);

        var service = new TaskService(new FakeTaskRepository(), userRepo);
        for (var i = 1; i <= 5; i++)
        {
            await service.CreateAsync(new CreateTaskRequest { Title = $"Tarefa {i}", UserId = user.Id });
        }

        var page1 = await service.GetPagedAsync(new TaskQueryParameters { Page = 1, PageSize = 2 });
        Assert.Equal(2, page1.Items.Count);
        Assert.Equal(5, page1.TotalCount);
        Assert.Equal(3, page1.TotalPages);
    }
}
