using ArtGallery.ClientApp.Constants;
using ArtGallery.ClientApp.Services.Interfaces;

namespace ArtGallery.ClientApp.Services;

public sealed class UsersService(IClient client) : IUsersService
{
    public Task<ICollection<UserDto>> GetAllUsersAsync() => client.UsersAllAsync(Const.DefaultApiVersion);

    public async Task<UserDetailDto?> GetUserByIdAsync(string id)
    {
        try
        {
            return await client.UsersGETAsync(id, Const.DefaultApiVersion);
        }
        catch (ApiException ex) when (ex.StatusCode == 404)
        {
            return null;
        }
    }

    public Task<UserProfileDto> GetCurrentUserAsync() => client.MeAsync(Const.DefaultApiVersion);

    public Task UpdateUserAsync(string id, UpdateUserRequest request) =>
        client.UsersPUTAsync(id, Const.DefaultApiVersion, request);

    public Task AssignRoleAsync(string id, string roleName) =>
        client.RolesPOSTAsync(id, Const.DefaultApiVersion, new AssignRoleRequest { RoleName = roleName });

    public Task RemoveRoleAsync(string id, string roleName) =>
        client.RolesDELETEAsync(id, roleName, Const.DefaultApiVersion);
}
