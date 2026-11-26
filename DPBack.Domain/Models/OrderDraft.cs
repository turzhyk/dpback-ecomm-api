namespace DPBack.Domain.Models;

public class OrderDraft
{
    public Guid Id { get;  private set; }
    public Guid? OrderId { get;  private set; }
    public Guid IdempotencyKey { get; private set; }
    public Guid CustomerId { get;  private set; }
    public Customer Customer { get; private set; } = null!;
    public bool IsUsed { get;  private set; } = false;

    public static OrderDraft Create(Guid idempotency, Guid customerId) => new()
    {
        Id = Guid.NewGuid(),
        IdempotencyKey = idempotency,
        CustomerId = customerId
    };
}