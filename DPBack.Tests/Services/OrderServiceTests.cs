using System.Text.Json;
using DPBack.Application.Abstractions;
using DPBack.Application.Contracts;
using DPBack.Application.Exceptions;
using DPBack.Application.Mappers;
using DPBack.Application.Services;
using DPBack.Domain.Enums;
using DPBack.Domain.Enums.Products;
using DPBack.Domain.Models;
using DPBack.Domain.Models.Products;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace DPBack.Tests.Services;

public class OrderServiceTests
{
    private readonly Mock<IOrdersRepository> _mockRepository;
    private readonly Mock<IPaymentObjectRepository> _mockPaymentRepo;
    private readonly Mock<ILogger<OrdersService>> _mockLogger;
    private readonly Mock<IPaymentService> _mockPaymentService;
    private readonly Mock<IPriceCalcService> _mockCalculator;
    private readonly IOrdersService _service;
    private readonly Mock<IProductConfigMapperResolver> _mockMapper;
    private readonly Mock<IMemoryCache> _mockCache;
    private readonly Mock<TimeProvider> _mockTime;

    public OrderServiceTests()
    {
        _mockRepository = new Mock<IOrdersRepository>();
        _mockPaymentRepo = new Mock<IPaymentObjectRepository>();
        _mockLogger = new Mock<ILogger<OrdersService>>();
        _mockCalculator = new Mock<IPriceCalcService>();
        _mockPaymentService = new Mock<IPaymentService>();
        _mockMapper = new Mock<IProductConfigMapperResolver>();
        _mockCache = new Mock<IMemoryCache>();
        _mockTime = new Mock<TimeProvider>();
        _service = new OrdersService(_mockRepository.Object, _mockPaymentRepo.Object, _mockPaymentService.Object,
            _mockCalculator.Object,
            _mockLogger.Object, _mockCache.Object, _mockTime.Object);
    }

    [Fact]
    public async Task CreateOrder_ShouldReturnResponseDto()
    {
        var existingCustomer = Customer.Create("Andy", "111222333", null);
        var idempotency = Guid.NewGuid();
        var request = new CreateOrderRequest("Test order", new List<OrderItemRequest>()
        {
            new OrderItemRequest(1, OrderItemType.Test,
                new JsonElement(), null)
        }, idempotency, false, existingCustomer.Id);

        _mockRepository.Setup(x => x.GetCustomerByUserIdAsync(It.IsAny<Guid>(), CancellationToken.None))
            .ReturnsAsync(existingCustomer);
        _mockRepository.Setup(x => x.GetDraftByIdempotencyAsync(idempotency, CancellationToken.None))
            .ReturnsAsync(OrderDraft.Create(idempotency, existingCustomer.Id));

        _mockPaymentService.Setup(x =>
            x.CreatePaymentAsync(It.IsAny<string>(), It.IsAny<decimal>(), CancellationToken.None)).ReturnsAsync("link");
        _mockCalculator.Setup(x =>
            x.Calculate(It.IsAny<OrderItem>())).Returns(10m);
        var result = await _service.CreateAsync(Guid.NewGuid(), UserRole.User, request, CancellationToken.None);

        Assert.NotNull(result.PaymentUrl);
        Assert.NotEmpty(result.PaymentUrl);
        Assert.NotEqual(Guid.Empty, result.OrderId);
    }

    [Fact]
    public async Task CreateOrder_ShouldThrow_WhenItemQuantityIsZero()
    {
        var existingCustomer = Customer.Create("Andy", "111222333", null);
        _mockRepository.Setup(x => x.GetCustomerByUserIdAsync(It.IsAny<Guid>(), CancellationToken.None))
            .ReturnsAsync(existingCustomer);
        var idempotency = Guid.NewGuid();
        _mockRepository.Setup(x => x.GetDraftByIdempotencyAsync(idempotency, CancellationToken.None))
            .ReturnsAsync(OrderDraft.Create(idempotency, existingCustomer.Id));
        var request = new CreateOrderRequest("Test order", new List<OrderItemRequest>()
        {
            new OrderItemRequest(0, OrderItemType.Test,
                new JsonElement(), null)
        }, idempotency, true, existingCustomer.Id);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(Guid.NewGuid(), UserRole.User, request, CancellationToken.None));
    }

    [Fact]
    public async Task CreateOrder_ShouldReturn_CustomerDoesntExists()
    {
        var idempotency = Guid.NewGuid();
        var request = new CreateOrderRequest("Test order", new List<OrderItemRequest>()
        {
            new OrderItemRequest(1, OrderItemType.Test,
                new JsonElement(), null)
        }, idempotency, false, Guid.NewGuid());

        _mockCalculator.Setup(x =>
            x.Calculate(It.IsAny<OrderItemRequest>())).Returns(10m);
        _mockRepository.Setup(x => x.CustomerExistsAsync(It.IsAny<Guid>(), CancellationToken.None))
            .ReturnsAsync(false);

        _mockRepository.Setup(x => x.GetDraftByIdempotencyAsync(idempotency, CancellationToken.None))
            .ReturnsAsync(OrderDraft.Create(idempotency, Guid.NewGuid()));

        await Assert.ThrowsAsync<CustomerDoesNotExistException>(() =>
            _service.CreateAsync(Guid.NewGuid(), UserRole.Manager, request, CancellationToken.None));
    }

    [Fact]
    public async Task CreateOrderDraft_ShouldReturn_DraftId()
    {
        var userId = Guid.NewGuid();
        var idempotency = Guid.NewGuid();
        var customer = Customer.Create("Name", "111222333", null);
        _mockRepository.Setup(x => x.GetCustomerByUserIdAsync(userId, CancellationToken.None))
            .ReturnsAsync(customer);
        _mockRepository.Setup(x => x.AddDraftAsync(It.IsAny<OrderDraft>(), CancellationToken.None))
            .ReturnsAsync(It.IsAny<OrderDraftCreateResult>());
        var result = await _service.CreateDraftAsync(userId, UserRole.User,
            new CreateOrderDraftRequest(idempotency, customer.Id), CancellationToken.None);
        Assert.IsType<Guid>(result);
    }
}