using DPBack.Application.Abstractions;
using DPBack.Application.Contracts;
using DPBack.Application.Contracts.Customers;
using DPBack.Application.Contracts.Order.Response;
using DPBack.Application.Contracts.User.Response;
using DPBack.Application.Exceptions;
using DPBack.Application.Extensions;
using DPBack.Application.Mappers;
using DPBack.Application.Mappers.User;
using DPBack.Domain.Enums;
using DPBack.Domain.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace DPBack.Application.Services
{
    public class OrdersService(
        IOrdersRepository ordersRepo,
        IPaymentObjectRepository paymentRepo,
        IPaymentService paymentService,
        IPriceCalcService priceCalcService,
        ILogger<OrdersService> logger,
        IMemoryCache cache,
        TimeProvider time)
        : IOrdersService

    {
        private const string OrdersCacheKey = "all_orders_cache";


        private async Task<PagedResponse<OrderResponse>> FetchAndCatchAllFilteredOrdersAsync(
            OrdersFilteredRequestDto request, CancellationToken cToken)
        {
            var skip = (request.PageNumber - 1) * request.PageSize;
            logger.LogInformation("Requesting {pageSize} orders for page nr. {pageNumber}",
                request.PageSize,
                request.PageNumber);
            var take = Math.Min(request.PageSize, 100);
            var orders = await ordersRepo.GetAll(cToken, skip, take, request.Status);

            var totalCount = await ordersRepo.Count(cToken);
            var totalPages = (int)Math.Ceiling(totalCount / (double)request.PageSize);
            var response = new PagedResponse<OrderResponse>
            {
                Items = orders.Select(o => o.ToDto()).ToList(),
                TotalItems = totalCount,
                PageIndex = request.PageNumber,
                PageSize = request.PageSize,
                TotalPages = totalPages
            };
            cache.Set(OrdersCacheKey, response, TimeSpan.FromMinutes(10));
            return response;
        }

        public ValueTask<PagedResponse<OrderResponse>> GetFilteredAsync(OrdersFilteredRequestDto request,
            CancellationToken cToken)
        {
            if (cache.TryGetValue(OrdersCacheKey, out PagedResponse<OrderResponse>? cachedOrders) &&
                cachedOrders is not null && cachedOrders.PageIndex == request.PageNumber &&
                cachedOrders.PageSize == request.PageSize)
            {
                return new ValueTask<PagedResponse<OrderResponse>>(cachedOrders);
            }
            else
                return new ValueTask<PagedResponse<OrderResponse>>(
                    FetchAndCatchAllFilteredOrdersAsync(request, cToken));
        }

        public async Task<Guid> CreateDraftAsync(Guid userId, UserRole userRole, CreateOrderDraftRequest request,
            CancellationToken cToken)
        {
            var customerId = Guid.Empty;
            if (userRole == UserRole.User)
            {
                var customer = await ordersRepo.GetCustomerByUserIdAsync(userId, cToken);
                if (customer is null)
                    throw new CustomerDoesNotExistException();
                customerId = customer.Id;
            }
            else
            {
                var customer = await ordersRepo.GetCustomerAsync(request.CustomerId, cToken);
                if (customer is null)
                    throw new CustomerDoesNotExistException();
                customerId = request.CustomerId;
            }


            var draft = OrderDraft.Create(request.IdempotencyKey, customerId);

            var result = await ordersRepo.AddDraftAsync(draft, cToken);
            return draft.Id;
        }

        public async Task<OrderResponse> GetByIdAsync(Guid userId, Guid orderId, CancellationToken cToken)
        {
            logger.LogInformation(
                "Getting order {orderId} for user {userId}",
                orderId,
                userId);
            var order = await ordersRepo.GetById(orderId, cToken);
            if (order == null)
                throw new KeyNotFoundException($"Order with id {orderId} not found");

            return order.ToDto();
        }

        public async Task<CreateOrderResponse> CreateAsync(Guid userId, UserRole userRole, CreateOrderRequest request,
            CancellationToken cToken)
        {
            cToken.ThrowIfCancellationRequested();
            var now = time.GetUtcNow().UtcDateTime;
            var draft = await ordersRepo.GetDraftByIdempotencyAsync(request.IdempotencyKey, cToken);
            if (draft is null)
                throw new AggregateException("Cannot create an order without draft");
            logger.LogInformation("Creating new order for user {userId}", userId);

            var customer = userRole == UserRole.User
                ? await ordersRepo.GetCustomerByUserIdAsync(userId, cToken)
                : await ordersRepo.GetCustomerAsync(request.CustomerId, cToken);
            if (customer is null)
                throw new CustomerDoesNotExistException($"customer does not exist");
            var items = request.Items.Select(i => new OrderItem
            {
                Id = Guid.NewGuid(),
                Quantity = i.Quantity,
                Type = i.Type,
                Options = i.Options,
            }).ToList();

            decimal totalPrice = 0;
            foreach (var i in items)
            {
                if (i.Quantity == 0)
                    throw new ArgumentException("Item quantity must be greater than 0");
                var unitPrice = priceCalcService.Calculate(i);
                i.PricePerUnit = unitPrice;
                totalPrice += unitPrice * i.Quantity;
            }

            if (totalPrice == 0)
                throw new InvalidOperationException("PRICE IS 0, CHECK CALCULATORS");

            var paymentStatus = request.Paid ? OrderPaymentStatus.Paid : OrderPaymentStatus.Waiting;
            var order = Order.Create(request.Desc, totalPrice, customer.Id, items, now, paymentStatus, draft.Id);

            try
            {
                await ordersRepo.AddAsync(order, cToken);
            }
            catch (OrderAlreadyExistsException e)
            {
                return new CreateOrderResponse(order.Id);
            }

            cache.Remove(OrdersCacheKey);
            logger.LogInformation("Order {orderId} created", order.Id);

            if (paymentStatus == OrderPaymentStatus.Paid)
                return new CreateOrderResponse(order.Id);

            var paymentUrl = await paymentService.CreatePaymentAsync(order.Id.ToString(), totalPrice, cToken);
            return new CreateOrderResponse(order.Id, paymentUrl);
        }

        public async Task ChangeStatusAsync(Guid orderId, string author, OrderStatus newStatus,
            CancellationToken cToken)
        {
            var order = await ordersRepo.GetById(orderId, cToken);
            if (order == null)
                throw new KeyNotFoundException($"Order with id {orderId} not found");
            logger.LogInformation("Changing {orderId} order status from {oldStatus} to {newStatus} by {author}",
                orderId, order.Status, newStatus, author);

            // if (order.AssignedTo != author)
            //     throw new StatusChangeNotAllowedException();

            throw new NotImplementedException();
        }

        public async Task<OrderPaymentStatus> GetPaymentStatusAsync(Guid orderId, CancellationToken cToken)
        {
            var order = await ordersRepo.GetById(orderId, cToken);
            if (order == null)
                throw new KeyNotFoundException($"Order with id {orderId} not found");
            return order.PaymentStatus;
        }

        public async Task SetPaymentStatusAsync(Guid orderId, OrderPaymentStatus status, CancellationToken cToken)
        {
            var order = await ordersRepo.GetById(orderId, cToken);
            if (order == null)
                throw new KeyNotFoundException($"Order with id {orderId} not found");
            var result = order.SetPaymentStatus(status);

            logger.LogInformation("Changing order {orderId} payment status from {oldStatus} to {newStatus}",
                orderId, order.PaymentStatus, status);
            await ordersRepo.SaveChangesAsync(cToken);
            cache.Remove(OrdersCacheKey);
        }

        public async Task AssignToOperatorAsync(Guid orderId, Guid userId, CancellationToken cToken)
        {
            var order = await ordersRepo.GetById(orderId, cToken);
            if (order == null)
                throw new KeyNotFoundException($"Order with id {orderId} not found");
            var now = time.GetUtcNow().UtcDateTime;
            var result = order.AssignToUser(userId, now);
            await ordersRepo.SaveChangesAsync(cToken);
        }

        public async Task<CustomerResponseDto> CreateCustomerAsync(CustomerCreateRequest request,
            CancellationToken cToken)
        {
            var customer = Customer.Create(request.Name, request.Phone, request.Email);


            var result = await ordersRepo.AddCustomerAsync(customer, cToken);
            logger.LogInformation("Created customer {customerId}", result);
            return new CustomerResponseDto(customer.Id, customer.Name, customer.Phone, customer.Email, null);
        }

        public async Task<CustomersResponseDto> GetAllCustomersAsync(CancellationToken cToken)
        {
            var customers = await ordersRepo.GetAllCustomersAsync(cToken);
            var result =
                new CustomersResponseDto(customers
                    .Select(x => new CustomerResponseDto(x.Id, x.Name, x.Phone, x.Email, null))
                    .ToList());
            return result;
        }

        public async Task<CustomerResponseDto?> GetCustomerByPhoneAsync(string phone, CancellationToken cToken)
        {
            var result = await ordersRepo.GetCustomerByPhoneAsync(phone, cToken);
            if (result is null)
                return null;
            var addresses = result.Addresses;
            // MAP THE ADDRESS!!!
            return new CustomerResponseDto(result.Id, result.Name, result.Phone, result.Email, null);
        }

        public IEnumerable<DeliveryOptionResponseDto> GetDeliveryOptionList()
        {
            //TEMP
            return
            [
                new DeliveryOptionResponseDto { Id = Guid.NewGuid(), Price = 10.99m, Title = "Paczkomat Inpost" },
                new DeliveryOptionResponseDto { Id = Guid.NewGuid(), Price = 15.99m, Title = "Kurier Inpost" }
            ];
        }

        public async Task SuspendOrderAsync(Guid id, CancellationToken cToken)
        {
            var order = await ordersRepo.GetById(id, cToken);
            if (order is null)
                throw new OrderDoesNotExistException(id);

            var result = order.Suspend();
            await ordersRepo.SaveChangesAsync(cToken);
        }


        public async Task<List<CustomerAddressResponse>> GetAddressesByCustomerIdAsync(Guid id,
            CancellationToken cToken)
        {
            var exists = await ordersRepo.CustomerExistsAsync(id, cToken);
            if (!exists)
                throw new KeyNotFoundException("user not found");

            var addresses = await ordersRepo.GetAddressesByCustomerIdAsync(id, cToken);

            return addresses.Select(a => a.ToDto()).ToList();
        }

        public async Task<Guid> AddCustomerAddressAsync(Guid userId, UserRole role, CustomerAddressCreateRequest request,
            CancellationToken cToken)
        {
            var customer = await ordersRepo.GetCustomerAsync(request.CustomerId, cToken);
            if (customer is null)
                throw new KeyNotFoundException("user not found");
            if (role == UserRole.User)
                if (customer.UserId != userId)
                    throw new KeyNotFoundException("user not found");

            var userAddress = customer.AddAddress(request.Country, request.City, request.Street,
                request.BuildingNumber, request.ApartmentNumber, request.PostalCode, request.PhoneNumber, request.Email,
                request.Options);
            await ordersRepo.SaveChangesAsync(cToken);
            return userAddress.Id;
        }

        public async Task DeleteCustomerAddress(Guid userId, CustomerAddressDeleteRequest request,
            CancellationToken cToken)
        {
            var customer = await ordersRepo.GetCustomerByUserIdAsync(userId, cToken);
            if (customer == null)
                throw new KeyNotFoundException("user not found");
            customer.DeleteAddress(request.AddressId);
            await ordersRepo.SaveChangesAsync(cToken);
        }

        public async Task ModifyCustomerAddressAsync(Guid userId, UserRole role, Guid addressId,
            CustomerAddressModifyRequest request,
            CancellationToken cToken)
        {
            Customer? targetCustomer = null;
            if ((role == UserRole.Manager || role == UserRole.Admin) && request.CustomerId is not null)
            {
                targetCustomer = await ordersRepo.GetCustomerAsync(request.CustomerId.Value, cToken);
            }
            else
            {
                targetCustomer = await ordersRepo.GetCustomerByUserIdAsync(userId, cToken);
            }

            if (targetCustomer is null)
                throw new KeyNotFoundException("customer or address not found");
            
            targetCustomer.ModifyAddress(addressId, request.Country, request.City, request.Street,
                request.BuildingNumber, request.ApartmentNumber, request.PostalCode, request.PhoneNumber, request.Email,
                request.Options);
            await ordersRepo.SaveChangesAsync(cToken);
        }

        public async Task<string?> GetPaymentLinkAsync(Guid orderId, CancellationToken cToken)
        {
            var payment = await paymentRepo.GetPaymentByOrderAsync(orderId, cToken);
            if (payment is null)
                throw new KeyNotFoundException($"payment/order {orderId} not found");
            return payment.PaymentLink;
        }
    }
}