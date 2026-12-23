using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using Web.Helpers;
using Web.Models;
using Web.Models.Saas;
using Web.Models.ViewModel;

namespace Web.Services.SubscriptionService
{
    public class SubscriptionService : ISubscriptionService
    {
        private const int DefaultFreeMaxRooms = 9;
        private readonly SaasDbContext _saasDb;
        private readonly QuanLyPhongTroEntities _db;

        public SubscriptionService(SaasDbContext saasDb, QuanLyPhongTroEntities db)
        {
            _saasDb = saasDb;
            _db = db;
        }

        public OwnerSubscriptionSummaryViewModel GetOwnerSubscriptionSummary(long ownerId, int currentRoomCount)
        {
            ExpireOverdueSubscriptions(ownerId);

            var plans = _saasDb.GoiDichVu
                .Include(x => x.BangGiaGoiDichVu)
                .Where(x => x.TrangThai)
                .OrderBy(x => x.ThuTuHienThi)
                .ToList();

            foreach (var plan in plans)
            {
                plan.BangGiaGoiDichVu = plan.BangGiaGoiDichVu
                    .Where(p => p.TrangThai)
                    .OrderBy(p => p.SoThang)
                    .ToList();
            }

            var history = _saasDb.DangKyGoiChuTro
                .Include(x => x.GoiDichVu)
                .Where(x => x.ChuTroId == ownerId)
                .OrderByDescending(x => x.NgayTao)
                .Take(20)
                .ToList();

            var active = GetCurrentEffectiveSubscription(ownerId);
            var freePlan = plans.FirstOrDefault(x => x.LaGoiMienPhi);
            var bank = GetMandatoryBank();

            var orders = _saasDb.DonMuaGoi
                .Include(x => x.GoiDichVu)
                .Include(x => x.BangGiaGoiDichVu)
                .Where(x => x.ChuTroId == ownerId)
                .OrderByDescending(x => x.NgayTao)
                .Take(20)
                .ToList();

            var orderItems = orders.Select(order => new SubscriptionOrderItemViewModel
            {
                DonHang = order,
                PaymentQrUrl = (order.TrangThai == "ChoThanhToan" && bank != null)
                    ? VietQrHelper.BuildQrUrl(
                        bank.MaNganHang,
                        bank.SoTaiKhoanNhanTienGoi,
                        bank.TenChuTaiKhoanNhanTienGoi,
                        order.SoTien,
                        order.MaDonHang)
                    : null
            }).ToList();

            bool trialUsed = _saasDb.DangKyGoiChuTro.Any(x =>
                x.ChuTroId == ownerId && x.DaSuDungDungThu);

            int? maxRooms = active != null
                ? active.SoPhongToiDa
                : (freePlan != null ? freePlan.SoPhongToiDa : DefaultFreeMaxRooms);

            int? daysRemaining = null;
            if (active != null && active.NgayKetThuc.HasValue)
            {
                var diff = (active.NgayKetThuc.Value.Date - DateTime.Today).Days;
                daysRemaining = diff < 0 ? 0 : diff;
            }

            bool hasExpiredPaid = active == null && history.Any(x =>
                x.TrangThai == "HetHan" && (x.LoaiDangKy == "TraPhi" || x.LoaiDangKy == "DungThu"));

            return new OwnerSubscriptionSummaryViewModel
            {
                MaGoi = active != null ? active.GoiDichVu.MaGoi : (freePlan != null ? freePlan.MaGoi : "FREE"),
                TenGoi = active != null ? active.GoiDichVu.TenGoi : (freePlan != null ? freePlan.TenGoi : "Gói Miễn phí"),
                LoaiDangKy = active != null ? active.LoaiDangKy : "MienPhi",
                TrangThai = active != null ? active.TrangThai : (hasExpiredPaid ? "HetHan" : "DangHieuLuc"),
                SoPhongHienTai = currentRoomCount,
                SoPhongToiDa = maxRooms,
                NgayBatDau = active != null ? (DateTime?)active.NgayBatDau : null,
                NgayKetThuc = active != null ? active.NgayKetThuc : null,
                SoNgayConLai = daysRemaining,
                DaSuDungDungThu = trialUsed,
                DaHetHan = hasExpiredPaid,
                VuotGioiHanPhong = maxRooms.HasValue && currentRoomCount > maxRooms.Value,
                DanhSachGoi = plans,
                DonMuaGoi = orderItems,
                LichSuGoi = history
            };
        }

        public bool CanCreateRoom(long ownerId, int currentRoomCount, out string errorMessage)
        {
            ExpireOverdueSubscriptions(ownerId);

            var active = GetCurrentEffectiveSubscription(ownerId);
            var freePlan = _saasDb.GoiDichVu.FirstOrDefault(x => x.TrangThai && x.LaGoiMienPhi);

            int? maxRooms = active != null
                ? active.SoPhongToiDa
                : (freePlan != null ? freePlan.SoPhongToiDa : DefaultFreeMaxRooms);

            if (!maxRooms.HasValue || currentRoomCount < maxRooms.Value)
            {
                errorMessage = null;
                return true;
            }

            string planName = active != null
                ? active.GoiDichVu.TenGoi
                : (freePlan != null ? freePlan.TenGoi : "Gói Miễn phí");

            errorMessage = string.Format(
                "Bạn đang sử dụng {0} (tối đa {1} phòng, hiện có {2} phòng). Vui lòng kích hoạt dùng thử hoặc nâng cấp gói trong mục \"Gói dịch vụ\" để thêm phòng mới.",
                planName,
                maxRooms.Value,
                currentRoomCount);
            return false;
        }

        public string StartTrial(long ownerId, long goiDichVuId)
        {
            ExpireOverdueSubscriptions(ownerId);

            var plan = _saasDb.GoiDichVu.FirstOrDefault(x =>
                x.Id == goiDichVuId && x.TrangThai);
            if (plan == null || !plan.ChoPhepDungThu || plan.SoNgayDungThu <= 0)
            {
                return "Gói dịch vụ này không hỗ trợ dùng thử.";
            }

            bool alreadyUsedTrial = _saasDb.DangKyGoiChuTro.Any(x =>
                x.ChuTroId == ownerId && x.DaSuDungDungThu);
            if (alreadyUsedTrial)
            {
                return "Tài khoản của bạn đã sử dụng lượt dùng thử trước đó. Vui lòng chọn mua gói để tiếp tục nâng cấp.";
            }

            var current = GetCurrentEffectiveSubscription(ownerId);
            if (current != null && current.LoaiDangKy == "TraPhi")
            {
                return "Bạn đang có gói trả phí còn hiệu lực nên không cần kích hoạt dùng thử.";
            }

            var now = DateTime.Now;
            var sub = new DangKyGoiChuTro
            {
                ChuTroId = ownerId,
                GoiDichVuId = plan.Id,
                SoThang = 0,
                LoaiDangKy = "DungThu",
                SoPhongToiDa = plan.SoPhongToiDa,
                GiaDaMua = 0,
                NgayBatDau = now,
                NgayKetThuc = now.AddDays(plan.SoNgayDungThu),
                TrangThai = "DangDungThu",
                DaSuDungDungThu = true,
                GhiChu = "Kích hoạt dùng thử " + plan.SoNgayDungThu + " ngày.",
                NgayTao = now
            };

            _saasDb.DangKyGoiChuTro.Add(sub);
            _saasDb.SaveChanges();
            return null;
        }

        public string CreateOrder(long ownerId, long bangGiaGoiDichVuId, out string orderCode)
        {
            orderCode = null;
            var pricing = _saasDb.BangGiaGoiDichVu
                .Include(x => x.GoiDichVu)
                .FirstOrDefault(x =>
                    x.Id == bangGiaGoiDichVuId &&
                    x.TrangThai &&
                    x.GoiDichVu.TrangThai &&
                    !x.GoiDichVu.LaGoiMienPhi);

            if (pricing == null)
            {
                return "Gói dịch vụ hoặc chu kỳ thanh toán không hợp lệ.";
            }

            int currentRooms = _db.Phong.Count(x => x.Tang.DayTro.KhuTro.ChuTroId == ownerId);
            if (pricing.GoiDichVu.SoPhongToiDa.HasValue && currentRooms > pricing.GoiDichVu.SoPhongToiDa.Value)
            {
                return string.Format(
                    "Bạn hiện có {0} phòng, vượt quá giới hạn {1} phòng của {2}. Vui lòng chọn gói lớn hơn.",
                    currentRooms,
                    pricing.GoiDichVu.SoPhongToiDa.Value,
                    pricing.GoiDichVu.TenGoi);
            }

            var now = DateTime.Now;
            orderCode = "PKG-" + now.ToString("yyyyMMdd") + "-" +
                Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();

            var order = new DonMuaGoi
            {
                MaDonHang = orderCode,
                ChuTroId = ownerId,
                GoiDichVuId = pricing.GoiDichVuId,
                BangGiaGoiDichVuId = pricing.Id,
                SoThang = pricing.SoThang,
                SoTien = pricing.GiaThanhToan,
                PhuongThuc = "VietQR",
                TrangThai = "ChoThanhToan",
                HanThanhToan = now.AddDays(3),
                GhiChu = pricing.GoiDichVu.TenGoi + " - " + pricing.TenChuKy,
                NgayTao = now
            };

            _saasDb.DonMuaGoi.Add(order);
            _saasDb.SaveChanges();
            return null;
        }

        public string CancelOrder(long ownerId, long orderId)
        {
            var order = _saasDb.DonMuaGoi.FirstOrDefault(x =>
                x.Id == orderId &&
                x.ChuTroId == ownerId &&
                x.TrangThai == "ChoThanhToan");

            if (order == null)
            {
                return "Không tìm thấy đơn mua gói đang chờ thanh toán.";
            }

            order.TrangThai = "DaHuy";
            order.GhiChu = (order.GhiChu ?? string.Empty) + " (Đã hủy bởi chủ trọ)";
            _saasDb.SaveChanges();
            return null;
        }

        public CauHinhNganHangHeThong GetMandatoryBank()
        {
            return _saasDb.CauHinhNganHangHeThong
                .Where(x => x.TrangThai)
                .OrderByDescending(x => x.Id)
                .FirstOrDefault();
        }

        public OwnerBankSettingsViewModel GetOwnerBankSettings(long ownerId, long ownerAccountId, string webhookUrl)
        {
            var mandatoryBank = GetMandatoryBank();
            var currentAccount = _saasDb.TaiKhoanNganHang
                .Where(x => x.TaiKhoanId == ownerAccountId && x.TrangThai)
                .OrderByDescending(x => x.LaMacDinh)
                .ThenByDescending(x => x.NgayTao)
                .FirstOrDefault();

            var ownerInvoiceIds = _db.HoaDon
                .Where(x => x.Phong.Tang.DayTro.KhuTro.ChuTroId == ownerId)
                .Select(x => x.Id)
                .ToList();

            var ownerOrderIds = _saasDb.DonMuaGoi
                .Where(x => x.ChuTroId == ownerId)
                .Select(x => x.Id)
                .ToList();

            var logs = _saasDb.NhatKyWebhookNganHang
                .Where(x =>
                    (x.LoaiThamChieu == "HoaDon" && x.DoiTuongId.HasValue && ownerInvoiceIds.Contains(x.DoiTuongId.Value)) ||
                    (x.LoaiThamChieu == "DonMuaGoi" && x.DoiTuongId.HasValue && ownerOrderIds.Contains(x.DoiTuongId.Value)))
                .OrderByDescending(x => x.NgayNhan)
                .Take(30)
                .ToList();

            return new OwnerBankSettingsViewModel
            {
                NganHangBatBuoc = mandatoryBank,
                TaiKhoanHienTai = currentAccount,
                WebhookUrl = webhookUrl,
                NhatKyDoiSoat = logs
            };
        }

        public string SaveOwnerBankAccount(long ownerAccountId, SaveOwnerBankAccountViewModel model)
        {
            var mandatoryBank = GetMandatoryBank();
            if (mandatoryBank == null)
            {
                return "Hệ thống chưa cấu hình ngân hàng bắt buộc. Vui lòng liên hệ quản trị viên.";
            }

            string accountNumber = (model.SoTaiKhoan ?? string.Empty).Trim().Replace(" ", "");
            string accountName = (model.TenChuTaiKhoan ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(accountNumber) || accountNumber.Length < 6)
            {
                return "Số tài khoản không hợp lệ.";
            }

            if (string.IsNullOrWhiteSpace(accountName))
            {
                return "Vui lòng nhập tên chủ tài khoản.";
            }

            var existing = _saasDb.TaiKhoanNganHang
                .Where(x => x.TaiKhoanId == ownerAccountId && x.TrangThai)
                .ToList();

            var now = DateTime.Now;
            var primary = existing.FirstOrDefault(x => x.LaMacDinh) ?? existing.FirstOrDefault();
            if (primary == null)
            {
                primary = new TaiKhoanNganHangLink
                {
                    TaiKhoanId = ownerAccountId,
                    MaNganHang = mandatoryBank.MaNganHang,
                    TenNganHang = mandatoryBank.TenNganHang,
                    SoTaiKhoan = accountNumber,
                    TenChuTaiKhoan = accountName,
                    ChiNhanh = string.IsNullOrWhiteSpace(model.ChiNhanh) ? null : model.ChiNhanh.Trim(),
                    WebhookLienKetId = string.IsNullOrWhiteSpace(model.WebhookLienKetId) ? null : model.WebhookLienKetId.Trim(),
                    LaMacDinh = true,
                    TrangThai = true,
                    DaXacMinh = false,
                    LaTaiKhoanApi = true,
                    NgayTao = now,
                    NgayCapNhat = now
                };
                _saasDb.TaiKhoanNganHang.Add(primary);
            }
            else
            {
                foreach (var acc in existing.Where(x => x.Id != primary.Id))
                {
                    acc.LaMacDinh = false;
                    acc.TrangThai = false;
                    acc.NgayCapNhat = now;
                }

                // Luon ep ve dung ngan hang bat buoc cua he thong
                primary.MaNganHang = mandatoryBank.MaNganHang;
                primary.TenNganHang = mandatoryBank.TenNganHang;
                primary.SoTaiKhoan = accountNumber;
                primary.TenChuTaiKhoan = accountName;
                primary.ChiNhanh = string.IsNullOrWhiteSpace(model.ChiNhanh) ? null : model.ChiNhanh.Trim();
                primary.WebhookLienKetId = string.IsNullOrWhiteSpace(model.WebhookLienKetId) ? null : model.WebhookLienKetId.Trim();
                primary.LaMacDinh = true;
                primary.TrangThai = true;
                primary.LaTaiKhoanApi = true;
                primary.NgayCapNhat = now;
            }

            _saasDb.SaveChanges();
            return null;
        }

        public bool GetOwnerBankAccountForQr(
            long ownerId,
            out string bankCode,
            out string accountNumber,
            out string accountName)
        {
            bankCode = null;
            accountNumber = null;
            accountName = null;

            var mandatoryBank = GetMandatoryBank();
            if (mandatoryBank == null)
            {
                return false;
            }

            var owner = _db.ChuTro.FirstOrDefault(x => x.Id == ownerId && x.TrangThai);
            if (owner == null || string.IsNullOrWhiteSpace(owner.Email))
            {
                return false;
            }

            var ownerAccount = _db.TaiKhoan.FirstOrDefault(x =>
                x.Email == owner.Email &&
                x.LoaiTaiKhoan == "ChuTro" &&
                x.TrangThai);
            if (ownerAccount == null)
            {
                return false;
            }

            var linked = _saasDb.TaiKhoanNganHang
                .Where(x =>
                    x.TaiKhoanId == ownerAccount.Id &&
                    x.TrangThai &&
                    x.MaNganHang == mandatoryBank.MaNganHang)
                .OrderByDescending(x => x.LaMacDinh)
                .ThenByDescending(x => x.NgayTao)
                .FirstOrDefault();

            if (linked == null || string.IsNullOrWhiteSpace(linked.SoTaiKhoan))
            {
                return false;
            }

            bankCode = mandatoryBank.MaNganHang;
            accountNumber = linked.SoTaiKhoan;
            accountName = linked.TenChuTaiKhoan;
            return true;
        }

        public string ConfirmInvoicePaymentManual(
            long ownerId,
            long ownerAccountId,
            ManualConfirmInvoicePaymentViewModel model)
        {
            if (model.SoTien <= 0)
            {
                return "Số tiền thanh toán phải lớn hơn 0.";
            }

            using (var tx = _db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var invoice = _db.HoaDon
                    .Include("Phong.Tang.DayTro.KhuTro")
                    .Include("HopDong.CuDan")
                    .Include("HopDong.HopDongThanhVien.CuDan")
                    .FirstOrDefault(x =>
                        x.Id == model.HoaDonId &&
                        x.Phong.Tang.DayTro.KhuTro.ChuTroId == ownerId);

                if (invoice == null)
                {
                    return "Không tìm thấy hóa đơn thuộc quyền quản lý của bạn.";
                }

                decimal remaining = invoice.TongThanhToan - invoice.DaThanhToan;
                if (remaining <= 0)
                {
                    return "Hóa đơn này đã được thanh toán đủ.";
                }

                decimal appliedAmount = Math.Min(model.SoTien, remaining);
                string bankRef = string.IsNullOrWhiteSpace(model.MaGiaoDichNganHang)
                    ? null
                    : model.MaGiaoDichNganHang.Trim();

                if (bankRef != null && _db.ThanhToan.Any(x => x.MaGiaoDichNganHang == bankRef))
                {
                    return "Mã giao dịch ngân hàng này đã được ghi nhận trước đó.";
                }

                var payment = new ThanhToan
                {
                    MaGiaoDich = "MAN-" + Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant(),
                    TaiKhoanId = ownerAccountId,
                    SoTien = appliedAmount,
                    PhuongThuc = bankRef != null ? "ChuyenKhoan" : "TienMat",
                    MaGiaoDichNganHang = bankRef,
                    NgayThanhToan = DateTime.Now,
                    TrangThai = "ThanhCong",
                    GhiChu = string.IsNullOrWhiteSpace(model.GhiChu)
                        ? "Xác nhận thanh toán thủ công cho hóa đơn " + invoice.MaHoaDon
                        : model.GhiChu.Trim(),
                    NgayTao = DateTime.Now
                };
                _db.ThanhToan.Add(payment);
                _db.SaveChanges();

                _db.PhanBoThanhToan.Add(new PhanBoThanhToan
                {
                    ThanhToanId = payment.Id,
                    HoaDonId = invoice.Id,
                    SoTienPhanBo = appliedAmount
                });

                invoice.DaThanhToan += appliedAmount;
                invoice.TrangThai = (invoice.TongThanhToan - invoice.DaThanhToan <= 0)
                    ? "DaThanhToan"
                    : "ThanhToanMotPhan";

                var notification = new ThongBao
                {
                    TieuDe = "Cập nhật thanh toán hóa đơn " + invoice.MaHoaDon,
                    NoiDung = string.Format(
                        "Đã ghi nhận {0:N0} ₫ cho hóa đơn phòng {1}. Trạng thái: {2}.",
                        appliedAmount,
                        invoice.Phong.MaPhong,
                        invoice.TrangThai == "DaThanhToan" ? "Đã thanh toán đủ" : "Thanh toán một phần"),
                    LoaiThongBao = "ThanhToan",
                    KhuTroId = invoice.Phong.Tang.DayTro.KhuTroId,
                    NguoiTao = ownerAccountId,
                    LoaiDoiTuongThamChieu = "HoaDon",
                    DoiTuongThamChieuId = invoice.Id,
                    NgayTao = DateTime.Now
                };
                _db.ThongBao.Add(notification);
                _db.SaveChanges();

                var recipients = invoice.HopDong.HopDongThanhVien
                    .Where(x => x.TrangThai && x.CuDan != null && x.CuDan.TaiKhoanId.HasValue)
                    .Select(x => x.CuDan.TaiKhoanId.Value)
                    .ToList();
                if (invoice.HopDong.CuDan != null && invoice.HopDong.CuDan.TaiKhoanId.HasValue)
                {
                    recipients.Add(invoice.HopDong.CuDan.TaiKhoanId.Value);
                }

                foreach (var accountId in recipients.Distinct())
                {
                    _db.NguoiNhanThongBao.Add(new NguoiNhanThongBao
                    {
                        ThongBaoId = notification.Id,
                        TaiKhoanId = accountId,
                        DaDoc = false
                    });
                }

                _db.SaveChanges();
                tx.Commit();
                return null;
            }
        }

        private DangKyGoiChuTro GetCurrentEffectiveSubscription(long ownerId)
        {
            var now = DateTime.Now;
            return _saasDb.DangKyGoiChuTro
                .Include(x => x.GoiDichVu)
                .Where(x =>
                    x.ChuTroId == ownerId &&
                    (x.TrangThai == "DangHieuLuc" || x.TrangThai == "DangDungThu") &&
                    (!x.NgayKetThuc.HasValue || x.NgayKetThuc >= now))
                .OrderByDescending(x => x.SoPhongToiDa.HasValue ? x.SoPhongToiDa.Value : int.MaxValue)
                .ThenByDescending(x => x.NgayKetThuc ?? DateTime.MaxValue)
                .FirstOrDefault();
        }

        private void ExpireOverdueSubscriptions(long ownerId)
        {
            var now = DateTime.Now;
            var expired = _saasDb.DangKyGoiChuTro
                .Where(x =>
                    x.ChuTroId == ownerId &&
                    (x.TrangThai == "DangHieuLuc" || x.TrangThai == "DangDungThu") &&
                    x.NgayKetThuc.HasValue &&
                    x.NgayKetThuc < now)
                .ToList();

            if (expired.Count > 0)
            {
                foreach (var sub in expired)
                {
                    sub.TrangThai = "HetHan";
                    sub.NgayCapNhat = now;
                }

                _saasDb.SaveChanges();
            }
        }
    }
}
