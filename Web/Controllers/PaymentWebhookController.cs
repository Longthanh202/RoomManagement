using Newtonsoft.Json;
using System;
using System.IO;
using System.Text;
using System.Web.Mvc;
using Web.Services.PaymentWebhookService;

namespace Web.Controllers
{
    [AllowAnonymous]
    public class PaymentWebhookController : Controller
    {
        private readonly IPaymentWebhookService _webhookService;

        public PaymentWebhookController(IPaymentWebhookService webhookService)
        {
            _webhookService = webhookService;
        }

        [HttpPost]
        public ActionResult Receive()
        {
            string authError;
            string apiKey = ExtractApiKey();
            if (!_webhookService.VerifyWebhookApiKey(apiKey, out authError))
            {
                return JsonResultWithStatus(401, new
                {
                    success = false,
                    message = authError
                });
            }

            string rawBody;
            try
            {
                Request.InputStream.Position = 0;
                using (var reader = new StreamReader(Request.InputStream, Encoding.UTF8))
                {
                    rawBody = reader.ReadToEnd();
                }
            }
            catch (Exception)
            {
                return JsonResultWithStatus(400, new
                {
                    success = false,
                    message = "Không thể đọc dữ liệu request body."
                });
            }

            if (string.IsNullOrWhiteSpace(rawBody))
            {
                return JsonResultWithStatus(400, new
                {
                    success = false,
                    message = "Dữ liệu webhook rỗng."
                });
            }

            try
            {
                var transactions = PaymentWebhookService.ParseTransactionArray(rawBody, "Webhook");
                if (transactions.Count == 0)
                {
                    return JsonResultWithStatus(400, new
                    {
                        success = false,
                        message = "Không tìm thấy giao dịch hợp lệ trong payload."
                    });
                }

                var results = new System.Collections.Generic.List<object>();
                foreach (var tx in transactions)
                {
                    var result = _webhookService.ProcessIncomingTransaction(tx);
                    results.Add(new
                    {
                        success = result.Success,
                        duplicate = result.IsDuplicate,
                        status = result.Status,
                        referenceType = result.ReferenceType,
                        referenceCode = result.ReferenceCode,
                        message = result.Message
                    });
                }

                return JsonResultWithStatus(200, new
                {
                    success = true,
                    processed = results.Count,
                    results = results
                });
            }
            catch (JsonException)
            {
                return JsonResultWithStatus(400, new
                {
                    success = false,
                    message = "JSON payload không hợp lệ."
                });
            }
            catch (Exception ex)
            {
                return JsonResultWithStatus(500, new
                {
                    success = false,
                    message = "Lỗi xử lý webhook: " + ex.Message
                });
            }
        }

        [HttpPost]
        public ActionResult Sync()
        {
            string authError;
            string apiKey = ExtractApiKey();
            if (!_webhookService.VerifyWebhookApiKey(apiKey, out authError))
            {
                return JsonResultWithStatus(401, new
                {
                    success = false,
                    message = authError
                });
            }

            string syncError;
            var results = _webhookService.SyncFromConfiguredBankApi(out syncError);
            if (syncError != null)
            {
                return JsonResultWithStatus(400, new
                {
                    success = false,
                    message = syncError
                });
            }

            return JsonResultWithStatus(200, new
            {
                success = true,
                processed = results.Count,
                results = results
            });
        }

        private string ExtractApiKey()
        {
            string headerKey = Request.Headers["X-Api-Key"];
            if (!string.IsNullOrWhiteSpace(headerKey))
            {
                return headerKey.Trim();
            }

            string auth = Request.Headers["Authorization"];
            if (!string.IsNullOrWhiteSpace(auth))
            {
                string trimmed = auth.Trim();
                if (trimmed.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    return trimmed.Substring(7).Trim();
                }

                if (trimmed.StartsWith("Apikey ", StringComparison.OrdinalIgnoreCase))
                {
                    return trimmed.Substring(7).Trim();
                }

                return trimmed;
            }

            return null;
        }

        private ActionResult JsonResultWithStatus(int statusCode, object payload)
        {
            Response.StatusCode = statusCode;
            Response.TrySkipIisCustomErrors = true;
            return new ContentResult
            {
                ContentType = "application/json; charset=utf-8",
                Content = JsonConvert.SerializeObject(payload)
            };
        }
    }
}
