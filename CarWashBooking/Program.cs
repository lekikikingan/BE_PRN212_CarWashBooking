using System.Security.Claims;
using CarWasendhBooking.Data;
using CarWasendhBooking.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Cấu hình Swagger API Explorer
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<CarWashDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Cookie-based session authentication (không dùng JWT)
// SessionId được lưu trong cookie, validate qua bảng Sessions trong DB
builder.Services.AddAuthentication("Cookies")
    .AddCookie("Cookies", options =>
    {
        options.LoginPath = "/api/auth/login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

builder.Services.AddAuthorization();

// Đăng ký service layer — team implement logic vào các class tương ứng trong Services/
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<IServicePackageService, ServicePackageService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IAdminCustomerService, AdminCustomerService>();
builder.Services.AddScoped<IAdminTransactionService, AdminTransactionService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // Bật Swagger & Swagger UI ở môi trường Development
    app.UseSwagger();
    app.UseSwaggerUI();

    await DbInitializer.SeedAsync(app.Services);
}

app.UseAuthentication();

// DEV ONLY: auto-auth mọi request khi chưa có session thật.
// Xóa block này khi BE implement xong Login.
if (app.Environment.IsDevelopment())
{
    app.Use(async (ctx, next) =>
    {
        if (ctx.User.Identity?.IsAuthenticated != true)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "2"), // Nguyễn Văn A (seed id=2)
                new Claim(ClaimTypes.Name, "Nguyễn Văn A"),
                new Claim(ClaimTypes.Email, "nguyen.van.a@gmail.com"),
                new Claim(ClaimTypes.Role, "CUSTOMER"),
                new Claim(ClaimTypes.Role, "Admin"), // khớp [Authorize(Roles="Admin")] của admin controllers
            };
            ctx.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "DevAuth"));
        }
        await next();
    });
}

app.UseAuthorization();

app.MapControllers();

app.Run();
