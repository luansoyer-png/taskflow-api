using TaskFlow.Api.Domain.Entities;
using TaskFlow.Api.DTOs.Users;
using TaskFlow.Api.Exceptions;
using TaskFlow.Api.Repositories;
using TaskFlow.Api.Services;

namespace TaskFlow.UnitTests.Services;

public class UserServiceTests
{
    private sealed class InMemoryUserRepository : IUserRepository
    {
        private readonly List<User> _users = new();

        public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(_users.FirstOrDefault(u => u.Id == id));

        public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default) =>
            Task.FromResult(_users.FirstOrDefault(u => u.Email == normalizedEmail));

        public Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<User>>(_users.OrderBy(u => u.Name).ToList());

        public Task AddAsync(User user, CancellationToken ct = default)
        {
            _users.Add(user);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    [Fact]
    public async Task CreateAsync_NormalizesEmailAndCreatesUser()
    {
        var repo = new InMemoryUserRepository();
        var service = new UserService(repo);

        var result = await service.CreateAsync(new CreateUserRequest
        {
            Name = "  Ana Silva  ",
            Email = "  ANA@Example.COM  "
        });

        Assert.Equal("Ana Silva", result.Name);
        Assert.Equal("ana@example.com", result.Email);
        Assert.NotEqual(Guid.Empty, result.Id);
    }

    [Fact]
    public async Task CreateAsync_ThrowsConflictException_WhenEmailAlreadyExists()
    {
        var repo = new InMemoryUserRepository();
        var service = new UserService(repo);

        await service.CreateAsync(new CreateUserRequest { Name = "Ana", Email = "ana@example.com" });

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(new CreateUserRequest { Name = "Outra Ana", Email = "ANA@example.com" }));
    }

    [Fact]
    public async Task GetByIdAsync_ThrowsNotFoundException_WhenUserDoesNotExist()
    {
        var repo = new InMemoryUserRepository();
        var service = new UserService(repo);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetByIdAsync(Guid.NewGuid()));
    }
}
