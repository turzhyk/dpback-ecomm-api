namespace DPBack.Domain.Models;

public class CustomerAddress
{
    public CustomerAddress(){}

    public static CustomerAddress Create(Guid customerId, string? country, string? city, string? street,
        string? buildingNumber, string? apartmentNumber, string? postalCode, string? phoneNumber, string? email,
        string? options) => new()
    {
        Id = Guid.NewGuid(),
        CustomerId = customerId,
        Country = country,
        City = city,
        Street = street,
        BuildingNumber = buildingNumber,
        ApartmentNumber = apartmentNumber,
        PostalCode = postalCode,
        PhoneNumber = phoneNumber,
        Email = email,
        Options = options
    };
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public Guid Id { get; set; }
    public string? Country { get; set; }
    public string? City { get; set; }
    public string? Street { get; set; }
    public string? BuildingNumber { get; set; }
    public string? ApartmentNumber { get; set; }
    public string? PostalCode { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? Options { get; set; }
    
}