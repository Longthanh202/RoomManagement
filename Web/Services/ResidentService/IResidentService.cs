using Web.Models.ViewModel;

namespace Web.Services.ResidentService
{
    public interface IResidentService
    {
        ResidentDashboardViewModel GetDashboard(string username, int month, int year);
        string CreateRepairRequest(string username, CreateRepairRequestViewModel model);
        string RegisterGuest(string username, RegisterGuestViewModel model);
        string SubmitInvoicePaymentProof(string username, long invoiceId, string proofFileName);
        string GetInvoicePaymentProofFileName(string username, long paymentId);
    }
}
