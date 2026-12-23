using Web.Models.Saas;
using Web.Models.ViewModel;

namespace Web.Services.SubscriptionService
{
    public interface ISubscriptionService
    {
        OwnerSubscriptionSummaryViewModel GetOwnerSubscriptionSummary(long ownerId, int currentRoomCount);
        bool CanCreateRoom(long ownerId, int currentRoomCount, out string errorMessage);
        string StartTrial(long ownerId, long goiDichVuId);
        string CreateOrder(long ownerId, long bangGiaGoiDichVuId, out string orderCode);
        string CancelOrder(long ownerId, long orderId);

        CauHinhNganHangHeThong GetMandatoryBank();
        OwnerBankSettingsViewModel GetOwnerBankSettings(long ownerId, long ownerAccountId, string webhookUrl);
        string SaveOwnerBankAccount(long ownerAccountId, SaveOwnerBankAccountViewModel model);
        bool GetOwnerBankAccountForQr(long ownerId, out string bankCode, out string accountNumber, out string accountName);
        string ConfirmInvoicePaymentManual(long ownerId, long ownerAccountId, ManualConfirmInvoicePaymentViewModel model);
    }
}
