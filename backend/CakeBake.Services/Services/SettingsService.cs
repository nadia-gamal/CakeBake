using CakeBake.Common;
using CakeBake.Data;
using CakeBake.Interfaces;
using CakeBake.Models;
using CakeBake.ViewModels.Settings;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CakeBake.Services
{
    public class SettingsService : ISettingsService
    {
        private readonly ApplicationDbContext _context;
        private readonly ICloudinaryService _cloudinaryService;
        private readonly UserManager<ApplicationUser> _userManager;

        public SettingsService(
    ApplicationDbContext context,
    ICloudinaryService cloudinaryService,
    UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _cloudinaryService = cloudinaryService;
            _userManager = userManager;
        }
        public async Task<ProfileViewModel?> GetProfileAsync(string userId)
        {
            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                return null;

            return new ProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email!,
                
                CurrentImage = user.ImageUrl
            };
        }

        public async Task<Result> UpdateProfileAsync(string userId, ProfileViewModel model)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user == null)
            {
                return SettingsFailure();
            }

            var emailChanged = !string.Equals(
                model.Email.Trim(),
                user.Email?.Trim(),
                StringComparison.OrdinalIgnoreCase);
            if (emailChanged)
            {
                if (string.IsNullOrWhiteSpace(model.CurrentPassword))
                {
                    return SettingsFailure("Current password is required to change your email.");
                }

                if (!await _userManager.CheckPasswordAsync(user, model.CurrentPassword))
                {
                    return SettingsFailure("Current password is incorrect.");
                }
            }

            string? imageUrl = null;

            if (model.Image != null)
            {
                imageUrl = await _cloudinaryService.UploadImageAsync(model.Image);
            }

            user.FullName = model.FullName.Trim();
            user.Email = model.Email.Trim();
            user.UserName = model.Email.Trim();

            if (imageUrl != null)
                user.ImageUrl = imageUrl;

            bool wantsPasswordChange =
                !string.IsNullOrWhiteSpace(model.NewPassword) ||
                !string.IsNullOrWhiteSpace(model.ConfirmPassword) ||
                (!emailChanged && !string.IsNullOrWhiteSpace(model.CurrentPassword));

            if (wantsPasswordChange)
            {
                if (string.IsNullOrWhiteSpace(model.CurrentPassword) ||
                    string.IsNullOrWhiteSpace(model.NewPassword) ||
                    string.IsNullOrWhiteSpace(model.ConfirmPassword))
                {
                    return SettingsFailure();
                }

                var passwordResult = await _userManager.ChangePasswordAsync(
                    user,
                    model.CurrentPassword,
                    model.NewPassword);

                if (!passwordResult.Succeeded)
                {
                    return SettingsFailure();
                }
            }

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                return SettingsFailure();
            }

            if (emailChanged)
            {
                var stampResult = await _userManager.UpdateSecurityStampAsync(user);
                if (!stampResult.Succeeded)
                {
                    return SettingsFailure();
                }
            }

            return Result.Success();
        }

        private static Result SettingsFailure(string message = "Unable to update profile.") => Result.Failure(new Error(
            "ProfileUpdateFailed",
            message,
            ErrorType.Validation));
    }
}