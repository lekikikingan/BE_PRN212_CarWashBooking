using CarWasendhBooking.Data;
using CarWasendhBooking.Models.DTOs;
using CarWasendhBooking.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarWasendhBooking.Services;

/// <summary>
/// Lớp triển khai nghiệp vụ quản lý giao dịch cho Admin.
/// US-21 (Transaction List), US-22 (Filter Transaction by Status/Date), US-23 (Mark Booking Completed).
/// </summary>
public class AdminTransactionService : IAdminTransactionService
{
    private readonly CarWashDbContext _dbContext;

    /// <summary>
    /// Khởi tạo AdminTransactionService với CarWashDbContext được Inject qua Constructor.
    /// </summary>
    /// <param name="dbContext">CarWashDbContext - NGUỒN: DI Container - DbContext kết nối CSDL.</param>
    public AdminTransactionService(CarWashDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task<List<TransactionItemDto>> GetTransactionsAsync(TransactionFilterDto? filter = null)
    {
        // BR-21 — Chỉ lấy booking đã thanh toán trở lên (PAID, COMPLETED)
        var query = _dbContext.Bookings
            .AsNoTracking()
            .Where(b => b.Status == BookingStatus.Paid || b.Status == BookingStatus.Completed);

        // BR-22 — Áp dụng bộ lọc (AND) nếu có
        if (filter != null)
        {
            // RULE 1 — Tìm kiếm theo tên / email / số điện thoại khách hàng
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var keyword = filter.Search.Trim().ToLower();
                query = query.Where(b =>
                    b.Customer.FullName.ToLower().Contains(keyword)
                    || b.Customer.Email.ToLower().Contains(keyword)
                    || (b.Customer.Phone != null && b.Customer.Phone.Contains(keyword)));
            }

            // RULE 2 — Lọc theo trạng thái
            if (filter.Status.HasValue)
            {
                query = query.Where(b => b.Status == filter.Status.Value);
            }

            // RULE 2 — Lọc theo ngày hẹn (today ưu tiên hơn month)
            if (filter.Today)
            {
                var todayDate = DateOnly.FromDateTime(DateTime.Today);
                query = query.Where(b => b.AppointmentDate == todayDate);
            }
            else if (filter.Month.HasValue)
            {
                var year = DateTime.Today.Year;
                query = query.Where(b => b.AppointmentDate.Month == filter.Month.Value
                                      && b.AppointmentDate.Year == year);
            }
        }

        return await query
            .OrderByDescending(b => b.PaidAt)
            .Select(b => new TransactionItemDto
            {
                BookingId = b.Id,
                CustomerName = b.Customer.FullName,
                PackageName = b.Package.Name,
                AmountPaid = b.AmountPaid,
                PointsUsed = b.PointsUsed,
                PointsEarned = b.PointsEarned,
                Status = b.Status.ToString().ToUpperInvariant(),
                PaidAt = b.PaidAt
            })
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task<TransactionDetailDto?> GetTransactionDetailAsync(int bookingId)
    {
        var booking = await _dbContext.Bookings
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.Package)
            .Include(b => b.TimeSlot)
            .FirstOrDefaultAsync(b => b.Id == bookingId);

        if (booking == null) return null;

        return new TransactionDetailDto
        {
            BookingId       = booking.Id,
            CustomerName    = booking.Customer.FullName,
            CustomerEmail   = booking.Customer.Email,
            CustomerPhone   = booking.Customer.Phone,
            PackageName     = booking.Package.Name,
            AppointmentDate = booking.AppointmentDate,
            AppointmentTime = booking.TimeSlot.SlotTime,
            Status          = booking.Status == BookingStatus.PendingPayment ? "PENDING_PAYMENT"
                            : booking.Status == BookingStatus.Paid           ? "PAID"
                            : booking.Status == BookingStatus.Completed       ? "COMPLETED"
                                                                              : "CANCELLED",
            AmountPaid      = booking.AmountPaid,
            PointsUsed      = booking.PointsUsed,
            PointsEarned    = booking.PointsEarned,
            CreatedAt       = booking.CreatedAt,
            PaidAt          = booking.PaidAt,
            CompletedAt     = booking.CompletedAt,
            CancelledAt     = booking.CancelledAt,
        };
    }

    /// <inheritdoc />
    public async Task<CompleteBookingResultDto?> CompleteBookingAsync(int bookingId)
    {
        var booking = await _dbContext.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId);

        // Không tồn tại → Controller trả 404
        if (booking == null)
        {
            return null;
        }

        // BR-23 EXCEPTION 1 — Chỉ cho phép hoàn thành booking đang ở trạng thái PAID
        if (booking.Status != BookingStatus.Paid)
        {
            throw new InvalidOperationException("Chỉ có thể xác nhận hoàn thành cho booking đã thanh toán");
        }

        // BR-23 RULE 1 — Chuyển sang COMPLETED và ghi thời điểm hoàn thành
        booking.Status = BookingStatus.Completed;
        booking.CompletedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        return new CompleteBookingResultDto
        {
            BookingId = booking.Id,
            Status = booking.Status.ToString().ToUpperInvariant(),
            CompletedAt = booking.CompletedAt
        };
    }
}
