using DigitalProject.Response;

namespace DigitalProject.Interface.Admin
{
    public interface IAdminStatsService
    {
        Task<AdminStatsResponse> GetStatsAsync();
    }
}
