using System;
using System.Linq;
using System.Web.Mvc;
using Web.Helpers;
using Web.Models.ViewModel;
using Web.Services.TaiKhoanService;

namespace Web.Controllers.Api
{
    public class MobileAuthApiController : MobileApiBaseController
    {
        private static readonly string[] MobileRoles = { "ChuTro", "NhanVien" };

        public MobileAuthApiController(ITaiKhoanService taiKhoanService)
            : base(taiKhoanService)
        {
        }

        [AllowAnonymous]
        [HttpPost]
        public ActionResult Login()
        {
            LoginViewModel model;
            ActionResult error;
            if (!TryReadJsonBody(out model, out error))
            {
                return error;
            }

            var account = TaiKhoanService.AuthenticateAccount(model.TenDangNhap, model.MatKhau);
            if (account == null)
            {
                return Fail(401, MessageCatalog.Get("05016"), "INVALID_CREDENTIALS");
            }

            if (!MobileRoles.Any(r => string.Equals(r, account.LoaiTaiKhoan, StringComparison.OrdinalIgnoreCase)))
            {
                return Fail(
                    403,
                    "API này chỉ dành cho ứng dụng Chủ trọ và Nhân viên.",
                    "ROLE_NOT_ALLOWED");
            }

            bool hasOwnerProfile = account.LoaiTaiKhoan != "ChuTro" ||
                TaiKhoanService.HasActiveOwnerProfile(account.Email);
            bool requiresPasswordChange = account.LoaiTaiKhoan == "NhanVien" &&
                account.YeuCauDoiMatKhau;

            int expireMinutes = JwtTokenHelper.GetDefaultExpireMinutes();
            string token = JwtTokenHelper.CreateToken(
                account.Id,
                account.TenDangNhap,
                account.LoaiTaiKhoan,
                requiresPasswordChange,
                expireMinutes);

            var portal = TaiKhoanService.GetPortal(account.TenDangNhap);
            return Ok(new
            {
                tokenType = "Bearer",
                accessToken = token,
                expiresInSeconds = expireMinutes * 60,
                user = new
                {
                    id = account.Id,
                    tenDangNhap = account.TenDangNhap,
                    email = account.Email,
                    soDienThoai = account.SoDienThoai,
                    loaiTaiKhoan = account.LoaiTaiKhoan,
                    hoTen = portal == null ? account.TenDangNhap : portal.HoTen,
                    vaiTro = portal == null ? null : portal.VaiTro,
                    khuTroPhuTrach = portal == null ? null : portal.KhuTroPhuTrach,
                    hasOwnerProfile = hasOwnerProfile,
                    requiresPasswordChange = requiresPasswordChange
                }
            }, "Đăng nhập thành công.");
        }

        [AllowAnonymous]
        [HttpPost]
        public ActionResult RegisterOwner()
        {
            RegisterOwnerViewModel model;
            ActionResult error;
            if (!TryReadJsonBody(out model, out error))
            {
                return error;
            }

            string err = TaiKhoanService.RegisterOwner(model);
            if (err != null)
            {
                return Fail(400, err, "REGISTER_FAILED");
            }

            return Created(new
            {
                tenDangNhap = model.TenDangNhap.Trim(),
                email = model.Email.Trim().ToLowerInvariant()
            }, MessageCatalog.Get("02001"));
        }

        [HttpGet]
        public ActionResult Me()
        {
            ActionResult authError;
            var account = Authenticate(MobileRoles, true, out authError);
            if (account == null)
            {
                return authError;
            }

            var portal = TaiKhoanService.GetPortal(account.TenDangNhap);
            bool hasOwnerProfile = account.LoaiTaiKhoan != "ChuTro" ||
                TaiKhoanService.HasActiveOwnerProfile(account.Email);

            return Ok(new
            {
                id = account.Id,
                tenDangNhap = account.TenDangNhap,
                email = account.Email,
                soDienThoai = account.SoDienThoai,
                loaiTaiKhoan = account.LoaiTaiKhoan,
                hoTen = portal == null ? null : portal.HoTen,
                vaiTro = portal == null ? null : portal.VaiTro,
                khuTroPhuTrach = portal == null ? null : portal.KhuTroPhuTrach,
                hasOwnerProfile = hasOwnerProfile,
                requiresPasswordChange = account.LoaiTaiKhoan == "NhanVien" && account.YeuCauDoiMatKhau
            });
        }

        [HttpPost]
        public ActionResult CompleteOwnerProfile()
        {
            ActionResult authError;
            var account = Authenticate(new[] { "ChuTro" }, true, out authError);
            if (account == null)
            {
                return authError;
            }

            CompleteOwnerProfileViewModel model;
            ActionResult bodyError;
            if (!TryReadJsonBody(out model, out bodyError))
            {
                return bodyError;
            }

            if (TaiKhoanService.HasActiveOwnerProfile(account.Email))
            {
                return Ok(null, "Hồ sơ chủ trọ đã được hoàn thiện.");
            }

            string err = TaiKhoanService.CompleteOwnerProfile(account.TenDangNhap, model);
            if (err != null)
            {
                return Fail(400, err, "PROFILE_ERROR");
            }

            return Ok(null, MessageCatalog.Get("02002"));
        }

        [HttpPost]
        public ActionResult ChangePassword()
        {
            ActionResult authError;
            var account = Authenticate(MobileRoles, true, out authError);
            if (account == null)
            {
                return authError;
            }

            if (account.LoaiTaiKhoan != "NhanVien")
            {
                return Fail(400, "Hiện chỉ hỗ trợ đổi mật khẩu qua API cho tài khoản nhân viên.", "UNSUPPORTED_ROLE");
            }

            ChangePasswordViewModel model;
            ActionResult bodyError;
            if (!TryReadJsonBody(out model, out bodyError))
            {
                return bodyError;
            }

            bool ok = TaiKhoanService.ChangePassword(
                account.TenDangNhap,
                model.MatKhauCu,
                model.MatKhauMoi);

            if (!ok)
            {
                return Fail(400, MessageCatalog.Get("05017"), "INVALID_CURRENT_PASSWORD");
            }

            int expireMinutes = JwtTokenHelper.GetDefaultExpireMinutes();
            string newToken = JwtTokenHelper.CreateToken(
                account.Id,
                account.TenDangNhap,
                account.LoaiTaiKhoan,
                false,
                expireMinutes);

            return Ok(new
            {
                tokenType = "Bearer",
                accessToken = newToken,
                expiresInSeconds = expireMinutes * 60,
                requiresPasswordChange = false
            }, "Đổi mật khẩu thành công.");
        }

        [HttpPost]
        public ActionResult MarkNotificationRead(long id)
        {
            ActionResult authError;
            var account = Authenticate(MobileRoles, false, out authError);
            if (account == null)
            {
                return authError;
            }

            if (!TaiKhoanService.MarkNotificationRead(account.TenDangNhap, id))
            {
                return Fail(404, MessageCatalog.Get("05015"), "NOTIFICATION_NOT_FOUND");
            }

            return Ok(new { id = id, daDoc = true }, "Đã đánh dấu thông báo đã đọc.");
        }
    }
}
