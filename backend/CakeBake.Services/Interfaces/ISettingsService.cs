using CakeBake.Common;
using CakeBake.ViewModels.Settings;

namespace CakeBake.Interfaces
{
    public interface ISettingsService
    {
        Task<ProfileViewModel?> GetProfileAsync(string userId);

        Task<Result> UpdateProfileAsync(string userId, ProfileViewModel model);
    }
}