using DPBack.Application.Contracts;
using DPBack.Application.Contracts.Customers;
using DPBack.Application.Contracts.Order.Response;
using DPBack.Application.Contracts.User.Response;
using DPBack.Domain.Enums;
using DPBack.Domain.Models;

namespace DPBack.Application.Abstractions
{
    public interface IOrdersService
    {
        Task<Guid> CreateDraftAsync(Guid userId, UserRole userRole, CreateOrderDraftRequest request,
            CancellationToken cToken);

        Task<CreateOrderResponse> CreateAsync(Guid userId, UserRole userRole, CreateOrderRequest createOrder,
            CancellationToken cToken);

        ValueTask<PagedResponse<OrderResponse>> GetFilteredAsync(OrdersFilteredRequestDto request,
            CancellationToken cToken);

        Task<OrderResponse> GetByIdAsync(Guid userId, Guid orderId, CancellationToken cToken);
        Task AssignToOperatorAsync(Guid orderId, Guid userId, CancellationToken cToken);
        Task SetPaymentStatusAsync(Guid orderId, OrderPaymentStatus status, CancellationToken cToken);
        Task<OrderPaymentStatus> GetPaymentStatusAsync(Guid orderId, CancellationToken cToken);

        Task ChangeStatusAsync(Guid orderId, string author, OrderStatus newStatus, CancellationToken cToken);

        IEnumerable<DeliveryOptionResponseDto> GetDeliveryOptionList();

        Task<CustomerResponseDto> CreateCustomerAsync(CustomerCreateRequest request, CancellationToken cToken);
        Task<CustomersResponseDto> GetAllCustomersAsync(CancellationToken cToken);
        Task<CustomerResponseDto?> GetCustomerByPhoneAsync(string phone, CancellationToken cToken);
        Task SuspendOrderAsync(Guid id, CancellationToken cToken);

        Task<List<CustomerAddressResponse>> GetAddressesByCustomerIdAsync(Guid id, CancellationToken cToken);

        Task<Guid> AddCustomerAddressAsync(Guid userId, UserRole role, CustomerAddressCreateRequest request,
            CancellationToken cToken);

        Task ModifyCustomerAddressAsync(Guid userId, UserRole role,Guid addressId, CustomerAddressModifyRequest request, CancellationToken cToken);
        Task DeleteCustomerAddress(Guid userId, CustomerAddressDeleteRequest request, CancellationToken cToken);
        Task<string?> GetPaymentLinkAsync(Guid orderId, CancellationToken cToken);
    }
}