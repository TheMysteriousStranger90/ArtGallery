namespace ArtGallery.ClientApp.Services.Interfaces;

/// <summary>User administration. API failures reach the caller; only an unknown user becomes null.</summary>
public interface IUsersService
{
    Task<ICollection<UserDto>> GetAllUsersAsync();
    Task<UserDetailDto?> GetUserByIdAsync(string id);
    Task<UserProfileDto> GetCurrentUserAsync();
    Task UpdateUserAsync(string id, UpdateUserRequest request);
    Task AssignRoleAsync(string id, string roleName);
    Task RemoveRoleAsync(string id, string roleName);
}
