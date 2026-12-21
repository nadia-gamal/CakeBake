using CakeBake.Common;
using CakeBake.ViewModels.Customer;

namespace CakeBake.Interfaces
{
    public interface ICustomerService
    {
        Task<EditProfileViewModel?> GetProfileAsync(string userId);

        Task<Result> UpdateProfileAsync(string userId, EditProfileViewModel model);
    }
}