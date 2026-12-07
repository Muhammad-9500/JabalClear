using JabalClear.Services.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;

namespace JabalClear.Services.Repositories.Services
{
    public sealed class IdentityService<TUser, TRole, TKey>
        : IIdentityService<TUser, TRole, TKey>
            where TUser : IdentityUser<TKey>
            where TRole : IdentityRole<TKey>, new()
            where TKey : IEquatable<TKey>
    {
        private readonly UserManager<TUser> _users;
        private readonly RoleManager<TRole> _roles;
        private readonly SignInManager<TUser> _signIn;

        public IdentityService(
            UserManager<TUser> users,
            RoleManager<TRole> roles,
            SignInManager<TUser> signIn)
        {
            _users = users;
            _roles = roles;
            _signIn = signIn;
        }

        // --------------- Users ----------------
        public int? GetCurrentUserId(ClaimsPrincipal principal)
        {
            var userIdClaim =
                principal.FindFirstValue(ClaimTypes.NameIdentifier) ??
                principal.FindFirstValue("sub");

            if (string.IsNullOrWhiteSpace(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
                return null;

            return userId;
        }
        public Task<TUser?> FindByIdAsync(TKey id) => _users.FindByIdAsync(id.ToString()!);
        public Task<TUser?> FindByEmailAsync(string email) => _users.FindByEmailAsync(email);
        public Task<TUser?> FindByUserNameAsync(string userName) => _users.FindByNameAsync(userName);

        public async Task<List<TUser>> GetAllUsersAsync()
        {
            return await _users.Users.AsNoTracking().ToListAsync();
        }
        public async Task<IList<TUser>> GetUsersInRoleAsync(string roleName) =>
            await _users.GetUsersInRoleAsync(roleName);

        public async Task<List<TUser>> GetUsersByIdsAsync(IEnumerable<TKey> ids)
        {
            var idList = ids.ToList();
            return await _users.Users
                .Where(u => idList.Contains(u.Id))
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<TUser>> GetUsersByIdsInRoleAsync(IEnumerable<TKey> ids, string role)
        {
            var usersInRole = await _users.GetUsersInRoleAsync(role);
            var idList = ids.ToList();
            return usersInRole
                .Where(u => idList.Contains(u.Id))
                .ToList();
        }

        public async Task<IdentityResult> CreateAsync(TUser user, string password)
        {
            // Sensible defaults (optional but handy)
            if (string.IsNullOrWhiteSpace(user.UserName) && !string.IsNullOrWhiteSpace(user.Email))
                user.UserName = user.Email;

            // If TKey is Guid, assign when empty
            var isDefaultId = EqualityComparer<TKey>.Default.Equals(user.Id, default!);
            if (isDefaultId && typeof(TKey) == typeof(Guid))
            {
                object newId = Guid.NewGuid();
                user.Id = (TKey)newId;
            }

            return await _users.CreateAsync(user, password);
        }

        public Task<IdentityResult> UpdateAsync(TUser user) => _users.UpdateAsync(user);
        public Task<IdentityResult> DeleteAsync(TUser user) => _users.DeleteAsync(user);

        // --------------- Passwords ----------------
        public Task<bool> CheckPasswordAsync(TUser user, string password) =>
            _users.CheckPasswordAsync(user, password);

        public Task<IdentityResult> ChangePasswordAsync(TUser user, string currentPassword, string newPassword) =>
            _users.ChangePasswordAsync(user, currentPassword, newPassword);

        public Task<string> GeneratePasswordResetTokenAsync(TUser user) =>
            _users.GeneratePasswordResetTokenAsync(user);

        public Task<IdentityResult> ResetPasswordAsync(TUser user, string resetToken, string newPassword) =>
            _users.ResetPasswordAsync(user, resetToken, newPassword);

        public Task<IdentityResult> AddPasswordAsync(TUser user, string password) =>
            _users.AddPasswordAsync(user, password);

        // --------------- Claims ----------------
        public Task<IList<Claim>> GetClaimsAsync(TUser user) => _users.GetClaimsAsync(user);

        public Task<IdentityResult> AddClaimsAsync(TUser user, IEnumerable<Claim> claims) =>
            _users.AddClaimsAsync(user, claims);

        public Task<IdentityResult> RemoveClaimsAsync(TUser user, IEnumerable<Claim> claims) =>
            _users.RemoveClaimsAsync(user, claims);

        // --------------- Roles ----------------
        public Task<bool> RoleExistsAsync(string roleName) => _roles.RoleExistsAsync(roleName);

        public async Task<IdentityResult> CreateRoleAsync(string roleName)
        {
            if (await _roles.RoleExistsAsync(roleName)) return IdentityResult.Success;
            return await _roles.CreateAsync(new TRole { Name = roleName });
        }

        public async Task<IdentityResult> DeleteRoleAsync(string roleName)
        {
            var role = await _roles.FindByNameAsync(roleName);
            if (role is null) return IdentityResult.Success;
            return await _roles.DeleteAsync(role);
        }

        public Task<IdentityResult> AddToRolesAsync(TUser user, IEnumerable<string> roles) =>
            _users.AddToRolesAsync(user, roles.Distinct(StringComparer.OrdinalIgnoreCase));

        public Task<IdentityResult> RemoveFromRolesAsync(TUser user, IEnumerable<string> roles) =>
            _users.RemoveFromRolesAsync(user, roles.Distinct(StringComparer.OrdinalIgnoreCase));

        public Task<IList<string>> GetRolesAsync(TUser user) => _users.GetRolesAsync(user);

        public Task<bool> IsInRoleAsync(TUser user, string roleName) => _users.IsInRoleAsync(user, roleName);

        // --------------- Lockout / access fails ----------------
        public async Task<IdentityResult> LockAsync(TUser user, DateTimeOffset? until)
        {
            var end = until ?? DateTimeOffset.UtcNow.AddYears(100); // "indefinite"
            var res = await _users.SetLockoutEndDateAsync(user, end);
            if (res.Succeeded)
                await _users.UpdateSecurityStampAsync(user); // invalidate sessions
            return res;
        }

        public async Task<IdentityResult> UnlockAsync(TUser user)
        {
            var res1 = await _users.SetLockoutEndDateAsync(user, null);
            if (!res1.Succeeded) return res1;
            await _users.ResetAccessFailedCountAsync(user);
            await _users.UpdateSecurityStampAsync(user);
            return IdentityResult.Success;
        }

        public Task<int> GetAccessFailedCountAsync(TUser user) =>
            _users.GetAccessFailedCountAsync(user);

        public Task ResetAccessFailedCountAsync(TUser user) =>
            _users.ResetAccessFailedCountAsync(user);

        // --------------- Sign-in (cookies) ----------------
        public async Task<SignInResult> PasswordSignInAsync(string userNameOrEmail, string password, bool rememberMe, bool lockoutOnFailure = true)
        {
            var user = await _users.FindByEmailAsync(userNameOrEmail)
                       ?? await _users.FindByNameAsync(userNameOrEmail);

            if (user is null) return SignInResult.Failed;

            return await _signIn.PasswordSignInAsync(user, password, rememberMe, lockoutOnFailure);
        }

        public Task SignOutAsync() => _signIn.SignOutAsync();
    }
}
