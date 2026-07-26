using CarWasendhBooking.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace CarWasendhBooking.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CarWashDbContext>();

        await SeedRolesAsync(db);
        await SeedTimeSlots(db);
        await SeedUsersAsync(db);
        await SeedPackagesAsync(db);
        await SeedBookingsAsync(db);
    }

    private static async Task SeedRolesAsync(CarWashDbContext db)
    {
        if (await db.Roles.AnyAsync()) return;

        db.Roles.AddRange(
            new Role { Name = "CUSTOMER" },
            new Role { Name = "ADMIN" }
        );
        await db.SaveChangesAsync();
    }

    private static async Task SeedTimeSlots(CarWashDbContext db)
    {
        if (await db.TimeSlots.AnyAsync()) return;

        var slots = Enumerable.Range(0, 24)
            .Select(i => new TimeSlot { SlotTime = new TimeOnly(8, 0).AddMinutes(i * 30) });

        db.TimeSlots.AddRange(slots);
        await db.SaveChangesAsync();
    }

    private static async Task SeedUsersAsync(CarWashDbContext db)
    {
        if (await db.Users.AnyAsync()) return;

        var adminRole = await db.Roles.FirstAsync(r => r.Name == "ADMIN");
        var customerRole = await db.Roles.FirstAsync(r => r.Name == "CUSTOMER");

        db.Users.AddRange(
            new User
            {
                FullName = "Administrator",
                Email = "admin@autowash.com",
                PasswordHash = HashPassword("Admin@123"),
                RoleId = adminRole.Id,
                CreatedAt = DateTime.UtcNow
            },
            new User
            {
                FullName = "Nguyễn Văn A",
                Email = "nguyen.van.a@gmail.com",
                PasswordHash = HashPassword("Customer@123"),
                Phone = "0901234567",
                LicensePlate = "51A-12345",
                RoleId = customerRole.Id,
                CreatedAt = DateTime.UtcNow
            },
            new User
            {
                FullName = "Trần Thị B",
                Email = "tran.thi.b@gmail.com",
                PasswordHash = HashPassword("Customer@123"),
                Phone = "0912345678",
                LicensePlate = "59B-67890",
                RoleId = customerRole.Id,
                CreatedAt = DateTime.UtcNow
            }
        );
        await db.SaveChangesAsync();
    }

    private static async Task SeedPackagesAsync(CarWashDbContext db)
    {
        if (await db.Packages.AnyAsync()) return;

        db.Packages.AddRange(
            new ServicePackage
            {
                Name = "Basic",
                Description = "Rửa xe cơ bản bên ngoài, sạch bụi bẩn thông thường.",
                Price = 50000,
                RewardPoints = 5,
                IsActive = true
            },
            new ServicePackage
            {
                Name = "Medium",
                Description = "Rửa xe toàn diện, bao gồm lau kính, vành bánh xe và hút bụi nội thất.",
                Price = 100000,
                RewardPoints = 12,
                IsActive = true
            },
            new ServicePackage
            {
                Name = "Premium",
                Description = "Rửa xe cao cấp, đánh bóng sơn, vệ sinh nội thất toàn bộ.",
                Price = 200000,
                RewardPoints = 25,
                IsActive = true
            }
        );
        await db.SaveChangesAsync();
    }

    private static async Task SeedBookingsAsync(CarWashDbContext db)
    {
        if (await db.Bookings.AnyAsync()) return;

        var customer = await db.Users.FirstAsync(u => u.Email == "nguyen.van.a@gmail.com");
        var basic    = await db.Packages.FirstAsync(p => p.Name == "Basic");
        var medium   = await db.Packages.FirstAsync(p => p.Name == "Medium");
        var premium  = await db.Packages.FirstAsync(p => p.Name == "Premium");
        var slot800  = await db.TimeSlots.FirstAsync(t => t.SlotTime == new TimeOnly(8, 0));
        var slot830  = await db.TimeSlots.FirstAsync(t => t.SlotTime == new TimeOnly(8, 30));
        var slot900  = await db.TimeSlots.FirstAsync(t => t.SlotTime == new TimeOnly(9, 0));
        var slot930  = await db.TimeSlots.FirstAsync(t => t.SlotTime == new TimeOnly(9, 30));

        var now = DateTime.UtcNow;

        db.Bookings.AddRange(
            new Booking
            {
                CustomerId = customer.Id, PackageId = basic.Id,
                AppointmentDate = new DateOnly(2026, 7, 20), TimeSlotId = slot800.Id,
                Status = BookingStatus.Completed,
                AmountPaid = 50000, PointsUsed = 0, PointsEarned = 5,
                CreatedAt = now, PaidAt = now, CompletedAt = now
            },
            new Booking
            {
                CustomerId = customer.Id, PackageId = medium.Id,
                AppointmentDate = new DateOnly(2026, 7, 22), TimeSlotId = slot830.Id,
                Status = BookingStatus.Paid,
                AmountPaid = 145001, PointsUsed = 5, PointsEarned = 15,
                CreatedAt = now, PaidAt = now
            },
            new Booking
            {
                CustomerId = customer.Id, PackageId = premium.Id,
                AppointmentDate = new DateOnly(2026, 7, 30), TimeSlotId = slot900.Id,
                Status = BookingStatus.PendingPayment,
                PointsUsed = 0, PointsEarned = 0,
                CreatedAt = now
            },
            new Booking
            {
                CustomerId = customer.Id, PackageId = basic.Id,
                AppointmentDate = new DateOnly(2026, 7, 18), TimeSlotId = slot930.Id,
                Status = BookingStatus.Cancelled,
                PointsUsed = 0, PointsEarned = 0,
                CreatedAt = now, CancelledAt = now
            }
        );

        await db.SaveChangesAsync();
    }

    private static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes).ToLower();
    }
}
