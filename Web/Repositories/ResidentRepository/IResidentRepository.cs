using Web.Models.ViewModel;

namespace Web.Repositories.ResidentRepository
{
    public interface IResidentRepository
    {
        ResidentDashboardViewModel GetDashboard(string username, int month, int year);
        bool CreateRepairRequest(string username, CreateRepairRequestViewModel model);
        bool RegisterGuest(string username, RegisterGuestViewModel model);
        string SubmitInvoicePaymentProof(string username, long invoiceId, string proofFileName);
        string GetInvoicePaymentProofFileName(string username, long paymentId);
    }
}
