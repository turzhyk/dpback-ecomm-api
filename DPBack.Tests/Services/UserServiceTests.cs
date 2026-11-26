using DPBack.Application.Abstractions;
using DPBack.Application.Contracts;
using DPBack.Application.Contracts.User.Request;
using DPBack.Application.Options;
using DPBack.Application.Services;
using DPBack.Domain.Enums;
using DPBack.Domain.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace DPBack.Tests.Services;

public class UserServiceTests
{
    private readonly Mock<IUsersRepository> _mockRepository;
    private readonly Mock<IPasswordHasher<User>> _mockHasher;
    private readonly IUserService _service;
    private readonly Mock<TimeProvider> _mockTime;
        public UserServiceTests()
    {
        _mockHasher = new Mock<IPasswordHasher<User>>();
        Mock<ITokenProvider> mockToken = new Mock<ITokenProvider>();
        _mockRepository = new Mock<IUsersRepository>();
        Mock<ILogger<UserService>> mockLogger = new Mock<ILogger<UserService>>();
        _mockTime = new Mock<TimeProvider>();
        var options = Options.Create(new JwtOptions()
        {
            Secret = "111",
            Audience = "1",
            Issuer = "2",
            RefreshTokenLifetimeInDays = 1,
            TokenLifetimeInMinutes = 10
        });
        _service = new UserService(_mockRepository.Object, _mockHasher.Object, mockToken.Object, mockLogger.Object,
            options, _mockTime.Object);
    }

    [Fact]
    public async Task GetById_ShouldReturnUser()
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = "test@test.com", Login = "test", Role = UserRole.User, CreatedAt = DateTime.Now,
            PasswordHash = ""
        };

        _mockRepository.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        var result = await _service.GetByIdAsync(id, CancellationToken.None);
        Assert.NotNull(result);
        Assert.Equal(id, result.Id);
    }

    [Fact]
    public async Task GetById_ShouldThrow_WhenUserNotFound()
    {
        var id = Guid.NewGuid();
        _mockRepository.Setup(x => x.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.GetByIdAsync(id, CancellationToken.None));
    }

    [Fact]
    public async Task GetByEmail_ShouldReturnUser()
    {
        var email = "test@mail.com";
        var user = User.Register("login", email, _mockTime.Object.GetUtcNow().UtcDateTime);

        _mockRepository.Setup(r => r.GetByEmailAsync(email, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        var result = await _service.GetByEmailAsync(email, CancellationToken.None);
        Assert.NotNull(result);
        Assert.Equal(email, result.Email);
    }

    [Fact]
    public async Task GetByEmail_ShouldThrow_WhenUserNotFound()
    {
        var email = "notfound@mail.com";

        _mockRepository
            .Setup(r => r.GetByEmailAsync(email, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _service.GetByEmailAsync(email, CancellationToken.None));
    }

    [Fact]
    public async Task CreateUser_ShouldReturnGuid()
    {
        var email = "user@mail.com";
        var password = "1111";
        var passwordHash = "";

        _mockHasher.Setup(x => x.HashPassword(It.IsAny<User>(), password)).Returns(passwordHash);
        var guid = Guid.NewGuid();
        _mockRepository.Setup(x => x.CreateAsync(
                It.Is<User>(u =>
                    u.Email == email &&
                    u.PasswordHash == passwordHash),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(guid);

        var result = await _service.CreateUserAsync(new UserCreateRequest { Email = email, Password = password },
            CancellationToken.None);
        Assert.NotEmpty(result.ToString());
    }

    // [Fact]
    // public async Task GetUserAddresses_ShouldReturnMappedAddresses()
    // {
    //     var id = Guid.NewGuid();
    //     List<UserAddress> addresses = new List<UserAddress>() { new UserAddress { Id = Guid.NewGuid() } };
    //
    //     _mockRepository.Setup(x => x.UserWithIdExistsAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(true);
    //     _mockRepository.Setup(x =>
    //         x.GetAddressesByUserIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(addresses);
    //
    //     var result = await _service.GetAddressesByUserIdAsync(id, CancellationToken.None);
    //     Assert.Equal(result[0].Id, addresses[0].Id);
    // }
    //
    // [Fact]
    // public async Task GetUserAddresses_ShouldReturnEmptyList_WhenNoAddressesFound()
    // {
    //     List<UserAddress> addresses = new List<UserAddress>();
    //     _mockRepository.Setup(x => x.UserWithIdExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
    //         .ReturnsAsync(true);
    //     _mockRepository.Setup(x => x.GetAddressesByUserIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
    //         .ReturnsAsync(addresses);
    //     var result = await _service.GetAddressesByUserIdAsync(Guid.NewGuid(), CancellationToken.None);
    //     Assert.Empty(result);
    // }
    //
    // [Fact]
    // public async Task GetUserAddresses_ShouldThrow_WhenNoUserFound()
    // {
    //     _mockRepository.Setup(x => 
    //             x.UserWithIdExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
    //         .ReturnsAsync(false);
    //
    //     await Assert.ThrowsAsync<KeyNotFoundException>(() =>
    //         _service.GetAddressesByUserIdAsync(Guid.NewGuid(), CancellationToken.None));
    // }
    //
    // [Fact]
    // public async Task AddUserAddress_ShouldReturnGuid()
    // {
    //     _mockRepository.Setup(x => 
    //             x.UserWithIdExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
    //         .ReturnsAsync(true);
    //     _mockRepository.Setup(x => 
    //             x.AddUserAddressAsync(It.IsAny<UserAddress>(), It.IsAny<CancellationToken>()));
    //     var dto = new CustomerAddressCreateRequest
    //     {
    //         Country = "Poland",
    //         City = "Poznan",
    //         Street = "Street",
    //         BuildingNumber = "1",
    //         ApartmentNumber = "1",
    //         PostalCode = "60-000",
    //         PhoneNumber = "123123123",
    //         Email = "test@mail.com",
    //         Options = ""
    //     };
    //     var result = await _service.AddUserAddressAsync(Guid.NewGuid(), dto, CancellationToken.None);
    //     Assert.NotEqual(Guid.Empty, result);
    // }
    // [Fact]
    // public async Task AddUserAddress_ShouldThrow_WhenNoUserFound()
    // {
    //     _mockRepository.Setup(x => 
    //             x.UserWithIdExistsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
    //         .ReturnsAsync(false);
    //
    //     await Assert.ThrowsAsync<KeyNotFoundException>(() =>
    //         _service.AddUserAddressAsync(Guid.NewGuid(), null, CancellationToken.None));
    // }
}