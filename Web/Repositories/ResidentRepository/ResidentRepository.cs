using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using Web.Helpers;
using Web.Models;
using Web.Models.ViewModel;
using Web.Services.SubscriptionService;

namespace Web.Repositories.ResidentRepository
{
    public class ResidentRepository : IResidentRepository
    {
        private readonly QuanLyPhongTroEntities _db;
        private readonly ISubscriptionService _subscriptionService;

        public ResidentRepository(
            QuanLyPhongTroEntities db,
            ISubscriptionService subscriptionService)
        {
            _db = db;
            _subscriptionService = subscriptionService;
        }

        public ResidentDashboardViewModel GetDashboard(string username, int month, int year)
        {
            var account = _db.TaiKhoan.FirstOrDefault(x =>
                x.TenDangNhap == username &&
                x.TrangThai &&
                x.LoaiTaiKhoan == "CuDan");
            if (account == null)
            {
                return null;
            }

            var resident = _db.CuDan.FirstOrDefault(x =>
                x.TaiKhoanId == account.Id && x.TrangThai);
            if (resident == null)
            {
                return null;
            }

            var today = DateTime.Today;
            NormalizeInvoicePeriod(ref month, ref year);
            var currentContracts = _db.HopDong
                .Include("Phong.Tang.DayTro.KhuTro")
                .Where(x =>
                    x.TrangThai == "DangHieuLuc" &&
                    x.NgayBatDau <= today &&
                    x.NgayKetThuc >= today &&
                    (x.CuDanDaiDienId == resident.Id ||
                     x.HopDongThanhVien.Any(m =>
                         m.CuDanId == resident.Id &&
                         m.TrangThai &&
                         m.NgayBatDau <= today &&
                         (!m.NgayKetThuc.HasValue || m.NgayKetThuc >= today))))
                .OrderByDescending(x => x.NgayBatDau)
                .ToList();
            var contractIds = _db.HopDong
                .Where(x =>
                    x.CuDanDaiDienId == resident.Id ||
                    x.HopDongThanhVien.Any(m => m.CuDanId == resident.Id))
                .Select(x => x.Id)
                .ToList();
            var residentContracts = _db.HopDong
                .Include("Phong.Tang.DayTro.KhuTro")
                .Include("CuDan")
                .Include("HopDongThanhVien.CuDan")
                .Where(x =>
                    x.CuDanDaiDienId == resident.Id ||
                    x.HopDongThanhVien.Any(m => m.CuDanId == resident.Id))
                .OrderByDescending(x => x.NgayBatDau)
                .Take(50)
                .ToList();
            var currentRoomContracts = currentContracts
                .GroupBy(x => x.PhongId)
                .Select(x => x.First())
                .ToList();
            var roomIds = currentRoomContracts
                .Select(x => x.PhongId)
                .ToList();
            var propertyIds = currentRoomContracts
                .Select(x => x.Phong.Tang.DayTro.KhuTroId)
                .Distinct()
                .ToList();
            var roomPrices = _db.DichVuPhong
                .Include("DichVu")
                .Where(x =>
                    roomIds.Contains(x.PhongId) &&
                    x.TrangThai &&
                    x.NgayBatDau <= today &&
                    (!x.NgayKetThuc.HasValue || x.NgayKetThuc >= today) &&
                    x.DichVu.TrangThai)
                .ToList();
            var propertyPrices = _db.BangGiaDichVu
                .Include("DichVu")
                .Where(x =>
                    propertyIds.Contains(x.KhuTroId) &&
                    x.TrangThai &&
                    x.TuNgay <= today &&
                    (!x.DenNgay.HasValue || x.DenNgay >= today) &&
                    x.DichVu.TrangThai)
                .ToList();
            var serviceRates = new System.Collections.Generic.List<ResidentServicePriceViewModel>();
            foreach (var contract in currentRoomContracts)
            {
                var roomOverrides = roomPrices
                    .Where(x => x.PhongId == contract.PhongId)
                    .GroupBy(x => x.DichVuId)
                    .Select(x => x.OrderByDescending(price => price.NgayBatDau).First())
                    .ToList();
                foreach (var price in roomOverrides)
                {
                    serviceRates.Add(new ResidentServicePriceViewModel
                    {
                        MaDichVu = price.DichVu.MaDichVu,
                        TenDichVu = price.DichVu.TenDichVu,
                        LoaiTinhPhi = price.DichVu.LoaiTinhPhi,
                        DonViTinh = price.DichVu.DonViTinh,
                        TenKhuTro = contract.Phong.Tang.DayTro.KhuTro.TenKhuTro,
                        MaPhong = contract.Phong.MaPhong,
                        DonGia = price.DonGia,
                        LaGiaRiengPhong = true
                    });
                }

                var overriddenServiceIds = roomOverrides
                    .Select(x => x.DichVuId)
                    .ToList();
                foreach (var price in propertyPrices
                    .Where(x =>
                        x.KhuTroId == contract.Phong.Tang.DayTro.KhuTroId &&
                        !overriddenServiceIds.Contains(x.DichVuId))
                    .GroupBy(x => x.DichVuId)
                    .Select(x => x.OrderByDescending(rate => rate.TuNgay).First()))
                {
                    serviceRates.Add(new ResidentServicePriceViewModel
                    {
                        MaDichVu = price.DichVu.MaDichVu,
                        TenDichVu = price.DichVu.TenDichVu,
                        LoaiTinhPhi = price.DichVu.LoaiTinhPhi,
                        DonViTinh = price.DichVu.DonViTinh,
                        TenKhuTro = contract.Phong.Tang.DayTro.KhuTro.TenKhuTro,
                        MaPhong = contract.Phong.MaPhong,
                        DonGia = price.DonGia,
                        LaGiaRiengPhong = false
                    });
                }
            }
            var currentRoom = currentContracts.FirstOrDefault();

            var invoices = _db.HoaDon
                .Include("ChiTietHoaDon.DichVu")
                .Include("Phong.Tang.DayTro.KhuTro")
                .Include("HopDong.Phong.Tang.DayTro.KhuTro.ChuTro")
                .Include("PhanBoThanhToan.ThanhToan")
                .Where(x => contractIds.Contains(x.HopDongId));
            invoices = FilterInvoices(invoices, month, year);
            var invoiceList = invoices
                .OrderByDescending(x => x.NgayLap)
                .ToList();
            var ownerEmails = invoices
                .Select(x => x.HopDong.Phong.Tang.DayTro.KhuTro.ChuTro.Email)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .ToList();
            var bankAccounts = _db.TaiKhoanNganHang
                .Include("TaiKhoan")
                .Where(x =>
                    x.TrangThai &&
                    x.TaiKhoan.TrangThai &&
                    x.TaiKhoan.LoaiTaiKhoan == "ChuTro" &&
                    ownerEmails.Contains(x.TaiKhoan.Email))
                .OrderByDescending(x => x.LaMacDinh)
                .ThenBy(x => x.Id)
                .ToList()
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x.MaNganHang) &&
                    !string.IsNullOrWhiteSpace(x.SoTaiKhoan) &&
                    !string.IsNullOrWhiteSpace(x.TenChuTaiKhoan))
                .ToList();
            var pendingInvoiceIds = _db.PhanBoThanhToan
                .Where(x =>
                    contractIds.Contains(x.HoaDon.HopDongId) &&
                    x.ThanhToan.TrangThai == "ChoXacNhan")
                .Select(x => x.HoaDonId)
                .Distinct()
                .ToList();

            var dashboard = new ResidentDashboardViewModel
            {
                HoTen = resident.HoTen,
                TenDangNhap = account.TenDangNhap,
                InvoiceMonth = month,
                InvoiceYear = year,
                InvoiceYears = GetInvoiceYears(),
                YeuCauDoiMatKhau = account.YeuCauDoiMatKhau,
                CoHopDongHienTai = currentContracts.Count > 0,
                HopDong = residentContracts,
                LichSuHopDong = GetContractAuditHistory(residentContracts),
                LichSuCuTru = _db.LichSuCuTru
                    .Include("Phong.Tang.DayTro.KhuTro")
                    .Where(x => x.CuDanId == resident.Id)
                    .OrderByDescending(x => x.NgayVao)
                    .Take(50)
                    .ToList(),
                HoaDon = invoiceList.Select(x =>
                {
                    var bankAccount = FindBankAccount(bankAccounts, x);
                    string qrBank = bankAccount == null ? null : bankAccount.MaNganHang;
                    string qrAcc = bankAccount == null ? null : bankAccount.SoTaiKhoan;
                    string qrName = bankAccount == null ? null : bankAccount.TenChuTaiKhoan;
                    string qrBankName = bankAccount == null ? null : bankAccount.TenNganHang;

                    string mandatoryBankCode, mandatoryAccNum, mandatoryAccName;
                    if (_subscriptionService.GetOwnerBankAccountForQr(
                        x.HopDong.Phong.Tang.DayTro.KhuTro.ChuTroId,
                        out mandatoryBankCode,
                        out mandatoryAccNum,
                        out mandatoryAccName))
                    {
                        qrBank = mandatoryBankCode;
                        qrAcc = mandatoryAccNum;
                        qrName = mandatoryAccName;
                        if (string.IsNullOrWhiteSpace(qrBankName))
                        {
                            qrBankName = mandatoryBankCode;
                        }
                    }

                    return new ResidentInvoiceViewModel
                    {
                        HoaDon = x,
                        LichSuThanhToan = x.PhanBoThanhToan
                            .OrderByDescending(payment => payment.ThanhToan.NgayTao)
                            .Select(payment => new InvoicePaymentHistoryViewModel
                            {
                                ThanhToanId = payment.ThanhToan.Id,
                                SoTien = payment.SoTienPhanBo,
                                TrangThai = payment.ThanhToan.TrangThai,
                                NgayTao = payment.ThanhToan.NgayTao,
                                NgayThanhToan = payment.ThanhToan.NgayThanhToan,
                                CoChungTu = PaymentProofStorage.TryGetFileName(
                                    payment.ThanhToan.GhiChu,
                                    out var ignoredFileName)
                            })
                            .ToList(),
                        PaymentQrUrl = VietQrHelper.BuildQrUrl(
                            qrBank,
                            qrAcc,
                            qrName,
                            x.ConNo.GetValueOrDefault(),
                            x.MaHoaDon),
                        PaymentQrBankName = qrBankName,
                        PaymentQrBankCode = qrBank,
                        PaymentQrAccountNumber = qrAcc,
                        PaymentQrAccountName = qrName,
                        PaymentProofPending = pendingInvoiceIds.Contains(x.Id)
                    };
                }).ToList(),
                DichVuGia = serviceRates
                    .OrderBy(x => x.TenKhuTro)
                    .ThenBy(x => x.MaPhong)
                    .ThenBy(x => x.TenDichVu)
                    .ToList(),
                YeuCauSuaChua = _db.YeuCauSuaChua
                    .Include("Phong")
                    .Where(x => x.CuDanId == resident.Id)
                    .OrderByDescending(x => x.NgayTao)
                    .Take(30)
                    .ToList(),
                DangKyKhach = _db.DangKyKhach
                    .Include("Phong")
                    .Where(x => x.CuDanId == resident.Id)
                    .OrderByDescending(x => x.ThoiGianDuKienDen)
                    .Take(30)
                    .ToList(),
                ThongBao = GetNotifications(account.Id),
                SoThongBaoChuaDoc = _db.NguoiNhanThongBao.Count(x =>
                    x.TaiKhoanId == account.Id && !x.DaDoc)
            };

            if (currentRoom != null)
            {
                dashboard.TenPhong = currentRoom.Phong.MaPhong;
                dashboard.TenDayTro = currentRoom.Phong.Tang.DayTro.TenDayTro;
                dashboard.TenKhuTro = currentRoom.Phong.Tang.DayTro.KhuTro.TenKhuTro;
            }

            return dashboard;
        }

        public string SubmitInvoicePaymentProof(
            string username,
            long invoiceId,
            string proofFileName)
        {
            if (!PaymentProofStorage.IsValidFileName(proofFileName))
            {
                return "Chứng từ thanh toán không hợp lệ.";
            }

            var account = _db.TaiKhoan.FirstOrDefault(x =>
                x.TenDangNhap == username &&
                x.TrangThai &&
                x.LoaiTaiKhoan == "CuDan");
            var resident = account == null
                ? null
                : _db.CuDan.FirstOrDefault(x =>
                    x.TaiKhoanId == account.Id && x.TrangThai);
            if (account == null || resident == null)
            {
                return "Phiên đăng nhập không hợp lệ. Vui lòng đăng nhập lại.";
            }

            using (var transaction = _db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var invoice = _db.HoaDon
                    .Include("HopDong.Phong.Tang.DayTro.KhuTro.ChuTro")
                    .FirstOrDefault(x =>
                        x.Id == invoiceId &&
                        (x.HopDong.CuDanDaiDienId == resident.Id ||
                         x.HopDong.HopDongThanhVien.Any(m => m.CuDanId == resident.Id)));
                if (invoice == null)
                {
                    return "Không tìm thấy hóa đơn trong hồ sơ cư trú của bạn.";
                }

                if (invoice.ConNo.GetValueOrDefault() <= 0)
                {
                    return "Hóa đơn này đã được thanh toán.";
                }

                if (_db.PhanBoThanhToan.Any(x =>
                    x.HoaDonId == invoiceId &&
                    x.ThanhToan.TrangThai == "ChoXacNhan"))
                {
                    return "Chứng từ cho hóa đơn này đang chờ chủ trọ xác nhận.";
                }

                var ownerEmail = invoice.HopDong.Phong.Tang.DayTro.KhuTro.ChuTro.Email;
                var ownerAccount = _db.TaiKhoan.FirstOrDefault(x =>
                    x.Email == ownerEmail &&
                    x.LoaiTaiKhoan == "ChuTro" &&
                    x.TrangThai);
                if (ownerAccount == null)
                {
                    return "Không tìm thấy tài khoản chủ trọ để nhận yêu cầu thanh toán.";
                }

                var bankAccount = _db.TaiKhoanNganHang
                    .Where(x => x.TaiKhoanId == ownerAccount.Id && x.TrangThai)
                    .OrderByDescending(x => x.LaMacDinh)
                    .ThenBy(x => x.Id)
                    .ToList()
                    .FirstOrDefault(x =>
                        !string.IsNullOrWhiteSpace(x.MaNganHang) &&
                        !string.IsNullOrWhiteSpace(x.SoTaiKhoan) &&
                        !string.IsNullOrWhiteSpace(x.TenChuTaiKhoan));
                if (bankAccount == null)
                {
                    return "Chủ trọ chưa cấu hình tài khoản ngân hàng đang hoạt động.";
                }

                var payment = new ThanhToan
                {
                    MaGiaoDich = "PAY-" + Guid.NewGuid().ToString("N"),
                    TaiKhoanId = account.Id,
                    SoTien = invoice.ConNo.Value,
                    PhuongThuc = "VietQR",
                    TrangThai = "ChoXacNhan",
                    // The private App_Data filename is stored with a marker in the existing note column.
                    GhiChu = PaymentProofStorage.BuildPaymentNote(proofFileName),
                    NgayTao = DateTime.Now
                };
                _db.ThanhToan.Add(payment);
                _db.SaveChanges();

                _db.PhanBoThanhToan.Add(new PhanBoThanhToan
                {
                    ThanhToanId = payment.Id,
                    HoaDonId = invoice.Id,
                    SoTienPhanBo = invoice.ConNo.Value
                });
                _db.SaveChanges();
                _db.NhatKyHeThong.Add(new NhatKyHeThong
                {
                    TaiKhoanId = account.Id,
                    TenBang = "HoaDon",
                    IdBanGhi = invoice.Id,
                    HanhDong = "GuiChungTuThanhToan",
                    DuLieuCu = invoice.TrangThai,
                    DuLieuMoi = "ChoXacNhan; SoTien=" +
                        invoice.ConNo.Value.ToString("0.##") +
                        "; MaGiaoDich=" + payment.MaGiaoDich,
                    ThoiGian = DateTime.Now
                });
                _db.SaveChanges();

                var notification = new ThongBao
                {
                    TieuDe = "Cư dân gửi chứng từ thanh toán",
                    NoiDung = resident.HoTen + " đã gửi chứng từ cho hóa đơn " +
                        invoice.MaHoaDon + " · Phòng " + invoice.HopDong.Phong.MaPhong +
                        ". Vui lòng kiểm tra và xác nhận khoản thanh toán.",
                    LoaiThongBao = "ThanhToan",
                    KhuTroId = invoice.HopDong.Phong.Tang.DayTro.KhuTroId,
                    NguoiTao = account.Id,
                    LoaiDoiTuongThamChieu = "ThanhToan",
                    DoiTuongThamChieuId = payment.Id,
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
                transaction.Commit();
            }

            return null;
        }

        public string GetInvoicePaymentProofFileName(string username, long paymentId)
        {
            var account = _db.TaiKhoan.FirstOrDefault(x =>
                x.TenDangNhap == username &&
                x.TrangThai &&
                x.LoaiTaiKhoan == "CuDan");
            var resident = account == null
                ? null
                : _db.CuDan.FirstOrDefault(x =>
                    x.TaiKhoanId == account.Id && x.TrangThai);
            if (resident == null)
            {
                return null;
            }

            var payment = _db.ThanhToan
                .Include("PhanBoThanhToan.HoaDon.HopDong")
                .FirstOrDefault(x =>
                    x.Id == paymentId &&
                    (x.TrangThai == "ChoXacNhan" || x.TrangThai == "ThanhCong") &&
                    x.PhanBoThanhToan.Any(allocation =>
                        allocation.HoaDon.HopDong.CuDanDaiDienId == resident.Id ||
                        allocation.HoaDon.HopDong.HopDongThanhVien.Any(member =>
                            member.CuDanId == resident.Id)));
            string fileName;
            return payment != null &&
                PaymentProofStorage.TryGetFileName(payment.GhiChu, out fileName)
                    ? fileName
                    : null;
        }

        public bool CreateRepairRequest(string username, CreateRepairRequestViewModel model)
        {
            var resident = GetResidentWithActiveRoom(username);
            if (resident == null)
            {
                return false;
            }

            var contract = GetCurrentContract(resident.Id);
            if (contract == null)
            {
                return false;
            }

            var request = new YeuCauSuaChua
            {
                MaYeuCau = "RC-" + Guid.NewGuid().ToString("N"),
                PhongId = contract.PhongId,
                CuDanId = resident.Id,
                TieuDe = model.TieuDe.Trim(),
                NoiDung = model.NoiDung.Trim(),
                MucDoUuTien = model.MucDoUuTien,
                TrangThai = "ChoTiepNhan",
                NgayTao = DateTime.Now
            };
            using (var transaction = _db.Database.BeginTransaction())
            {
                _db.YeuCauSuaChua.Add(request);
                _db.SaveChanges();
                _db.LichSuSuaChua.Add(new LichSuSuaChua
                {
                    YeuCauSuaChuaId = request.Id,
                    TrangThaiMoi = request.TrangThai,
                    NoiDung = "Cư dân gửi yêu cầu sửa chữa.",
                    NgayCapNhat = DateTime.Now
                });
                _db.SaveChanges();
                transaction.Commit();
            }
            return true;
        }

        public bool RegisterGuest(string username, RegisterGuestViewModel model)
        {
            var resident = GetResidentWithActiveRoom(username);
            if (resident == null)
            {
                return false;
            }

            var contract = GetCurrentContract(resident.Id);
            if (contract == null)
            {
                return false;
            }

            _db.DangKyKhach.Add(new DangKyKhach
            {
                PhongId = contract.PhongId,
                CuDanId = resident.Id,
                TenKhach = model.TenKhach.Trim(),
                SoDienThoai = Clean(model.SoDienThoai),
                SoCCCD = Clean(model.SoCCCD),
                SoLuongKhach = model.SoLuongKhach,
                ThoiGianDuKienDen = model.ThoiGianDuKienDen,
                ThoiGianDuKienVe = model.ThoiGianDuKienVe,
                GhiChu = Clean(model.GhiChu),
                TrangThai = "ChoDuyet"
            });
            _db.SaveChanges();
            return true;
        }

        private CuDan GetResidentWithActiveRoom(string username)
        {
            var account = _db.TaiKhoan.FirstOrDefault(x =>
                x.TenDangNhap == username &&
                x.TrangThai &&
                x.LoaiTaiKhoan == "CuDan");
            return account == null
                ? null
                : _db.CuDan.FirstOrDefault(x =>
                    x.TaiKhoanId == account.Id && x.TrangThai);
        }

        private HopDong GetCurrentContract(long residentId)
        {
            var today = DateTime.Today;
            return _db.HopDong
                .Where(x =>
                    x.TrangThai == "DangHieuLuc" &&
                    x.NgayBatDau <= today &&
                    x.NgayKetThuc >= today &&
                    (x.CuDanDaiDienId == residentId ||
                     x.HopDongThanhVien.Any(m =>
                         m.CuDanId == residentId &&
                         m.TrangThai &&
                         m.NgayBatDau <= today &&
                         (!m.NgayKetThuc.HasValue || m.NgayKetThuc >= today))))
                .OrderByDescending(x => x.NgayBatDau)
                .FirstOrDefault();
        }

        private System.Collections.Generic.IList<NguoiNhanThongBao> GetNotifications(long accountId)
        {
            return _db.NguoiNhanThongBao
                .Include("ThongBao")
                .Where(x => x.TaiKhoanId == accountId)
                .OrderByDescending(x => x.ThongBao.NgayTao)
                .Take(20)
                .ToList();
        }

        private IList<ContractAuditViewModel> GetContractAuditHistory(
            IList<HopDong> contracts)
        {
            var contractIds = contracts.Select(x => x.Id).ToList();
            if (contractIds.Count == 0)
            {
                return new System.Collections.Generic.List<ContractAuditViewModel>();
            }

            var contractsById = contracts.ToDictionary(x => x.Id);
            return _db.NhatKyHeThong
                .Where(x =>
                    x.TenBang == "HopDong" &&
                    x.IdBanGhi.HasValue &&
                    contractIds.Contains(x.IdBanGhi.Value))
                .OrderByDescending(x => x.ThoiGian)
                .Take(100)
                .ToList()
                .Select(x => new ContractAuditViewModel
                {
                    HopDongId = x.IdBanGhi.Value,
                    MaHopDong = contractsById[x.IdBanGhi.Value].MaHopDong,
                    HanhDong = x.HanhDong,
                    DuLieuCu = x.DuLieuCu,
                    DuLieuMoi = x.DuLieuMoi,
                    ThoiGian = x.ThoiGian
                })
                .ToList();
        }

        private static IQueryable<HoaDon> FilterInvoices(
            IQueryable<HoaDon> invoices,
            int month,
            int year)
        {
            if (year > 0 && month > 0)
            {
                var start = new DateTime(year, month, 1);
                var end = start.AddMonths(1);
                return invoices.Where(x => x.NgayLap >= start && x.NgayLap < end);
            }

            if (year > 0)
            {
                var start = new DateTime(year, 1, 1);
                var end = start.AddYears(1);
                return invoices.Where(x => x.NgayLap >= start && x.NgayLap < end);
            }

            return month > 0
                ? invoices.Where(x => x.NgayLap.Month == month)
                : invoices;
        }

        private static void NormalizeInvoicePeriod(ref int month, ref int year)
        {
            if (month < 0 || month > 12)
            {
                month = 0;
            }

            if (year < 2020 || year > DateTime.Today.Year)
            {
                year = 0;
            }
        }

        private static IList<int> GetInvoiceYears()
        {
            return Enumerable.Range(2020, DateTime.Today.Year - 2019)
                .Reverse()
                .ToList();
        }

        private static TaiKhoanNganHang FindBankAccount(
            System.Collections.Generic.IList<TaiKhoanNganHang> bankAccounts,
            HoaDon invoice)
        {
            var ownerEmail = invoice.HopDong.Phong.Tang.DayTro.KhuTro.ChuTro.Email;
            return bankAccounts.FirstOrDefault(x =>
                string.Equals(
                    x.TaiKhoan.Email,
                    ownerEmail,
                    StringComparison.OrdinalIgnoreCase));
        }

        private static string Clean(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
