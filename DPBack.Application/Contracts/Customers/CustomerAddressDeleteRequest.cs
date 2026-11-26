namespace DPBack.Application.Contracts.Customers;

public record CustomerAddressDeleteRequest(Guid CustomerId, Guid AddressId);