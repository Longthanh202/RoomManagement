using Web.Models.ViewModel;

namespace Web.Services.EmployeeService
{
    public interface IEmployeeService
    {
        EmployeeDashboardViewModel GetDashboard(string username, int month, int year);
        string GetInvoicePaymentProofFileName(string username, long paymentId);
        string UpdateRepairStatus(string username, UpdateRepairStatusViewModel model);
        string UpdateGuestStatus(string username, UpdateGuestStatusViewModel model);
    }
}
