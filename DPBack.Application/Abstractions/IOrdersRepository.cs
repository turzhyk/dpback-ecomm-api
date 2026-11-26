using DPBack.Domain.Enums;
using DPBack.Domain.Models;

namespace DPBack.Application.Abstractions
{
    public interface IOrdersRepository
    {
        Task<Guid> AddAsync(Order order, CancellationToken cToken);
        Task<OrderDraftCreateResult> AddDraftAsync(OrderDraft draft, CancellationToken cToken);
        Task<OrderDraft?> GetDraftByIdempotencyAsync(Guid key, CancellationToken cToken);
        Task<Guid> DeleteAsync(Guid id, CancellationToken cToken);
        Task<List<Order>> GetAll(CancellationToken cToken, int skip, int take, List<OrderStatus>? correctStatuses = null);
        Task<int> Count(CancellationToken cToken);
        Task<Order?> GetById(Guid id, CancellationToken cToken);
        Task<OrderPaymentStatus?> GetPaymentStatus(Guid orderId, CancellationToken cToken);

        Task<Guid> AddCustomerAsync(Customer customer, CancellationToken cToken);
        Task<List<Customer>> GetAllCustomersAsync(CancellationToken cancellationToken);
        Task<Customer?> GetCustomerByPhoneAsync(string phone, CancellationToken cToken);
        Task<Customer?> GetCustomerAsync(Guid id, CancellationToken cToken);
        Task<Customer?> GetCustomerByUserIdAsync(Guid userId, CancellationToken cToken);
        Task<bool> CustomerByPhoneExistsAsync(string phone, CancellationToken cToken);
        Task<bool> CustomerExistsAsync(Guid id, CancellationToken cToken);
        
        Task<Guid> AddOrderReceiptTaskAsync(OrderReceiptTask orderReceiptTask, CancellationToken cToken);
        Task<OrderReceiptTask?> GetOrderReceiptTaskAsync(Guid orderReceiptId, CancellationToken cToken);
        Task<List<Guid>> GetOrderReceiptTasksWithStatusAsync(OrderReceiptStatus status, CancellationToken cToken);
        Task<List<CustomerAddress>> GetAddressesByCustomerIdAsync(Guid id, CancellationToken cToken);
        Task<CustomerAddress?> GetCustomerAddressByIdAsync(Guid id, CancellationToken cToken);
        Task SaveChangesAsync(CancellationToken cToken);
    }
    
}