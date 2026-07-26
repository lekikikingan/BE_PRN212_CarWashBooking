using CarWasendhBooking.Models.DTOs;

namespace CarWasendhBooking.Services;

/// <summary>
/// Xử lý đặt lịch rửa xe: xem slot khả dụng, tạo booking, xem lịch sử, hủy.
/// US-10 (Select Slot), US-11 (Confirm Booking), US-12 (History), US-13 (Cancel).
/// </summary>
public interface IBookingService
{
    /// US-10: Lấy 24 khung giờ của ngày, đánh dấu Available/Booked.
    Task<List<TimeSlotDto>> GetTimeSlotsAsync(DateOnly date);

    /// US-11: Tạo booking mới với status PENDING_PAYMENT.
    Task<CreateBookingResponse> CreateBookingAsync(int userId, CreateBookingRequest request);

    /// US-12: Xem lịch sử booking của customer hiện tại.
    Task<List<BookingHistoryItemDto>> GetBookingHistoryAsync(int userId);

    /**
     * // comment by Tài: Hủy lịch đặt xe.
     * @author Tài
     * @version 1.0
     */
    Task CancelBookingAsync(int userId, int bookingId);
}
