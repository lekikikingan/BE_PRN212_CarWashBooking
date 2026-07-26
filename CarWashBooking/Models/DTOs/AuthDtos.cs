namespace CarWasendhBooking.Models.DTOs;

public class RegisterRequest { }

public class LoginRequest { }

public class ProfileResponse
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? LicensePlate { get; set; }
    public string Role { get; set; } = string.Empty;
    public int TotalPoints { get; set; }
}
