using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using System.Text;

namespace JabalClear.Services.Repositories.Interfaces
{
    public interface IIdentityService<TUser, TRole, TKey>
     where TUser : IdentityUser<TKey>
     where TRole : IdentityRole<TKey>
     where TKey : IEquatable<TKey>
    {
        // --- Users (lookup / lifecycle) ---
        int? GetCurrentUserId(ClaimsPrincipal principal);
        Task<TUser?> FindByIdAsync(TKey id);
        Task<TUser?> FindByEmailAsync(string email);
        Task<TUser?> FindByUserNameAsync(string userName);
        Task<List<TUser>> GetAllUsersAsync();
        Task<IList<TUser>> GetUsersInRoleAsync(string roleName);

        Task<IdentityResult> CreateAsync(TUser user, string password);
        Task<IdentityResult> UpdateAsync(TUser user);
        Task<IdentityResult> DeleteAsync(TUser user);

        Task<List<TUser>> GetUsersByIdsAsync(IEnumerable<TKey> ids);
        Task<List<TUser>> GetUsersByIdsInRoleAsync(IEnumerable<TKey> ids, string role);

        // --- Passwords ---
        Task<bool> CheckPasswordAsync(TUser user, string password);
        Task<IdentityResult> ChangePasswordAsync(TUser user, string currentPassword, string newPassword);
        Task<string> GeneratePasswordResetTokenAsync(TUser user);
        Task<IdentityResult> ResetPasswordAsync(TUser user, string resetToken, string newPassword);
        Task<IdentityResult> AddPasswordAsync(TUser user, string password);

        // --- Claims ---
        Task<IList<Claim>> GetClaimsAsync(TUser user);
        Task<IdentityResult> AddClaimsAsync(TUser user, IEnumerable<Claim> claims);
        Task<IdentityResult> RemoveClaimsAsync(TUser user, IEnumerable<Claim> claims);

        // --- Roles ---
        Task<bool> RoleExistsAsync(string roleName);
        Task<IdentityResult> CreateRoleAsync(string roleName);
        Task<IdentityResult> DeleteRoleAsync(string roleName);
        Task<IdentityResult> AddToRolesAsync(TUser user, IEnumerable<string> roles);
        Task<IdentityResult> RemoveFromRolesAsync(TUser user, IEnumerable<string> roles);
        Task<IList<string>> GetRolesAsync(TUser user);
        Task<bool> IsInRoleAsync(TUser user, string roleName);

        // --- Lockout / access fails ---
        Task<IdentityResult> LockAsync(TUser user, DateTimeOffset? until);
        Task<IdentityResult> UnlockAsync(TUser user);
        Task<int> GetAccessFailedCountAsync(TUser user);
        Task ResetAccessFailedCountAsync(TUser user);

        // --- Sign-in (cookies) ---
        Task<SignInResult> PasswordSignInAsync(string userNameOrEmail, string password, bool rememberMe, bool lockoutOnFailure = true);
        Task SignOutAsync();
    }
}
