using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using Web.Helpers;
using Web.Models;
using Web.Models.Saas;
using Web.Models.ViewModel;

namespace Web.Services.PaymentWebhookService
{
    public class PaymentWebhookService : IPaymentWebhookService
    {
        private static readonly Regex PackageOrderRegex =
            new Regex(@"PKG-[0-9]{8}-[A-Z0-9]{6,12}", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex InvoiceCodeRegex =
            new Regex(@"RC-[0-9]{6}-[A-Z0-9]{6,12}", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly SaasDbContext _saasDb;
        private readonly QuanLyPhongTroEntities _db;

        public PaymentWebhookService(SaasDbContext saasDb, QuanLyPhongTroEntities db)
        {
            _saasDb = saasDb;
            _db = db;
        }

        public bool VerifyWebhookApiKey(string providedApiKey, out string errorMessage)
        {
            var bank = _saasDb.CauHinhNganHangHeThong
                .Where(x => x.TrangThai)
                .OrderByDescending(x => x.Id)
                .FirstOrDefault();

            if (bank == null)
            {
                errorMessage = "Hệ thống chưa cấu hình ngân hàng bắt buộc.";
                return false;
            }

            if (!bank.ChoPhepTuDongDoiSoat)
            {
                errorMessage = "Chức năng tự động đối soát webhook hiện đang tạm tắt.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(bank.WebhookApiKeyHash))
            {
                errorMessage = "Chưa thiết lập WebhookApiKeyHash trong CauHinhNganHangHeThong.";
                return false;
            }

            if (!VietQrHelper.VerifyApiKeyHash(providedApiKey, bank.WebhookApiKeyHash))
            {
                errorMessage = "API key webhook không hợp lệ.";
                return false;
            }

            errorMessage = null;
            return true;
        }

        public WebhookProcessResult ProcessIncomingTransaction(BankWebhookTransactionInput input)
        {
            if (input == null || string.IsNullOrWhiteSpace(input.TransactionId))
            {
                return new WebhookProcessResult
                {
                    Success = false,
                    Status = "Loi",
                    Message = "Thiếu mã giao dịch ngân hàng (transactionId)."
                };
            }

            string txId = input.TransactionId.Trim();
            var bank = _saasDb.CauHinhNganHangHeThong
                .Where(x => x.TrangThai)
                .OrderByDescending(x => x.Id)
                .FirstOrDefault();

            // Idempotency check
            var existingLog = _saasDb.NhatKyWebhookNganHang
                .FirstOrDefault(x => x.MaGiaoDichNganHang == txId);
            if (existingLog != null)
            {
                return new WebhookProcessResult
                {
                    Success = true,
                    IsDuplicate = true,
                    Status = "TrungLap",
                    ReferenceType = existingLog.LoaiThamChieu,
                    ReferenceCode = existingLog.MaThamChieu,
                    ReferenceId = existingLog.DoiTuongId,
                    Message = "Giao dịch đã được xử lý trước đó."
                };
            }

            var log = new NhatKyWebhookNganHang
            {
                NganHangMa = bank != null ? bank.MaNganHang : null,
                MaGiaoDichNganHang = txId,
                SoTaiKhoanNhan = NormalizeAccount(input.ReceiverAccount),
                SoTien = input.Amount,
                NoiDungChuyenKhoan = Truncate(input.Content, 1000),
                LoaiThamChieu = "KhongXacDinh",
                TrangThaiXuLy = "ChoDoiSoat",
                PayloadGoc = input.RawPayload,
                NguonDuLieu = string.IsNullOrWhiteSpace(input.Source) ? "Webhook" : input.Source,
                NgayGiaoDichNganHang = input.TransactionDate,
                NgayNhan = DateTime.Now
            };

            // Ignore outgoing transactions
            if (!string.IsNullOrWhiteSpace(input.TransferType) &&
                string.Equals(input.TransferType.Trim(), "out", StringComparison.OrdinalIgnoreCase))
            {
                log.TrangThaiXuLy = "BoQua";
                log.ThongBaoXuLy = "Bỏ qua giao dịch tiền ra (out).";
                log.NgayXuLy = DateTime.Now;
                SaveLogSafe(log);
                return BuildResult(log, true);
            }

            if (input.Amount <= 0)
            {
                log.TrangThaiXuLy = "BoQua";
                log.ThongBaoXuLy = "Số tiền giao dịch không lớn hơn 0.";
                log.NgayXuLy = DateTime.Now;
                SaveLogSafe(log);
                return BuildResult(log, true);
            }

            string content = (input.Content ?? string.Empty).ToUpperInvariant();

            var pkgMatch = PackageOrderRegex.Match(content);
            if (pkgMatch.Success)
            {
                return HandlePackageOrderPayment(log, bank, pkgMatch.Value.ToUpperInvariant(), input);
            }

            var invMatch = InvoiceCodeRegex.Match(content);
            if (invMatch.Success)
            {
                return HandleInvoicePayment(log, bank, invMatch.Value.ToUpperInvariant(), input);
            }

            log.TrangThaiXuLy = "ChoDoiSoat";
            log.ThongBaoXuLy = "Không tìm thấy mã hóa đơn (RC-...) hoặc mã đơn mua gói (PKG-...) trong nội dung chuyển khoản.";
            log.NgayXuLy = DateTime.Now;
            SaveLogSafe(log);
            return BuildResult(log, true);
        }

        public IList<WebhookProcessResult> SyncFromConfiguredBankApi(out string errorMessage)
        {
            var results = new List<WebhookProcessResult>();
            var bank = _saasDb.CauHinhNganHangHeThong
                .Where(x => x.TrangThai)
                .OrderByDescending(x => x.Id)
                .FirstOrDefault();

            if (bank == null || string.IsNullOrWhiteSpace(bank.ApiEndpoint))
            {
                errorMessage = "Hệ thống chưa cấu hình ApiEndpoint trong bảng CauHinhNganHangHeThong để chủ động gọi API đối soát.";
                return results;
            }

            string token = null;
            if (!string.IsNullOrWhiteSpace(bank.ApiKeyEnvName))
            {
                token = Environment.GetEnvironmentVariable(bank.ApiKeyEnvName.Trim());
                if (string.IsNullOrWhiteSpace(token))
                {
                    token = ConfigurationManager.AppSettings[bank.ApiKeyEnvName.Trim()];
                }
            }

            try
            {
                using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) })
                {
                    if (!string.IsNullOrWhiteSpace(token))
                    {
                        client.DefaultRequestHeaders.Authorization =
                            new AuthenticationHeaderValue("Bearer", token.Trim());
                    }

                    var response = client.GetAsync(bank.ApiEndpoint.Trim()).GetAwaiter().GetResult();
                    if (!response.IsSuccessStatusCode)
                    {
                        errorMessage = "API ngân hàng trả về mã lỗi HTTP " + (int)response.StatusCode + ".";
                        return results;
                    }

                    string json = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    var transactions = ParseTransactionArray(json, "ApiPoll");
                    foreach (var tx in transactions)
                    {
                        results.Add(ProcessIncomingTransaction(tx));
                    }
                }

                errorMessage = null;
                return results;
            }
            catch (Exception ex)
            {
                errorMessage = "Không thể kết nối API đối soát ngân hàng: " + ex.Message;
                return results;
            }
        }

        public static IList<BankWebhookTransactionInput> ParseTransactionArray(string rawJson, string source)
        {
            var list = new List<BankWebhookTransactionInput>();
            if (string.IsNullOrWhiteSpace(rawJson))
            {
                return list;
            }

            var token = JToken.Parse(rawJson);
            if (token.Type == JTokenType.Array)
            {
                foreach (var item in token)
                {
                    if (item is JObject obj)
                    {
                        list.Add(MapJsonObject(obj, source));
                    }
                }
            }
            else if (token is JObject root)
            {
                // SePay/Casso wrappers: { "data": [...] } or { "transactions": [...] }
                JArray arr = root["data"] as JArray ?? root["transactions"] as JArray;
                if (arr != null)
                {
                    foreach (var item in arr)
                    {
                        if (item is JObject obj)
                        {
                            list.Add(MapJsonObject(obj, source));
                        }
                    }
                }
                else
                {
                    list.Add(MapJsonObject(root, source));
                }
            }

            return list;
        }

        private static BankWebhookTransactionInput MapJsonObject(JObject obj, string source)
        {
            string txId = FirstString(obj, "transactionId", "maGiaoDichNganHang", "referenceCode", "tid", "id");
            string receiver = FirstString(obj, "accountNumber", "soTaiKhoanNhan", "subAccount", "bankAccount");
            string content = FirstString(obj, "content", "description", "noiDungChuyenKhoan", "addInfo");
            string transferType = FirstString(obj, "transferType", "type", "loaiGiaoDich");
            decimal amount = FirstDecimal(obj, "transferAmount", "amount", "soTien");
            DateTime? txDate = FirstDate(obj, "transactionDate", "when", "ngayGiaoDich");

            return new BankWebhookTransactionInput
            {
                TransactionId = txId,
                ReceiverAccount = receiver,
                Amount = amount,
                Content = content,
                TransferType = transferType,
                TransactionDate = txDate,
                RawPayload = obj.ToString(Newtonsoft.Json.Formatting.None),
                Source = source
            };
        }

        private WebhookProcessResult HandlePackageOrderPayment(
            NhatKyWebhookNganHang log,
            CauHinhNganHangHeThong bank,
            string orderCode,
            BankWebhookTransactionInput input)
        {
            log.LoaiThamChieu = "DonMuaGoi";
            log.MaThamChieu = orderCode;

            using (var tx = _saasDb.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var order = _saasDb.DonMuaGoi
                    .Include(x => x.GoiDichVu)
                    .FirstOrDefault(x => x.MaDonHang == orderCode);

                if (order == null)
                {
                    log.TrangThaiXuLy = "ChoDoiSoat";
                    log.ThongBaoXuLy = "Không tìm thấy đơn mua gói " + orderCode + ".";
                    log.NgayXuLy = DateTime.Now;
                    _saasDb.NhatKyWebhookNganHang.Add(log);
                    _saasDb.SaveChanges();
                    tx.Commit();
                    return BuildResult(log, true);
                }

                log.DoiTuongId = order.Id;

                if (order.TrangThai == "DaThanhToan")
                {
                    log.TrangThaiXuLy = "TrungLap";
                    log.ThongBaoXuLy = "Đơn mua gói đã được thanh toán trước đó.";
                    log.NgayXuLy = DateTime.Now;
                    _saasDb.NhatKyWebhookNganHang.Add(log);
                    _saasDb.SaveChanges();
                    tx.Commit();
                    return BuildResult(log, true, true);
                }

                if (bank != null && !string.IsNullOrWhiteSpace(bank.SoTaiKhoanNhanTienGoi))
                {
                    string expectedAcc = NormalizeAccount(bank.SoTaiKhoanNhanTienGoi);
                    string actualAcc = NormalizeAccount(input.ReceiverAccount);
                    if (!string.IsNullOrWhiteSpace(actualAcc) &&
                        !string.Equals(expectedAcc, actualAcc, StringComparison.OrdinalIgnoreCase))
                    {
                        log.TrangThaiXuLy = "ChoDoiSoat";
                        log.ThongBaoXuLy = "Số tài khoản nhận không khớp tài khoản thu phí gói của nền tảng.";
                        log.NgayXuLy = DateTime.Now;
                        _saasDb.NhatKyWebhookNganHang.Add(log);
                        _saasDb.SaveChanges();
                        tx.Commit();
                        return BuildResult(log, true);
                    }
                }

                if (input.Amount < order.SoTien)
                {
                    log.TrangThaiXuLy = "ChoDoiSoat";
                    log.ThongBaoXuLy = string.Format(
                        "Số tiền chuyển ({0:N0} ₫) nhỏ hơn số tiền đơn hàng ({1:N0} ₫).",
                        input.Amount,
                        order.SoTien);
                    log.NgayXuLy = DateTime.Now;
                    _saasDb.NhatKyWebhookNganHang.Add(log);
                    _saasDb.SaveChanges();
                    tx.Commit();
                    return BuildResult(log, true);
                }

                var now = DateTime.Now;
                var existingSamePlan = _saasDb.DangKyGoiChuTro
                    .Where(x =>
                        x.ChuTroId == order.ChuTroId &&
                        x.GoiDichVuId == order.GoiDichVuId &&
                        x.LoaiDangKy == "TraPhi" &&
                        x.TrangThai == "DangHieuLuc" &&
                        x.NgayKetThuc.HasValue &&
                        x.NgayKetThuc >= now)
                    .OrderByDescending(x => x.NgayKetThuc)
                    .FirstOrDefault();

                DangKyGoiChuTro sub;
                if (existingSamePlan != null)
                {
                    existingSamePlan.NgayKetThuc = existingSamePlan.NgayKetThuc.Value.AddMonths(order.SoThang);
                    existingSamePlan.SoThang += order.SoThang;
                    existingSamePlan.GiaDaMua += order.SoTien;
                    existingSamePlan.NgayCapNhat = now;
                    existingSamePlan.GhiChu = "Gia hạn qua đơn " + order.MaDonHang;
                    sub = existingSamePlan;
                }
                else
                {
                    // Hủy hiệu lực gói dùng thử / gói cũ thấp hơn đang hoạt động
                    var otherActives = _saasDb.DangKyGoiChuTro
                        .Where(x =>
                            x.ChuTroId == order.ChuTroId &&
                            (x.TrangThai == "DangHieuLuc" || x.TrangThai == "DangDungThu"))
                        .ToList();

                    foreach (var other in otherActives)
                    {
                        other.TrangThai = "HetHan";
                        other.NgayCapNhat = now;
                        other.GhiChu = (other.GhiChu ?? string.Empty) + " (Thay thế bởi " + order.MaDonHang + ")";
                    }

                    sub = new DangKyGoiChuTro
                    {
                        ChuTroId = order.ChuTroId,
                        GoiDichVuId = order.GoiDichVuId,
                        SoThang = order.SoThang,
                        LoaiDangKy = "TraPhi",
                        SoPhongToiDa = order.GoiDichVu.SoPhongToiDa,
                        GiaDaMua = order.SoTien,
                        NgayBatDau = now,
                        NgayKetThuc = now.AddMonths(order.SoThang),
                        TrangThai = "DangHieuLuc",
                        DaSuDungDungThu = false,
                        GhiChu = "Kích hoạt tự động qua webhook đơn " + order.MaDonHang,
                        NgayTao = now
                    };
                    _saasDb.DangKyGoiChuTro.Add(sub);
                    _saasDb.SaveChanges();
                }

                order.TrangThai = "DaThanhToan";
                order.MaGiaoDichNganHang = log.MaGiaoDichNganHang;
                order.NgayThanhToan = input.TransactionDate ?? now;
                order.DangKyGoiId = sub.Id;

                log.TrangThaiXuLy = "DaXuLy";
                log.ThongBaoXuLy = "Đã kích hoạt " + order.GoiDichVu.TenGoi + " (" + order.SoThang + " tháng) cho chủ trọ.";
                log.NgayXuLy = now;
                _saasDb.NhatKyWebhookNganHang.Add(log);

                _saasDb.SaveChanges();
                tx.Commit();

                SendOwnerPackageNotification(order.ChuTroId, order, sub);
                return BuildResult(log, true);
            }
        }

        private WebhookProcessResult HandleInvoicePayment(
            NhatKyWebhookNganHang log,
            CauHinhNganHangHeThong bank,
            string invoiceCode,
            BankWebhookTransactionInput input)
        {
            log.LoaiThamChieu = "HoaDon";
            log.MaThamChieu = invoiceCode;

            using (var tx = _db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var invoice = _db.HoaDon
                    .Include("Phong.Tang.DayTro.KhuTro.ChuTro")
                    .Include("HopDong.CuDan")
                    .Include("HopDong.HopDongThanhVien.CuDan")
                    .FirstOrDefault(x => x.MaHoaDon == invoiceCode);

                if (invoice == null)
                {
                    log.TrangThaiXuLy = "ChoDoiSoat";
                    log.ThongBaoXuLy = "Không tìm thấy hóa đơn " + invoiceCode + ".";
                    log.NgayXuLy = DateTime.Now;
                    SaveLogSafe(log);
                    return BuildResult(log, true);
                }

                log.DoiTuongId = invoice.Id;

                decimal remaining = invoice.TongThanhToan - invoice.DaThanhToan;
                if (remaining <= 0)
                {
                    log.TrangThaiXuLy = "TrungLap";
                    log.ThongBaoXuLy = "Hóa đơn đã được thanh toán đủ trước đó.";
                    log.NgayXuLy = DateTime.Now;
                    SaveLogSafe(log);
                    return BuildResult(log, true, true);
                }

                var owner = invoice.Phong.Tang.DayTro.KhuTro.ChuTro;
                var ownerAccount = owner == null
                    ? null
                    : _db.TaiKhoan.FirstOrDefault(x =>
                        x.Email == owner.Email &&
                        x.LoaiTaiKhoan == "ChuTro" &&
                        x.TrangThai);

                if (ownerAccount != null && bank != null && bank.BatBuocCungNganHang)
                {
                    var linked = _saasDb.TaiKhoanNganHang
                        .Where(x =>
                            x.TaiKhoanId == ownerAccount.Id &&
                            x.TrangThai &&
                            x.MaNganHang == bank.MaNganHang)
                        .OrderByDescending(x => x.LaMacDinh)
                        .FirstOrDefault();

                    string actualAcc = NormalizeAccount(input.ReceiverAccount);
                    if (linked != null &&
                        !string.IsNullOrWhiteSpace(actualAcc) &&
                        !string.Equals(NormalizeAccount(linked.SoTaiKhoan), actualAcc, StringComparison.OrdinalIgnoreCase))
                    {
                        log.TrangThaiXuLy = "ChoDoiSoat";
                        log.ThongBaoXuLy = "Số tài khoản nhận tiền không khớp tài khoản ngân hàng đã liên kết của chủ trọ.";
                        log.NgayXuLy = DateTime.Now;
                        SaveLogSafe(log);
                        return BuildResult(log, true);
                    }
                }

                if (_db.ThanhToan.Any(x => x.MaGiaoDichNganHang == log.MaGiaoDichNganHang))
                {
                    log.TrangThaiXuLy = "TrungLap";
                    log.ThongBaoXuLy = "Mã giao dịch ngân hàng đã tồn tại trong bảng ThanhToan.";
                    log.NgayXuLy = DateTime.Now;
                    SaveLogSafe(log);
                    return BuildResult(log, true, true);
                }

                decimal appliedAmount = Math.Min(input.Amount, remaining);
                var now = DateTime.Now;

                var payment = new ThanhToan
                {
                    MaGiaoDich = "WH-" + Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant(),
                    TaiKhoanId = ownerAccount != null ? (long?)ownerAccount.Id : null,
                    SoTien = appliedAmount,
                    PhuongThuc = "VietQR",
                    MaGiaoDichNganHang = log.MaGiaoDichNganHang,
                    NgayThanhToan = input.TransactionDate ?? now,
                    TrangThai = "ThanhCong",
                    GhiChu = "Tự động đối soát từ " + log.NguonDuLieu + ": " + invoiceCode,
                    NgayTao = now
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
                    TieuDe = "Đã nhận thanh toán hóa đơn " + invoice.MaHoaDon,
                    NoiDung = string.Format(
                        "Hệ thống tự động ghi nhận {0:N0} ₫ cho hóa đơn phòng {1} (Mã GD: {2}). Trạng thái: {3}.",
                        appliedAmount,
                        invoice.Phong.MaPhong,
                        log.MaGiaoDichNganHang,
                        invoice.TrangThai == "DaThanhToan" ? "Đã thanh toán đủ" : "Thanh toán một phần"),
                    LoaiThongBao = "ThanhToan",
                    KhuTroId = invoice.Phong.Tang.DayTro.KhuTroId,
                    NguoiTao = ownerAccount != null ? (long?)ownerAccount.Id : null,
                    LoaiDoiTuongThamChieu = "HoaDon",
                    DoiTuongThamChieuId = invoice.Id,
                    NgayTao = now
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
                if (ownerAccount != null)
                {
                    recipients.Add(ownerAccount.Id);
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

                log.TrangThaiXuLy = "DaXuLy";
                log.ThongBaoXuLy = string.Format(
                    "Đã gạch nợ {0:N0} ₫ cho hóa đơn {1} (trạng thái mới: {2}).",
                    appliedAmount,
                    invoice.MaHoaDon,
                    invoice.TrangThai);
                log.NgayXuLy = now;
                SaveLogSafe(log);
                return BuildResult(log, true);
            }
        }

        private void SendOwnerPackageNotification(long ownerId, DonMuaGoi order, DangKyGoiChuTro sub)
        {
            try
            {
                var owner = _db.ChuTro.FirstOrDefault(x => x.Id == ownerId);
                if (owner == null || string.IsNullOrWhiteSpace(owner.Email))
                {
                    return;
                }

                var ownerAccount = _db.TaiKhoan.FirstOrDefault(x =>
                    x.Email == owner.Email &&
                    x.LoaiTaiKhoan == "ChuTro" &&
                    x.TrangThai);
                if (ownerAccount == null)
                {
                    return;
                }

                var notification = new ThongBao
                {
                    TieuDe = "Kích hoạt gói sử dụng thành công",
                    NoiDung = string.Format(
                        "Đơn hàng {0} ({1:N0} ₫) đã được xác nhận. Gói {2} có hiệu lực đến {3}.",
                        order.MaDonHang,
                        order.SoTien,
                        order.GoiDichVu.TenGoi,
                        sub.NgayKetThuc.HasValue ? sub.NgayKetThuc.Value.ToString("dd/MM/yyyy") : "không giới hạn"),
                    LoaiThongBao = "GoiDichVu",
                    NguoiTao = ownerAccount.Id,
                    LoaiDoiTuongThamChieu = "DonMuaGoi",
                    DoiTuongThamChieuId = order.Id,
                    NgayTao = DateTime.Now
                };
                _db.ThongBao.Add(notification);
                _db.SaveChanges();

                _db.NguoiNhanThongBao.Add(new NguoiNhanThongBao
                {
                    ThongBaoId = notification.Id,
                    TaiKhoanId = ownerAccount.Id,
                    DaDoc = false
                });
                _db.SaveChanges();
            }
            catch
            {
                // Khong lam fail webhook khi chi loi gui thong bao phu
            }
        }

        private void SaveLogSafe(NhatKyWebhookNganHang log)
        {
            try
            {
                _saasDb.NhatKyWebhookNganHang.Add(log);
                _saasDb.SaveChanges();
            }
            catch
            {
                // Tranh exception neu trung unique key do race condition
            }
        }

        private static WebhookProcessResult BuildResult(
            NhatKyWebhookNganHang log,
            bool success,
            bool isDuplicate = false)
        {
            return new WebhookProcessResult
            {
                Success = success,
                IsDuplicate = isDuplicate,
                Status = log.TrangThaiXuLy,
                Message = log.ThongBaoXuLy,
                ReferenceType = log.LoaiThamChieu,
                ReferenceCode = log.MaThamChieu,
                ReferenceId = log.DoiTuongId
            };
        }

        private static string NormalizeAccount(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            return value.Trim().Replace(" ", "").Replace("-", "");
        }

        private static string Truncate(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }

            return value.Length <= maxLength ? value : value.Substring(0, maxLength);
        }

        private static string FirstString(JObject obj, params string[] keys)
        {
            foreach (var key in keys)
            {
                var prop = obj.Property(key, StringComparison.OrdinalIgnoreCase);
                if (prop != null && prop.Value != null && prop.Value.Type != JTokenType.Null)
                {
                    var text = prop.Value.ToString().Trim();
                    if (!string.IsNullOrEmpty(text))
                    {
                        return text;
                    }
                }
            }

            return null;
        }

        private static decimal FirstDecimal(JObject obj, params string[] keys)
        {
            foreach (var key in keys)
            {
                var prop = obj.Property(key, StringComparison.OrdinalIgnoreCase);
                if (prop != null && prop.Value != null && prop.Value.Type != JTokenType.Null)
                {
                    decimal value;
                    if (decimal.TryParse(
                        prop.Value.ToString(),
                        System.Globalization.NumberStyles.Number,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out value))
                    {
                        return value;
                    }
                }
            }

            return 0m;
        }

        private static DateTime? FirstDate(JObject obj, params string[] keys)
        {
            foreach (var key in keys)
            {
                var prop = obj.Property(key, StringComparison.OrdinalIgnoreCase);
                if (prop != null && prop.Value != null && prop.Value.Type != JTokenType.Null)
                {
                    DateTime dt;
                    if (DateTime.TryParse(prop.Value.ToString(), out dt))
                    {
                        return dt;
                    }
                }
            }

            return null;
        }
    }
}
