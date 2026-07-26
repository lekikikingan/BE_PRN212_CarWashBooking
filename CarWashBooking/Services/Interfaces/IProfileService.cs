using CarWasendhBooking.Models.DTOs;

namespace CarWasendhBooking.Services;

public interface IProfileService
{
    Task<ProfileResponse> GetProfileAsync(int userId);
    Task<ProfileResponse> UpdateProfileAsync(int userId, UpdateProfileRequest request);
}
