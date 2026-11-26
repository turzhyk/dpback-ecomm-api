using System.Text.Json;
using DPBack.Application.Abstractions;
using DPBack.Application.Exceptions;
using DPBack.Domain.Enums;
using DPBack.Domain.Models;
using DPBack.Infrastructure.Contexts;
using DPBack.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DPBack.Infrastructure.Repositories
{
    public class OrdersRepository(OrderStoreDbContext context, IProductConfigMapperResolver mapper)
        : IOrdersRepository, IPaymentObjectRepository

    {
        public async Task<Order?> GetById(Guid id, CancellationToken cToken)
        {
            var orderEntity =
                await context.Orders
                    .Include(o => o.Items)
                    .Include(o => o.History)
                    .Where(x => x.Id == id)
                    .FirstOrDefaultAsync(cToken);
            if (orderEntity == null)
                return null;
            return orderEntity;
        }

        public async Task<int> Count(CancellationToken cToken)
        {
            var count = await context.Orders
                .AsQueryable()
                .CountAsync(cToken);
            return count;
        }

        public async Task<List<Order>> GetAll(CancellationToken cToken, int skip = 0, int take = 20,
            List<OrderStatus>? correctStatuses = null)
        {
            var orderEntities =
                await context.Orders
                    .AsNoTracking()
                    .Where(x => correctStatuses == null || correctStatuses.Contains(x.Status))
                    .OrderBy(x => x.Id)
                    .Skip(skip)
                    .Take(take == 0 ? 10000 : take)
                    .Include(o => o.Items)
                    .Include(o => o.History)
                    .OrderByDescending(x => x.CreatedAt)
                    .ToListAsync(cToken);

            return orderEntities;
        }

        public async Task<OrderDraftCreateResult> AddDraftAsync(OrderDraft draft, CancellationToken cToken)
        {
            context.OrderDrafts.Add(draft);
            try
            {
                await context.SaveChangesAsync(cToken);
            }
            catch (DbUpdateException e) when (e.InnerException is PostgresException pgE &&
                                              pgE.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return OrderDraftCreateResult.Success;
            }

            return OrderDraftCreateResult.Success;
        }

        public async Task<OrderDraft?> GetDraftByIdempotencyAsync(Guid key, CancellationToken cToken)
        {
            var draft = await context.OrderDrafts.FirstOrDefaultAsync(x => x.IdempotencyKey == key,cToken);
            return draft;
        }

        public async Task<Guid> AddAsync(Order order, CancellationToken cToken)
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cToken);
            try
            {
                await context.Orders.AddAsync(order, cToken);
                await context.SaveChangesAsync(cToken);
                await transaction.CommitAsync(cToken);
                return order.Id;
            }
            catch (DbUpdateException e) when (e.InnerException is PostgresException pgE &&
                                              pgE.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                await transaction.RollbackAsync(cToken);
                throw new OrderAlreadyExistsException("", e);
            }
            catch
            {
                await transaction.RollbackAsync(cToken);
                throw;
            }
        }

        public async Task<OrderPaymentStatus?> GetPaymentStatus(Guid orderId, CancellationToken cToken)
        {
            var order = await context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == orderId, cToken);
            if (order == null)
                return null;
            return order.PaymentStatus;
        }
        

        public async Task<Guid> AddCustomerAsync(Customer customer, CancellationToken cToken)
        {
           
            var existingCustomer = await context.Customers.FirstOrDefaultAsync(x => x.Phone == customer.Phone, cToken);
            if (existingCustomer != null)
                return existingCustomer.Id;
            else
            {
                await context.Customers.AddAsync(customer, cToken);
                await context.SaveChangesAsync(cToken);
                return customer.Id;
            }
        }

        public async Task<Customer?> GetCustomerByUserIdAsync(Guid userId, CancellationToken cToken)
        {
            var entity = await context.Customers.FirstOrDefaultAsync(x => x.UserId == userId, cToken);
            if (entity is null)
                return null;
            return entity;
        }



        public async Task<Customer?> GetCustomerByPhoneAsync(string phone, CancellationToken cToken)
        {
            var entity = await context.Customers.FirstOrDefaultAsync(x => x.Phone == phone, cToken);
            if (entity is null)
                return null;
            return entity;
        }

        public async Task<List<Customer>> GetAllCustomersAsync(CancellationToken cToken)
        {
            var entities = await context.Customers.AsNoTracking().ToListAsync(cToken);
            return entities;
        }

        public async Task<Guid> DeleteAsync(Guid id, CancellationToken cToken)
        {
            await context.Orders
                .Where(o => o.Id == id)
                .ExecuteDeleteAsync(cToken);
            return id;
        }

        public async Task<bool> CustomerByPhoneExistsAsync(string phone, CancellationToken cToken)
        {
            return await context.Customers.AnyAsync(x => x.Phone == phone, cToken);
        }

        public async Task<Customer?> GetCustomerAsync(Guid id, CancellationToken cToken)
        {
            var entity =  await context.Customers.FirstOrDefaultAsync(x => x.Id == id, cToken);
            if (entity is null)
                return null;
            return entity;
        }
        public async Task<bool> CustomerExistsAsync(Guid id, CancellationToken cToken)
        {
            return await context.Customers.AnyAsync(x => x.Id == id, cToken);
        }
        
        public async Task<Guid> AddOrderReceiptTaskAsync(OrderReceiptTask task, CancellationToken cToken)
        {
            await context.OrderReceiptTasks.AddAsync(task, cToken);
            await context.SaveChangesAsync(cToken);
            return task.Id;
        }
        

        public async Task<OrderReceiptTask?> GetOrderReceiptTaskAsync(Guid orderReceiptId, CancellationToken cToken)
        {
            var entity = await context.OrderReceiptTasks
                .FirstOrDefaultAsync(x => x.Id == orderReceiptId, cToken);
            if (entity is null)
                return null;
            return entity;
        }
        public async Task<List<Guid>> GetOrderReceiptTasksWithStatusAsync(OrderReceiptStatus status,
            CancellationToken cToken)
        {
            var entities = await context.OrderReceiptTasks
                .Where(x => x.Status == status)
                .AsNoTracking()
                .ToListAsync(cToken);
            var result = entities.Select(x => x.Id).ToList();
            return result;
        }

        public async Task<List<CustomerAddress>> GetAddressesByCustomerIdAsync(Guid id, CancellationToken cToken)
        {
            var entities = await context.CustomerAddresses
                .Where(address => address.CustomerId == id)
                .ToListAsync(cToken);
            if (entities.Count == 0)
                return new List<CustomerAddress>();

            return entities;
        }
        public async Task<bool> CustomerAddressWithIdExists(Guid id, CancellationToken cToken)
        {
            return await context.CustomerAddresses.AnyAsync(x => x.Id == id, cToken);
        }

        public async Task<CustomerAddress?> GetCustomerAddressByIdAsync(Guid id, CancellationToken cToken)
        {
            var result = await context.CustomerAddresses
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id, cToken);
            return result;
        }

        public async Task SaveChangesAsync(CancellationToken cToken)
        {
            try
            {
                await context.SaveChangesAsync(cToken);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                foreach (var entry in ex.Entries)
                {
                    Console.WriteLine($"Entity: {entry.Metadata.Name}");
                    Console.WriteLine($"State: {entry.State}");
                }

                throw;
            }
        }

        public async Task<PaymentObject?> GetPaymentByOrderAsync(Guid orderId, CancellationToken cToken)
        {
            var result = await context.Payments
                .Where(x => x.OrderId == orderId)
                .FirstOrDefaultAsync(cToken);
            return result;
        }

        public async Task<PaymentObject?> GetPaymentByIdAsync(Guid id, CancellationToken cToken)
        {
            var result = await context.Payments
                .Where(x => x.Id == id)
                .FirstOrDefaultAsync(cToken);
            return result;
        }

        public async Task AddPaymentAsync(PaymentObject payment, CancellationToken cToken) =>
            await context.Payments.AddAsync(payment, cToken);


        public Task UpdateAsync(PaymentObject payment, CancellationToken cToken)
        {
            throw new NotImplementedException();
        }

        public async Task DeletePaymentAsync(Guid id, CancellationToken cToken)
        {
            await context.Payments
                .Where(x => x.Id == id)
                .ExecuteDeleteAsync(cToken);
        }
    }
}