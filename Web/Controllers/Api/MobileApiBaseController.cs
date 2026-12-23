using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Mvc;
using Web.Helpers;
using Web.Models;
using Web.Services.TaiKhoanService;

namespace Web.Controllers.Api
{
    public abstract class MobileApiBaseController : Controller
    {
        private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            NullValueHandling = NullValueHandling.Include,
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
            DateFormatString = "yyyy-MM-ddTHH:mm:ss"
        };

        protected readonly ITaiKhoanService TaiKhoanService;

        protected MobileApiBaseController(ITaiKhoanService taiKhoanService)
        {
            TaiKhoanService = taiKhoanService;
        }

        protected ActionResult Ok(object data = null, string message = null)
        {
            return JsonResponse(200, new
            {
                success = true,
                message = message,
                data = data
            });
        }

        protected ActionResult Created(object data = null, string message = null)
        {
            return JsonResponse(201, new
            {
                success = true,
                message = message,
                data = data
            });
        }

        protected ActionResult Fail(int statusCode, string message, string code = null, object errors = null)
        {
            return JsonResponse(statusCode, new
            {
                success = false,
                code = code,
                message = message,
                errors = errors
            });
        }

        protected ActionResult JsonResponse(int statusCode, object payload)
        {
            Response.StatusCode = statusCode;
            Response.TrySkipIisCustomErrors = true;
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            return new ContentResult
            {
                ContentType = "application/json; charset=utf-8",
                Content = JsonConvert.SerializeObject(payload, JsonSettings)
            };
        }

        protected bool TryReadJsonBody<T>(out T model, out ActionResult errorResult) where T : class
        {
            model = null;
            errorResult = null;

            string rawBody;
            try
            {
                Request.InputStream.Position = 0;
                using (var reader = new StreamReader(Request.InputStream, Encoding.UTF8))
                {
                    rawBody = reader.ReadToEnd();
                }
            }
            catch
            {
                errorResult = Fail(400, "Không thể đọc nội dung JSON gửi lên.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(rawBody))
            {
                errorResult = Fail(400, "Dữ liệu JSON không được để trống.");
                return false;
            }

            try
            {
                model = JsonConvert.DeserializeObject<T>(rawBody);
            }
            catch (JsonException)
            {
                errorResult = Fail(400, "Định dạng JSON không hợp lệ.");
                return false;
            }

            if (model == null)
            {
                errorResult = Fail(400, "Dữ liệu yêu cầu không hợp lệ.");
                return false;
            }

            var validationResults = new List<ValidationResult>();
            var context = new ValidationContext(model, null, null);
            if (!Validator.TryValidateObject(model, context, validationResults, true))
            {
                var errors = validationResults
                    .GroupBy(x => x.MemberNames.FirstOrDefault() ?? "general")
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(x => x.ErrorMessage).ToArray());

                errorResult = Fail(
                    400,
                    validationResults.First().ErrorMessage ?? "Dữ liệu không hợp lệ.",
                    "VALIDATION_ERROR",
                    errors);
                return false;
            }

            return true;
        }

        protected TaiKhoan Authenticate(
            string[] allowedRoles,
            bool allowPasswordChangeRequired,
            out ActionResult errorResult)
        {
            errorResult = null;
            string token = ExtractBearerToken();
            if (string.IsNullOrWhiteSpace(token))
            {
                errorResult = Fail(401, "Thiếu token xác thực (Authorization: Bearer <token>).", "UNAUTHORIZED");
                return null;
            }

            var payload = JwtTokenHelper.ValidateToken(token);
            if (payload == null)
            {
                errorResult = Fail(401, "Token không hợp lệ hoặc đã hết hạn.", "INVALID_TOKEN");
                return null;
            }

            var account = TaiKhoanService.GetActiveAccount(payload.Username);
            if (account == null)
            {
                errorResult = Fail(401, "Tài khoản không tồn tại hoặc đã bị khóa.", "ACCOUNT_INACTIVE");
                return null;
            }

            if (allowedRoles != null &&
                !allowedRoles.Any(r => string.Equals(r, account.LoaiTaiKhoan, StringComparison.OrdinalIgnoreCase)))
            {
                errorResult = Fail(403, "Bạn không có quyền truy cập API này.", "FORBIDDEN");
                return null;
            }

            if (!allowPasswordChangeRequired &&
                account.LoaiTaiKhoan == "NhanVien" &&
                account.YeuCauDoiMatKhau)
            {
                errorResult = Fail(
                    403,
                    "Bạn cần đổi mật khẩu lần đầu trước khi sử dụng ứng dụng.",
                    "PASSWORD_CHANGE_REQUIRED");
                return null;
            }

            return account;
        }

        protected string ExtractBearerToken()
        {
            string auth = Request.Headers["Authorization"];
            if (string.IsNullOrWhiteSpace(auth))
            {
                return null;
            }

            string trimmed = auth.Trim();
            return trimmed.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? trimmed.Substring(7).Trim()
                : null;
        }

        protected string GetWebhookUrl()
        {
            return Request.Url == null
                ? "/api/payment/webhook"
                : Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/payment/webhook");
        }
    }
}
