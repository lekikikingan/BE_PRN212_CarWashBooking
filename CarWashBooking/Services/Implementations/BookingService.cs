using CarWasendhBooking.Data;
using CarWasendhBooking.Models.DTOs;
using CarWasendhBooking.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CarWasendhBooking.Services;

public class BookingService : IBookingService
{
    private readonly CarWashDbContext _dbContext;

    public BookingService(CarWashDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// US-10: Lấy 24 khung giờ của ngày, đánh dấu Available/Booked.
    public async Task<List<TimeSlotDto>> GetTimeSlotsAsync(DateOnly date)
    {
        var allSlots = await _dbContext.TimeSlots
            .AsNoTracking()
            .OrderBy(t => t.SlotTime)
            .ToListAsync();

        var bookedSlotIds = await _dbContext.Bookings
            .AsNoTracking()
            .Where(b => b.AppointmentDate == date
                     && (b.Status == BookingStatus.PendingPayment
                      || b.Status == BookingStatus.Paid
                      || b.Status == BookingStatus.Completed))
            .Select(b => b.TimeSlotId)
            .ToListAsync();
        var bookedSlotIdSet = bookedSlotIds.ToHashSet();

        var today = DateOnly.FromDateTime(DateTime.Now);
        var nowTime = TimeOnly.FromDateTime(DateTime.Now);

        return allSlots.Select(t => new TimeSlotDto
        {
            TimeSlotId      = t.Id,
            SlotTime        = t.SlotTime,
            AppointmentDate = date,
            Status = bookedSlotIdSet.Contains(t.Id) ? "Booked"
                   : (date == today && t.SlotTime <= nowTime) ? "Passed"
                   : "Available"
        }).ToList();
    }

    /// US-11: Tạo booking mới với status PENDING_PAYMENT.
    public async Task<CreateBookingResponse> CreateBookingAsync(int userId, CreateBookingRequest request)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);

        if (request.AppointmentDate < today)
            throw new ArgumentException("You cannot book an appointment for a date in the past");

        var maxDate = today.AddDays(2);
        if (request.AppointmentDate > maxDate)
            throw new ArgumentException("Only bookings up to 2 days in advance are allowed");

        var package = await _dbContext.Packages.FindAsync(request.PackageId);
        if (package == null || !package.IsActive)
            throw new KeyNotFoundException("Package not found or not available");

        var timeSlot = await _dbContext.TimeSlots.FindAsync(request.TimeSlotId);
        if (timeSlot == null)
            throw new KeyNotFoundException("Time slot not found");

        if (request.AppointmentDate == today && timeSlot.SlotTime < TimeOnly.FromDateTime(DateTime.Now))
            throw new ArgumentException("You cannot book an appointment for a time in the past");

        var isBooked = await _dbContext.Bookings.AnyAsync(b =>
            b.AppointmentDate == request.AppointmentDate
            && b.TimeSlotId == request.TimeSlotId
            && (b.Status == BookingStatus.PendingPayment
             || b.Status == BookingStatus.Paid
             || b.Status == BookingStatus.Completed));

        if (isBooked)
            throw new InvalidOperationException("This time slot is already booked, please choose another time");

        var booking = new Booking
        {
            CustomerId      = userId,
            PackageId       = request.PackageId,
            AppointmentDate = request.AppointmentDate,
            TimeSlotId      = request.TimeSlotId,
            Status          = BookingStatus.PendingPayment,
            PointsUsed      = 0,
            PointsEarned    = 0,
            CreatedAt       = DateTime.UtcNow
        };

        _dbContext.Bookings.Add(booking);

        try
        {
            await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new InvalidOperationException("This time slot has just been booked by another customer, please choose again");
        }

        return new CreateBookingResponse
        {
            BookingId       = booking.Id,
            PackageName     = package.Name,
            AppointmentDate = booking.AppointmentDate,
            AppointmentTime = timeSlot.SlotTime,
            Status          = "PENDING_PAYMENT"
        };
    }

    /// US-12: Lấy danh sách booking của customer, sắp xếp theo appointment_date DESC rồi appointment_time DESC.
    public async Task<List<BookingHistoryItemDto>> GetBookingHistoryAsync(int userId)
    {
        return await _dbContext.Bookings
            .AsNoTracking()
            .Where(b => b.CustomerId == userId)
            .Include(b => b.Package)
            .Include(b => b.TimeSlot)
            .OrderByDescending(b => b.AppointmentDate)
                .ThenByDescending(b => b.TimeSlot.SlotTime)
            .Select(b => new BookingHistoryItemDto
            {
                BookingId = b.Id,
                PackageName = b.Package.Name,
                PackagePrice = b.Package.Price,
                AppointmentDate = b.AppointmentDate,
                AppointmentTime = b.TimeSlot.SlotTime,
                Status = b.Status == BookingStatus.PendingPayment ? "PENDING_PAYMENT"
                       : b.Status == BookingStatus.Paid           ? "PAID"
                       : b.Status == BookingStatus.Completed       ? "COMPLETED"
                                                                    : "CANCELLED"
            })
            .ToListAsync();
    }

    /**
     * // comment by Tài: Hủy lịch đặt xe.
     * @author Tài
     * @version 1.0
     */
    public async Task CancelBookingAsync(int userId, int bookingId)
    {
        var booking = await _dbContext.Bookings
            .FirstOrDefaultAsync(b => b.Id == bookingId);

        if (booking == null)
        {
            throw new KeyNotFoundException("Không tìm thấy booking.");
        }

        // Kiểm tra quyền sở hữu booking
        if (booking.CustomerId != userId)
        {
            throw new UnauthorizedAccessException("You do not have permission to cancel this booking");
        }

        // Kiểm tra trạng thái booking
        if (booking.Status != BookingStatus.PendingPayment && booking.Status != BookingStatus.Paid)
        {
            throw new InvalidOperationException("Chỉ có thể hủy booking đang chờ thanh toán hoặc đã thanh toán");
        }

        // Cập nhật trạng thái hủy
        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();
    }
}
