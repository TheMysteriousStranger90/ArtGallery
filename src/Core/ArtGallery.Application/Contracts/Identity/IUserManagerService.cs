using ArtGallery.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace ArtGallery.Application.Contracts.Identity;

public interface IUserManagerService
{
    UserManager<ApplicationUser> UserManager { get; }
    SignInManager<ApplicationUser> SignInManager { get; }
    RoleManager<AppRole> RoleManager { get; }

    Task<bool> CreateUserAsync(ApplicationUser user, string password);
    Task<bool> UserExistsAsync(string username);
    Task<ApplicationUser?> GetUserByUsernameAsync(string username);
    Task<ApplicationUser?> GetUserByIdAsync(string id);
    Task<IList<string>> GetUserRolesAsync(ApplicationUser user);
    Task<bool> CheckUserPasswordAsync(ApplicationUser user, string password);
    Task<bool> AddUserToRoleAsync(ApplicationUser user, string roleName);

    /// <summary>Lists all users for reading only (not tracked).</summary>
    Task<IReadOnlyList<ApplicationUser>> GetAllUsersAsync(CancellationToken cancellationToken);

    /// <summary>Loads the role names of several users in one query; a user without roles is missing.</summary>
    Task<IReadOnlyDictionary<string, IList<string>>> GetRolesByUserIdAsync(IReadOnlyCollection<string> userIds,
        CancellationToken cancellationToken);

    Task<bool> RoleExistsAsync(string roleName);
    Task UpdateLastActiveAsync(string userId);
}
