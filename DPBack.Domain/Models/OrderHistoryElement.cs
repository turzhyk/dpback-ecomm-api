using DPBack.Domain.Enums;

namespace DPBack.Domain.Models;

public class OrderHistoryElement
{
    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Order Order { get; private set; } = null!;
    public string? Message { get;private set; }
    public OrderStatus? Status { get;private set; }
    public DateTime ChangedAt { get;private set; }
    public Guid AuthorId{ get;private set; }

    // public OrderHistoryElement(string status, string authorLogin, DateTime date)
    // {
    //     Status = status;
    //     AuthorLogin = authorLogin;
    //     ChangedAt = date;
    // }
    public static OrderHistoryElement Create(Guid orderId, DateTime now, Guid authorId, OrderStatus? status, string? message) => new()
    {
        Id = Guid.NewGuid(),
        OrderId = orderId,
        ChangedAt = now,
        Status = status,
        Message = message
    };
}