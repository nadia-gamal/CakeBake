using CakeBake.Common;
using CakeBake.ViewModels;

namespace CakeBake.Interfaces
{
    public interface IContactService
    {
        Task<Result> SendMessageAsync(ContactViewModel model);
    }
}