using GLMS.Web.Models;

namespace GLMS.Web.ViewModels;

public class DashboardViewModel
{
    /* Clients */
    public int TotalClients { get; set; }

    /* Contracts */
    public int TotalContracts { get; set; }
    public int ActiveContracts { get; set; }
    public int ExpiringContractsCount { get; set; }

    /* Service Requests */
    public int TotalServiceRequests { get; set; }
    public int PendingServiceRequests { get; set; }
    public int InProgressServiceRequests { get; set; }
    public decimal TotalZarValue { get; set; }

    /* Users — Admin only */
    public int TotalUsers { get; set; }
    public int UnassignedUsers { get; set; }

    /* Tables */
    public List<ServiceRequest> RecentServiceRequests { get; set; } = [];
    public List<Contract> ExpiringContracts { get; set; } = [];
    public List<UserModel> UnassignedUserList { get; set; } = [];
}
