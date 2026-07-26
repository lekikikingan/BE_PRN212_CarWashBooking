namespace CarWasendhBooking.Models.DTOs;

public class UpdateProfileRequest
{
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
    public string Status { get; set; } = string.Empty; // "Available" | "Booked"
}

public class BookingHistoryItemDto
{
    public int BookingId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public DateOnly AppointmentDate { get; set; }
    public TimeOnly AppointmentTime { get; set; }
    public string Status { get; set; } = string.Empty;
}

