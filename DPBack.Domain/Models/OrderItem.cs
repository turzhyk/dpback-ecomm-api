using System.Text.Json;
using System.Text.Json.Nodes;
using DPBack.Domain.Enums;
using DPBack.Domain.Models.Products;

namespace DPBack.Domain.Models;


public class OrderItem
{
    public Guid Id { get; set; }
    public Guid OrderId { get; private set; }
    public Order Order { get; private set; } = null!;
    public int Quantity { get; set; }
    public OrderItemType Type { get; set; }
    public decimal PricePerUnit { get; set; }
    public JsonElement? Options { get; set; }
}