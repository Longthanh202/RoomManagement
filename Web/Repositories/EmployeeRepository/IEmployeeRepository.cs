using Web.Models.ViewModel;

namespace Web.Repositories.EmployeeRepository
{
    public interface IEmployeeRepository
    {
        EmployeeDashboardViewModel GetDashboard(string username, int month, int year);
        string GetInvoicePaymentProofFileName(string username, long paymentId);
        bool UpdateRepairStatus(string username, UpdateRepairStatusViewModel model);
        bool UpdateGuestStatus(string username, UpdateGuestStatusViewModel model);
    }
}
