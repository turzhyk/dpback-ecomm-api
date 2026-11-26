using DPBack.Domain.Models;
using DPBack.Infrastructure.Contexts;
using DPBack.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;

namespace DPBack.Infrastructure.Seeder;

public class CustomerSeeder
{
    public static async Task SeedAsync(OrderStoreDbContext context)
    {
        if (!await context.Customers.AnyAsync(x => x.Phone == "066123456"))
        {
            var customer = Customer.Create("Weronika Nowak", "066123456", "w.nowak@gmail.com");
            context.Customers.Add(customer);
        }


        if (!await context.Customers.AnyAsync(x => x.Phone == "066222333"))
        {
            var customer = Customer.Create("paweł wojnielowicz", "066222333", "woj1@gmail.com");
            context.Customers.Add(customer);
        }
          
        await context.SaveChangesAsync();
    }
}