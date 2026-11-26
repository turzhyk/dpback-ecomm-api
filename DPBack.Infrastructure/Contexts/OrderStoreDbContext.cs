using DPBack.Domain.Models;
using DPBack.Infrastructure.Entities.Products;
using Microsoft.EntityFrameworkCore;


namespace DPBack.Infrastructure.Contexts
{
    public class OrderStoreDbContext(DbContextOptions<OrderStoreDbContext> options) : DbContext(options)
    {
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<OrderHistoryElement> OrderStatusHistories { get; set; }

        public DbSet<DeliveryTypeEntity> DeliveryOptions { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<CustomerAddress> CustomerAddresses { get; set; }
        public DbSet<OrderReceiptTask> OrderReceiptTasks { get; set; }
        public DbSet<PaymentObject> Payments { get; set; }
        public DbSet<OrderDraft> OrderDrafts { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder
                .HasSequence<int>("OrderNumbers")
                .StartsAt(10001)
                .IncrementsBy(1);

            modelBuilder.Entity<Order>(b =>
            {
                b.Property(o => o.OrderNumber)
                    .HasDefaultValueSql("nextval('\"OrderNumbers\"')");
                b.HasOne(x => x.Draft).WithOne().HasForeignKey<Order>(x => x.DraftId);
                b.Property(p => p.RowVersion)
                    .IsRowVersion()
                    .HasColumnName("xmin");
            });


            modelBuilder
                .Entity<Customer>()
                .HasIndex(x => x.Phone)
                .IsUnique();
            modelBuilder.Entity<OrderItem>(builder =>
            {
                builder
                    .Property(x => x.Options)
                    .HasColumnType("jsonb");
                builder
                    .HasKey(x => x.Id);
                builder
                    .HasOne(x => x.Order)
                    .WithMany(o => o.Items)
                    .HasForeignKey(x => x.OrderId)
                    .IsRequired()
                    .OnDelete(DeleteBehavior.Cascade);
            });


            modelBuilder.Entity<OrderReceiptTask>(builder =>
            {
                builder
                    .HasKey(o => o.Id);
                builder
                    .HasOne(o => o.Order)
                    .WithMany()
                    .HasForeignKey(o => o.OrderId)
                    .IsRequired()
                    .OnDelete(DeleteBehavior.Cascade);
            });
            modelBuilder.Entity<OrderHistoryElement>(builder =>
            {
                builder
                    .HasKey(x => x.Id);
                builder
                    .HasOne(x => x.Order)
                    .WithMany(x => x.History)
                    .HasForeignKey(x => x.OrderId)
                    .IsRequired();
            });
            modelBuilder.Entity<CustomerAddress>(builder =>
            {
                builder
                    .HasKey(x => x.Id);
                builder.Property(x => x.Id)
                    .ValueGeneratedNever();

                builder
                    .HasOne(x => x.Customer)
                    .WithMany(x => x.Addresses)
                    .HasForeignKey(x => x.CustomerId)
                    .IsRequired()
                    .OnDelete(DeleteBehavior.Cascade);
            });
            modelBuilder.Entity<PaymentObject>(builder =>
            {
                builder
                    .HasKey(x => x.Id);
                // builder
                //     .HasOne(x => x.Order)
                //     .WithMany()
                //     .HasForeignKey(x => x.OrderId);
                // builder
                //     .HasOne(x => x.Customer)
                //     .WithMany()
                //     .HasForeignKey(x => x.CustomerId);
            });
            modelBuilder.Entity<OrderDraft>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasIndex(x =>
                    new
                    {
                        x.CustomerId, x.IdempotencyKey
                    }).IsUnique();
                b.HasOne(x => x.Customer)
                    .WithMany()
                    .HasForeignKey(x => x.CustomerId)
                    .IsRequired();
            });
        }
    }
}