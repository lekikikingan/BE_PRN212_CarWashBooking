using CarWasendhBooking.Data;
using CarWasendhBooking.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace CarWasendhBooking.Services;

/// <summary>
/// Lớp triển khai nghiệp vụ quản lý khách hàng cho Admin.
/// US-19 (Customer List + Search/Filter), US-20 (Customer Detail).
/// </summary>
public class AdminCustomerService : IAdminCustomerService
{
    private readonly CarWashDbContext _dbContext;

    /// <summary>
    /// Khởi tạo AdminCustomerService với CarWashDbContext được Inject qua Constructor.
    /// </summary>
    /// <param name="dbContext">CarWashDbContext - NGUỒN: DI Container - DbContext kết nối CSDL.</param>
    public AdminCustomerService(CarWashDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task<List<CustomerListItemDto>> GetCustomersAsync(CustomerFilterDto? filter = null)
    {
        // BR-19 — Chỉ lấy user có role = CUSTOMER
        var query = _dbContext.Users
            .AsNoTracking()
            .Where(u => u.Role.Name == "CUSTOMER");

        if (filter != null)
        {
            // Tìm kiếm theo tên / email / số điện thoại (khớp một phần, không phân biệt hoa thường)
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var keyword = filter.Search.Trim().ToLower();
                query = query.Where(u =>
                    u.FullName.ToLower().Contains(keyword)
                    || u.Email.ToLower().Contains(keyword)
                    || (u.Phone != null && u.Phone.Contains(keyword)));
            }

            // Lọc theo trạng thái hoạt động (dựa trên có booking hay không)
            if (!string.IsNullOrWhiteSpace(filter.Status))
            {
                query = filter.Status.ToUpper() switch
                {
                    "ACTIVE"   => query.Where(u => u.Bookings.Any()),
                    "INACTIVE" => query.Where(u => !u.Bookings.Any()),
                    _          => query
                };
            }

            // Lọc theo ngày đăng ký (CreatedAt) — kết hợp AND
            if (filter.FromDate.HasValue)
            {
                var fromDateTime = filter.FromDate.Value.ToDateTime(TimeOnly.MinValue);
                query = query.Where(u => u.CreatedAt >= fromDateTime);
            }

            if (filter.ToDate.HasValue)
            {
                // Bao gồm trọn ngày ToDate → so sánh nhỏ hơn 00:00 của ngày kế tiếp
                var toExclusive = filter.ToDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
                query = query.Where(u => u.CreatedAt < toExclusive);
            }
        }

        // Sắp xếp mới nhất trước
        return await query
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new CustomerListItemDto
            {
                Id = u.Id,
                Email = u.Email,
                FullName = u.FullName,
                Phone = u.Phone,
                TotalPoints = u.TotalPoints,
                Status = u.Bookings.Any() ? "ACTIVE" : "INACTIVE",
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task<CustomerDetailDto?> GetCustomerDetailAsync(int customerId)
    {
        // BR-20 — Chỉ trả về nếu tồn tại và đúng role CUSTOMER, ngược lại null (Controller → 404)
        return await _dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == customerId && u.Role.Name == "CUSTOMER")
            .Select(u => new CustomerDetailDto
            {
                FullName = u.FullName,
                Phone = u.Phone,
                Email = u.Email,
                LicensePlate = u.LicensePlate,
                TotalPoints = u.TotalPoints
            })
            .FirstOrDefaultAsync();
    }

}
