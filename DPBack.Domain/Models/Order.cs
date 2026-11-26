using System;
using System.Collections.Generic;
using System.Runtime.InteropServices.JavaScript;
using System.Text;
using DPBack.Domain.Enums;

namespace DPBack.Domain.Models
{
    public class Order
    {
        public Guid Id { get; private set; }
        public int OrderNumber { get; private set; }
        public string? Description { get; private set; }

        public decimal TotalPrice { get; private set; }
        public Guid CustomerId { get; private set; }
        public Customer Customer { get; private set; } = null!;
        public Guid? AssignedTo { get; private set; }
        public Guid DraftId { get; private set; }
        public OrderDraft Draft { get; private set; } = null!;

        public bool IsSuspended { get; private set; }
        public OrderStatus Status { get; private set; } = OrderStatus.New;
        public OrderPaymentStatus PaymentStatus { get; private set; }

        public DateTime CreatedAt { get; private set; }
        public List<OrderItem> Items { get; private set; }

        public List<OrderHistoryElement> History { get; private set; } = new();
        
        public uint  RowVersion { get; set; }
        private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
        {
            { OrderStatus.New, [OrderStatus.InProgress, OrderStatus.Cancelled] },
            {
                OrderStatus.InProgress, [OrderStatus.Produced, OrderStatus.InProgress]
            },
            {
                OrderStatus.Produced, [OrderStatus.Packing, OrderStatus.ReadyForShipping]
            },
            {
                OrderStatus.Packing, [OrderStatus.ReadyForShipping]
            },
            { OrderStatus.ReadyForShipping, [OrderStatus.InDelivery] },
            { OrderStatus.InDelivery, [OrderStatus.Done] },
            { OrderStatus.Done, [] }
        };

        public static Order Create(
            string? description,
            decimal price,
            Guid customerId,
            List<OrderItem> items,
            DateTime now,
            OrderPaymentStatus paymentStatus,
            Guid draftId)
        {
            return new()
            {
                Id = Guid.NewGuid(),
                CustomerId = customerId,
                Description = description,
                Items = items,
                CreatedAt = now,
                DraftId = draftId,
                PaymentStatus = paymentStatus,
            };
        }

        public OrderAssignResult AssignToUser(Guid userId, DateTime now)
        {
            if (AssignedTo == userId)
                return OrderAssignResult.AlreadyAssigned;
            AssignedTo = userId;
            if (Status == OrderStatus.New)
            {
                SetStatus(OrderStatus.InProgress, userId, now);
            }

            return OrderAssignResult.Success;
        }
        public bool SetStatus(OrderStatus newStatus, Guid authorId, DateTime now)
        {
            if (AllowedTransitions[Status].Contains(newStatus))
            {
                Status = newStatus;
                History.Add(OrderHistoryElement.Create(Id, now, authorId, newStatus, ""));
                return true;
            }

            return false;
        }

        public SetPaymentStatusResult SetPaymentStatus(OrderPaymentStatus newStatus)
        {
            if (PaymentStatus == newStatus)
                return SetPaymentStatusResult.SameStatus;
            PaymentStatus = newStatus;
            return SetPaymentStatusResult.Success;
        }

        public SuspendResult Suspend()
        {
            if (Status == OrderStatus.Done)
                return SuspendResult.NotAllowed;
            IsSuspended = true;
            return SuspendResult.Success;
        }
    }
    
}