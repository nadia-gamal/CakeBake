using CakeBake.ViewModels.Admin;

namespace CakeBake.Interfaces;

public interface IAdminService
{
    Task<DashboardResponse> GetDashboardAsync();

    Task<List<CustomerResponse>> GetCustomersAsync();

    Task<List<NotificationResponse>> GetNotificationsAsync();

    Task<PagedContactMessagesResponse> GetContactMessagesAsync(int page, int pageSize);

    Task<CakeBake.Common.Result> DeleteContactMessageAsync(int id);
}
