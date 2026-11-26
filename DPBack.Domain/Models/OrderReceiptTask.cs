using DPBack.Domain.Enums;
using DPBack.Domain.Models;

namespace DPBack.Domain.Models;

public class OrderReceiptTask
{
    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Order Order { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public OrderReceiptStatus Status { get; private set; } = OrderReceiptStatus.Pending;

    public static OrderReceiptTask Create(Guid orderId, DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        OrderId = orderId,
        CreatedAt = now
    };

    public void ChangeStatus(OrderReceiptStatus newStatus)
    {
        if (Status == OrderReceiptStatus.Done || Status == newStatus)
            return;
        Status = newStatus;
    }
}