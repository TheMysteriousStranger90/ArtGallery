using ArtGallery.Application.Contracts.Identity;
using ArtGallery.Domain.Entities;
using ArtGallery.Identity.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ArtGallery.Identity.Services;

public class UserManagerService : IUserManagerService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly RoleManager<AppRole> _roleManager;
    private readonly IServiceProvider _serviceProvider;

    public UserManagerService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        RoleManager<AppRole> roleManager,
        IServiceProvider serviceProvider)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _roleManager = roleManager;
        _serviceProvider = serviceProvider;
    }

    public UserManager<ApplicationUser> UserManager => _userManager;
    public SignInManager<ApplicationUser> SignInManager => _signInManager;
    public RoleManager<AppRole> RoleManager => _roleManager;

    public async Task<bool> CreateUserAsync(ApplicationUser user, string password)
    {
        var result = await _userManager.CreateAsync(user, password);
        return result.Succeeded;
    }

    public async Task<bool> UserExistsAsync(string username)
    {
        return await _userManager.FindByNameAsync(username) != null;
    }

    public async Task<ApplicationUser?> GetUserByUsernameAsync(string username)
    {
        return await _userManager.FindByNameAsync(username);
    }

    public async Task<ApplicationUser?> GetUserByIdAsync(string id)
    {
        return await UserManager.Users
            .Include(u => u.FavoritePaintings)
            .Include(u => u.FavoriteArtists)
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<IList<string>> GetUserRolesAsync(ApplicationUser user)
    {
        if (user == null)
        {
            throw new ArgumentNullException(nameof(user));
        }

        // First try direct database access through the DbContext
        // This bypasses any caching or other issues in the UserManager
        using (var scope = _serviceProvider.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ArtGalleryIdentityDbContext>();

            // Direct SQL approach through Entity Framework
            var userRoleIds = await dbContext.UserRoles
                .Where(ur => ur.UserId == user.Id)
                .Select(ur => ur.RoleId)
                .ToListAsync();

            if (userRoleIds.Any())
            {
                var roleNames = await dbContext.Roles
                    .Where(r => userRoleIds.Contains(r.Id))
                    .Select(r => r.Name!)
                    .ToListAsync();

                if (roleNames.Any())
                {
                    return roleNames;
                }
            }
        }

        // Fall back to standard approach
        return await _userManager.GetRolesAsync(user);
    }

    public async Task<bool> CheckUserPasswordAsync(ApplicationUser user, string password)
    {
        return await _userManager.CheckPasswordAsync(user, password);
    }

    public async Task<bool> AddUserToRoleAsync(ApplicationUser user, string roleName)
    {
        var result = await _userManager.AddToRoleAsync(user, roleName);
        return result.Succeeded;
    }

    public async Task<IReadOnlyList<ApplicationUser>> GetAllUsersAsync(CancellationToken cancellationToken)
    {
        // Favorites live in the application database: the handler counts them there.
        return await UserManager.Users.AsNoTracking().ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<string, IList<string>>> GetRolesByUserIdAsync(
        IReadOnlyCollection<string> userIds, CancellationToken cancellationToken)
    {
        // The request's own identity context, the one UserManager uses.
        var dbContext = _serviceProvider.GetRequiredService<ArtGalleryIdentityDbContext>();

        var rows = await dbContext.UserRoles
            .Where(ur => userIds.Contains(ur.UserId))
            .Join(dbContext.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, RoleName = r.Name! })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(row => row.UserId)
            .ToDictionary(group => group.Key, IList<string> (group) => group.Select(row => row.RoleName).ToList());
    }

    // In IdentityService
    public async Task<bool> RoleExistsAsync(string roleName)
    {
        return await _roleManager.RoleExistsAsync(roleName);
    }

    public async Task UpdateLastActiveAsync(string userId)
    {
        var user = await UserManager.FindByIdAsync(userId);
        if (user != null)
        {
            user.LastActive = DateTime.UtcNow;
            await UserManager.UpdateAsync(user);
        }
    }
}
