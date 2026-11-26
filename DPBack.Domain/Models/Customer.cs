namespace DPBack.Domain.Models;

public class Customer
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = "";
    public string Phone { get; private init; } = "";
    public string? Email { get; private set; }
    public List<CustomerAddress>? Addresses { get; private set; }
    public Guid? UserId { get; private set; }
    public string? Nip { get; private set; }
    public string? Regon { get; private set; }
    public string? CompanyName { get; private set; }

    public Customer()
    {
    }

    public static Customer Create(string name, string phone, string? email) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Phone = phone,
        Email = email
    };

    public CustomerAddress AddAddress(string? country, string? city, string? street,
        string? buildingNumber, string? apartmentNumber, string? postalCode, string? phoneNumber, string? email,
        string? options)
    {
        if (Addresses is null)
            Addresses = new List<CustomerAddress>();
        var newAddress = CustomerAddress.Create(Id, country, city, street, buildingNumber, apartmentNumber, postalCode,
            phoneNumber, email, options);
        Addresses.Add(newAddress);
        return newAddress;
    }

    public void DeleteAddress(Guid id)
    {
        if (Addresses is null)
            return;
        Addresses.RemoveAll(x => x.Id == id);
    }

    public void ModifyAddress(Guid id, string? country,
        string? city,
        string? street,
        string? buildingNumber,
        string? apartmentNumber,
        string? postalCode,
        string? phoneNumber,
        string? email,
        string? options)
    {
        if (Addresses is null)
            return;

        var address = Addresses.FirstOrDefault(x => x.Id == id);
        if (address is null)
            return;
        address.Country = country ?? address.Country;
        address.City = city ?? address.City;
        address.Street = street ?? address.Street;
        address.BuildingNumber = buildingNumber ?? address.BuildingNumber;
        address.ApartmentNumber = apartmentNumber ?? address.ApartmentNumber;
        address.PostalCode = postalCode ?? address.PostalCode;
        address.PhoneNumber = phoneNumber ?? address.PhoneNumber;
        address.Email = email ?? address.Email;
        address.Options = options ?? address.Options;
    }

    public bool Equals(Customer customer)
    {
        return customer.Phone == Phone;
    }

    public override bool Equals(object? obj)
    {
        if (obj is not Customer customer)
            return false;
        return Equals(customer);
    }

    public override int GetHashCode()
    {
        return Phone.GetHashCode();
    }
}