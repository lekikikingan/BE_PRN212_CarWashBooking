namespace CarWasendhBooking.Models.DTOs;

public class UpdateProfileRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? CurrentPassword { get; set; }
    public string? NewPassword { get; set; }
}

public class CreateBookingRequest
{
    public int PackageId { get; set; }
    public DateOnly AppointmentDate { get; set; }
    public int TimeSlotId { get; set; }
}

public class CreateBookingResponse
{
    public int BookingId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public DateOnly AppointmentDate { get; set; }
    public TimeOnly AppointmentTime { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class TimeSlotDto
{
    public int TimeSlotId { get; set; }
    public TimeOnly SlotTime { get; set; }
    public string Status { get; set; } = string.Empty; // "Available" | "Booked" | "Passed"
    public DateOnly AppointmentDate { get; set; }
}

public class BookingHistoryItemDto
{
    public int BookingId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public decimal PackagePrice { get; set; }
    public DateOnly AppointmentDate { get; set; }
    public TimeOnly AppointmentTime { get; set; }
    public string Status { get; set; } = string.Empty;
}

