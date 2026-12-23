using System.Collections.Generic;
using Web.Models.ViewModel;

namespace Web.Services.PaymentWebhookService
{
    public interface IPaymentWebhookService
    {
        bool VerifyWebhookApiKey(string providedApiKey, out string errorMessage);
        WebhookProcessResult ProcessIncomingTransaction(BankWebhookTransactionInput input);
        IList<WebhookProcessResult> SyncFromConfiguredBankApi(out string errorMessage);
    }
}
