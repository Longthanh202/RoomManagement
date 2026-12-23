using System;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Web.Helpers;
using Web.Models;
using Web.Models.ViewModel;
using Web.Repositories.OwnerRepository;
using Web.Services.OwnerService;
using Web.Services.PaymentWebhookService;
using Web.Services.SubscriptionService;
using Web.Services.TaiKhoanService;

namespace Web.Controllers.Api
{
    public class OwnerMobileApiController : MobileApiBaseController
    {
        private static readonly string[] OwnerRoles = { "ChuTro" };

        private readonly IOwnerService _ownerService;
        private readonly IOwnerRepository _ownerRepository;
        private readonly ISubscriptionService _subscriptionService;
        private readonly IPaymentWebhookService _webhookService;

        public OwnerMobileApiController(
            ITaiKhoanService taiKhoanService,
            IOwnerService ownerService,
            IOwnerRepository ownerRepository,
            ISubscriptionService subscriptionService,
            IPaymentWebhookService webhookService)
            : base(taiKhoanService)
        {
            _ownerService = ownerService;
            _ownerRepository = ownerRepository;
            _subscriptionService = subscriptionService;
            _webhookService = webhookService;
        }

        private OwnerDashboardViewModel LoadDashboard(
            out TaiKhoan account,
            out ChuTro owner,
            out ActionResult error,
            int month = 0,
            int year = 0)
        {
            owner = null;
            account = Authenticate(OwnerRoles, false, out error);
            if (account == null)
            {
                return null;
            }

            owner = _ownerRepository.GetOwnerByUsername(account.TenDangNhap);
            if (owner == null)
            {
                error = Fail(403, "Vui lòng hoàn thiện hồ sơ chủ trọ trước khi sử dụng.", "OWNER_PROFILE_REQUIRED");
                return null;
            }

            var model = _ownerService.GetDashboard(account.TenDangNhap, month, year, GetWebhookUrl());
            if (model == null)
            {
                error = Fail(404, "Không tìm thấy dữ liệu chủ trọ.");
                return null;
            }

            return model;
        }

        [HttpGet]
        public ActionResult Dashboard()
        {
            TaiKhoan account;
            ChuTro owner;
            ActionResult error;
            var model = LoadDashboard(out account, out owner, out error);
            if (model == null) return error;

            var pendingContracts = model.HopDong
                .Where(x => x.TrangThai == "ChoDuyet")
                .Take(10)
                .Select(c => new
                {
                    id = c.Id,
                    maHopDong = c.MaHopDong,
                    tenCuDan = c.CuDan == null ? null : c.CuDan.HoTen,
                    maPhong = c.Phong == null ? null : c.Phong.MaPhong,
                    tenKhuTro = c.Phong == null ? null : c.Phong.Tang.DayTro.KhuTro.TenKhuTro,
                    ngayBatDau = c.NgayBatDau,
                    ngayKetThuc = c.NgayKetThuc,
                    giaThue = c.GiaThue,
                    trangThai = c.TrangThai,
                    trangThaiNhan = DisplayLabels.Status(c.TrangThai)
                })
                .ToList();

            return Ok(new
            {
                hoTenChuTro = model.HoTenChuTro,
                soKhuTro = model.SoKhuTro,
                soPhong = model.SoPhong,
                soPhongTrong = model.SoPhongTrong,
                soPhongDangSuDung = model.SoPhong - model.SoPhongTrong,
                soNhanVien = model.SoNhanVien,
                soCuDan = model.SoCuDan,
                soThongBaoChuaDoc = model.SoThongBaoChuaDoc,
                soThanhToanChoXacNhan = model.ThanhToanChoXacNhan == null ? 0 : model.ThanhToanChoXacNhan.Count,
                contractReminderEnabled = model.ContractReminderEnabled,
                goiSuDung = model.GoiSuDung == null ? null : new
                {
                    maGoi = model.GoiSuDung.MaGoi,
                    tenGoi = model.GoiSuDung.TenGoi,
                    loaiDangKy = model.GoiSuDung.LoaiDangKy,
                    trangThai = model.GoiSuDung.TrangThai,
                    soPhongHienTai = model.GoiSuDung.SoPhongHienTai,
                    soPhongToiDa = model.GoiSuDung.SoPhongToiDa,
                    ngayKetThuc = model.GoiSuDung.NgayKetThuc,
                    soNgayConLai = model.GoiSuDung.SoNgayConLai,
                    daSuDungDungThu = model.GoiSuDung.DaSuDungDungThu,
                    daHetHan = model.GoiSuDung.DaHetHan,
                    vuotGioiHanPhong = model.GoiSuDung.VuotGioiHanPhong
                },
                hopDongChoDuyet = pendingContracts
            });
        }

        [HttpGet]
        public ActionResult Properties()
        {
            TaiKhoan account;
            ChuTro owner;
            ActionResult error;
            var model = LoadDashboard(out account, out owner, out error);
            if (model == null) return error;

            var khuTroList = model.KhuTro.Select(k => new
            {
                id = k.Id,
                maKhuTro = k.MaKhuTro,
                tenKhuTro = k.TenKhuTro,
                diaChi = k.DiaChi,
                moTa = k.MoTa,
                trangThai = k.TrangThai,
                dayTro = k.DayTro.OrderBy(d => d.TenDayTro).Select(d => new
                {
                    id = d.Id,
                    maDayTro = d.MaDayTro,
                    tenDayTro = d.TenDayTro,
                    moTa = d.MoTa,
                    trangThai = d.TrangThai,
                    tang = d.Tang.OrderBy(t => t.SoTang).Select(t => new
                    {
                        id = t.Id,
                        soTang = t.SoTang,
                        tenTang = t.TenTang,
                        phong = t.Phong.OrderBy(p => p.MaPhong).Select(p => new
                        {
                            id = p.Id,
                            maPhong = p.MaPhong,
                            tenPhong = p.TenPhong,
                            dienTich = p.DienTich,
                            soNguoiToiDa = p.SoNguoiToiDa,
                            giaThue = p.GiaThue,
                            trangThai = p.TrangThai,
                            trangThaiNhan = DisplayLabels.Status(p.TrangThai),
                            moTa = p.MoTa
                        }).ToList()
                    }).ToList()
                }).ToList()
            }).ToList();

            var phongList = model.Phong.Select(p => new
            {
                id = p.Id,
                tangId = p.TangId,
                khuTroId = p.Tang.DayTro.KhuTroId,
                tenKhuTro = p.Tang.DayTro.KhuTro.TenKhuTro,
                tenDayTro = p.Tang.DayTro.TenDayTro,
                soTang = p.Tang.SoTang,
                maPhong = p.MaPhong,
                tenPhong = p.TenPhong,
                dienTich = p.DienTich,
                soNguoiToiDa = p.SoNguoiToiDa,
                giaThue = p.GiaThue,
                trangThai = p.TrangThai,
                trangThaiNhan = DisplayLabels.Status(p.TrangThai)
            }).ToList();

            return Ok(new { khuTro = khuTroList, phong = phongList });
        }

        [HttpPost]
        public ActionResult CreateKhuTro()
        {
            return ExecuteOwnerPost<CreateKhuTroViewModel>(
                (username, m) => _ownerService.CreateKhuTro(username, m),
                MessageCatalog.Get("02003"));
        }

        [HttpPost]
        public ActionResult CreateDayTro()
        {
            return ExecuteOwnerPost<CreateDayTroViewModel>(
                (username, m) => _ownerService.CreateDayTro(username, m),
                MessageCatalog.Get("02004"));
        }

        [HttpPost]
        public ActionResult CreateFloor()
        {
            return ExecuteOwnerPost<CreateFloorViewModel>(
                (username, m) => _ownerService.CreateFloor(username, m),
                MessageCatalog.Get("02005"));
        }

        [HttpPost]
        public ActionResult CreateRoom()
        {
            return ExecuteOwnerPost<CreateRoomViewModel>(
                (username, m) => _ownerService.CreateRoom(username, m),
                MessageCatalog.Get("02006"));
        }

        [HttpGet]
        public ActionResult Employees()
        {
            TaiKhoan account;
            ChuTro owner;
            ActionResult error;
            var model = LoadDashboard(out account, out owner, out error);
            if (model == null) return error;

            var items = model.NhanVien.Select(e => new
            {
                id = e.Id,
                maNhanVien = e.MaNhanVien,
                hoTen = e.HoTen,
                tenDangNhap = e.TaiKhoan == null ? null : e.TaiKhoan.TenDangNhap,
                email = e.Email,
                soDienThoai = e.SoDienThoai,
                chucVu = e.ChucVu,
                ngaySinh = e.NgaySinh,
                gioiTinh = e.GioiTinh,
                diaChi = e.DiaChi,
                ngayVaoLam = e.NgayVaoLam,
                trangThai = e.TrangThai && (e.TaiKhoan != null && e.TaiKhoan.TrangThai),
                khuTroPhuTrach = e.PhanCongNhanVien
                    .Where(a => a.NgayBatDau <= DateTime.Today && (!a.NgayKetThuc.HasValue || a.NgayKetThuc >= DateTime.Today))
                    .Select(a => new
                    {
                        khuTroId = a.KhuTroId,
                        tenKhuTro = a.KhuTro == null ? null : a.KhuTro.TenKhuTro,
                        ngayBatDau = a.NgayBatDau,
                        ghiChu = a.GhiChu
                    }).ToList()
            }).ToList();

            return Ok(items);
        }

        [HttpPost]
        public ActionResult CreateEmployee()
        {
            return ExecuteOwnerPost<CreateEmployeeViewModel>(
                (username, m) => _ownerService.CreateEmployee(username, m),
                MessageCatalog.Get("02007"));
        }

        [HttpPost]
        public ActionResult AssignEmployee()
        {
            return ExecuteOwnerPost<AssignEmployeeViewModel>(
                (username, m) => _ownerService.AssignEmployee(username, m),
                MessageCatalog.Get("02009"));
        }

        [HttpGet]
        public ActionResult Residents()
        {
            TaiKhoan account;
            ChuTro owner;
            ActionResult error;
            var model = LoadDashboard(out account, out owner, out error);
            if (model == null) return error;

            var items = model.CuDan.Select(r =>
            {
                var activeContract = model.HopDong.FirstOrDefault(x =>
                    x.TrangThai == "DangHieuLuc" &&
                    (x.CuDanDaiDienId == r.Id || x.HopDongThanhVien.Any(m => m.CuDanId == r.Id && m.TrangThai)));

                return new
                {
                    id = r.Id,
                    hoTen = r.HoTen,
                    tenDangNhap = r.TaiKhoan == null ? null : r.TaiKhoan.TenDangNhap,
                    email = r.Email,
                    soDienThoai = r.SoDienThoai,
                    soCCCD = r.SoCCCD,
                    ngaySinh = r.NgaySinh,
                    gioiTinh = r.GioiTinh,
                    diaChiThuongTru = r.DiaChiThuongTru,
                    trangThai = r.TrangThai,
                    maPhongHienTai = activeContract == null ? null : activeContract.Phong.MaPhong,
                    tenKhuTroHienTai = activeContract == null ? null : activeContract.Phong.Tang.DayTro.KhuTro.TenKhuTro,
                    hopDongIdHienTai = activeContract == null ? (long?)null : activeContract.Id
                };
            }).ToList();

            return Ok(items);
        }

        [HttpPost]
        public ActionResult CreateResident()
        {
            return ExecuteOwnerPost<CreateResidentViewModel>(
                (username, m) => _ownerService.CreateResident(username, m),
                MessageCatalog.Get("02008"));
        }

        [HttpGet]
        public ActionResult Contracts()
        {
            TaiKhoan account;
            ChuTro owner;
            ActionResult error;
            var model = LoadDashboard(out account, out owner, out error);
            if (model == null) return error;

            var items = model.HopDong.Select(c => new
            {
                id = c.Id,
                maHopDong = c.MaHopDong,
                phongId = c.PhongId,
                maPhong = c.Phong == null ? null : c.Phong.MaPhong,
                soNguoiToiDa = c.Phong == null ? 0 : c.Phong.SoNguoiToiDa,
                tenKhuTro = c.Phong == null ? null : c.Phong.Tang.DayTro.KhuTro.TenKhuTro,
                cuDanDaiDienId = c.CuDanDaiDienId,
                tenCuDanDaiDien = c.CuDan == null ? null : c.CuDan.HoTen,
                ngayBatDau = c.NgayBatDau,
                ngayKetThuc = c.NgayKetThuc,
                giaThue = c.GiaThue,
                tienCoc = c.TienCoc,
                ngayThanhToan = c.NgayThanhToan,
                chiSoDienDauKy = c.ChiSoDienDauKy,
                chiSoNuocDauKy = c.ChiSoNuocDauKy,
                soXeBanDau = c.SoXeBanDau,
                dieuKhoan = c.DieuKhoan,
                trangThai = c.TrangThai,
                trangThaiNhan = DisplayLabels.Status(c.TrangThai),
                thanhVien = c.HopDongThanhVien.Where(m => m.TrangThai).Select(m => new
                {
                    id = m.Id,
                    cuDanId = m.CuDanId,
                    hoTen = m.CuDan == null ? null : m.CuDan.HoTen,
                    loaiThanhVien = m.LoaiThanhVien,
                    laNguoiDaiDien = m.LaNguoiDaiDien,
                    ngayBatDau = m.NgayBatDau
                }).ToList()
            }).ToList();

            var audit = model.LichSuHopDong == null ? null : model.LichSuHopDong.Select(a => new
            {
                hopDongId = a.HopDongId,
                maHopDong = a.MaHopDong,
                hanhDong = a.HanhDong,
                hanhDongNhan = DisplayLabels.Action(a.HanhDong),
                duLieuCu = a.DuLieuCu,
                duLieuMoi = a.DuLieuMoi,
                thoiGian = a.ThoiGian
            }).ToList();

            return Ok(new { hopDong = items, lichSu = audit });
        }

        [HttpPost]
        public ActionResult UpdateContractStatus()
        {
            return ExecuteOwnerPost<UpdateContractStatusViewModel>(
                (username, m) => _ownerService.UpdateContractStatus(username, m),
                MessageCatalog.Get("02012"));
        }

        [HttpPost]
        public ActionResult AddRoomMember()
        {
            return ExecuteOwnerPost<AddRoomMemberViewModel>(
                (username, m) => _ownerService.AddRoomMember(username, m),
                MessageCatalog.Get("02010"));
        }

        [HttpPost]
        public ActionResult EndRoomMember()
        {
            return ExecuteOwnerPost<EndRoomMemberViewModel>(
                (username, m) => _ownerService.EndRoomMember(username, m),
                MessageCatalog.Get("02011"));
        }

        [HttpGet]
        public ActionResult OccupancyHistory()
        {
            TaiKhoan account;
            ChuTro owner;
            ActionResult error;
            var model = LoadDashboard(out account, out owner, out error);
            if (model == null) return error;

            var items = model.LichSuCuTru.Select(h => new
            {
                id = h.Id,
                cuDanId = h.CuDanId,
                tenCuDan = h.CuDan == null ? null : h.CuDan.HoTen,
                maPhong = h.Phong == null ? null : h.Phong.MaPhong,
                tenKhuTro = h.Phong == null ? null : h.Phong.Tang.DayTro.KhuTro.TenKhuTro,
                maHopDong = h.HopDong == null ? null : h.HopDong.MaHopDong,
                ngayVao = h.NgayVao,
                ngayRa = h.NgayRa,
                lyDo = h.LyDo
            }).ToList();

            return Ok(items);
        }

        [HttpGet]
        public ActionResult Services()
        {
            TaiKhoan account;
            ChuTro owner;
            ActionResult error;
            var model = LoadDashboard(out account, out owner, out error);
            if (model == null) return error;

            var items = model.DichVu.Select(s => new
            {
                id = s.Id,
                maDichVu = s.MaDichVu,
                tenDichVu = s.TenDichVu,
                loaiTinhPhi = s.LoaiTinhPhi,
                loaiTinhPhiNhan = DisplayLabels.BillingType(s.LoaiTinhPhi),
                donViTinh = s.DonViTinh,
                donViTinhNhan = DisplayLabels.Unit(s.DonViTinh),
                moTa = s.MoTa,
                bangGia = model.BangGiaDichVu
                    .Where(p => p.DichVuId == s.Id)
                    .Select(p => new
                    {
                        id = p.Id,
                        khuTroId = p.KhuTroId,
                        tenKhuTro = p.KhuTro == null ? null : p.KhuTro.TenKhuTro,
                        donGia = p.DonGia,
                        tuNgay = p.TuNgay,
                        denNgay = p.DenNgay,
                        trangThai = p.TrangThai
                    }).ToList()
            }).ToList();

            return Ok(items);
        }

        [HttpPost]
        public ActionResult CreateService()
        {
            return ExecuteOwnerPost<CreateServiceViewModel>(
                (username, m) => _ownerService.CreateService(username, m),
                MessageCatalog.Get("02013"));
        }

        [HttpPost]
        public ActionResult SetServicePrice()
        {
            return ExecuteOwnerPost<SetServicePriceViewModel>(
                (username, m) => _ownerService.SetServicePrice(username, m),
                MessageCatalog.Get("02014"));
        }

        [HttpGet]
        public ActionResult Invoices(int month = 0, int year = 0)
        {
            TaiKhoan account;
            ChuTro owner;
            ActionResult error;
            var model = LoadDashboard(out account, out owner, out error, month, year);
            if (model == null) return error;

            var billingContracts = model.HopDongTinhTien.Select(b => new
            {
                hopDongId = b.HopDong.Id,
                maHopDong = b.HopDong.MaHopDong,
                maPhong = b.HopDong.Phong.MaPhong,
                tenKhuTro = b.HopDong.Phong.Tang.DayTro.KhuTro.TenKhuTro,
                tenCuDan = b.HopDong.CuDan == null ? null : b.HopDong.CuDan.HoTen,
                chiSoDienHienTai = b.ChiSoDienHienTai,
                chiSoNuocHienTai = b.ChiSoNuocHienTai,
                soXeBanDau = b.HopDong.SoXeBanDau,
                dichVu = b.DichVu.Select(d => new
                {
                    dichVuId = d.DichVuId,
                    maDichVu = d.MaDichVu,
                    tenDichVu = d.TenDichVu,
                    loaiTinhPhi = d.LoaiTinhPhi,
                    donViTinh = d.DonViTinh,
                    donGia = d.DonGia
                }).ToList()
            }).ToList();

            var invoiceHistory = model.LichSuHoaDon.Select(h =>
            {
                var inv = h.HoaDon;
                decimal conNo = inv.TongThanhToan - inv.DaThanhToan;
                return new
                {
                    id = inv.Id,
                    maHoaDon = inv.MaHoaDon,
                    phongId = inv.PhongId,
                    maPhong = inv.Phong == null ? null : inv.Phong.MaPhong,
                    hopDongId = inv.HopDongId,
                    maHopDong = inv.HopDong == null ? null : inv.HopDong.MaHopDong,
                    tenCuDan = inv.HopDong != null && inv.HopDong.CuDan != null ? inv.HopDong.CuDan.HoTen : null,
                    ngayLap = inv.NgayLap,
                    hanThanhToan = inv.HanThanhToan,
                    tongTien = inv.TongTien,
                    giamGia = inv.GiamGia,
                    tongThanhToan = inv.TongThanhToan,
                    daThanhToan = inv.DaThanhToan,
                    conNo = conNo,
                    trangThai = inv.TrangThai,
                    trangThaiNhan = DisplayLabels.Status(inv.TrangThai),
                    chiTiet = inv.ChiTietHoaDon.Select(l => new
                    {
                        dichVuId = l.DichVuId,
                        tenKhoanThu = l.TenKhoanThu,
                        soLuong = l.SoLuong,
                        donViTinh = l.DonViTinh,
                        donGia = l.DonGia,
                        thanhTien = l.ThanhTien,
                        ghiChu = l.GhiChu
                    }).ToList(),
                    lichSuThanhToan = h.LichSuThanhToan.Select(p => new
                    {
                        thanhToanId = p.ThanhToanId,
                        soTien = p.SoTien,
                        trangThai = p.TrangThai,
                        trangThaiNhan = DisplayLabels.Status(p.TrangThai),
                        ngayTao = p.NgayTao,
                        ngayThanhToan = p.NgayThanhToan,
                        coChungTu = p.CoChungTu,
                        proofUrl = p.CoChungTu ? "/api/v1/owner/payments/" + p.ThanhToanId + "/proof" : null
                    }).ToList()
                };
            }).ToList();

            return Ok(new
            {
                month = model.InvoiceMonth,
                year = model.InvoiceYear,
                years = model.InvoiceYears,
                hopDongTinhTien = billingContracts,
                hoaDon = invoiceHistory
            });
        }

        [HttpPost]
        public ActionResult GenerateInvoice()
        {
            return ExecuteOwnerPost<GenerateInvoiceViewModel>(
                (username, m) => _ownerService.GenerateMonthlyInvoice(username, m),
                MessageCatalog.Get("02015"));
        }

        [HttpGet]
        public ActionResult PendingPayments()
        {
            TaiKhoan account;
            ChuTro owner;
            ActionResult error;
            var model = LoadDashboard(out account, out owner, out error);
            if (model == null) return error;

            var items = model.ThanhToanChoXacNhan.Select(p => new
            {
                thanhToanId = p.ThanhToanId,
                maHoaDon = p.MaHoaDon,
                maPhong = p.MaPhong,
                tenCuDan = p.TenCuDan,
                nguoiChuyenTien = p.NguoiChuyenTien,
                soTien = p.SoTien,
                ngayTao = p.NgayTao,
                coChungTu = !string.IsNullOrWhiteSpace(p.ProofFileName),
                proofUrl = !string.IsNullOrWhiteSpace(p.ProofFileName)
                    ? "/api/v1/owner/payments/" + p.ThanhToanId + "/proof"
                    : null
            }).ToList();

            return Ok(items);
        }

        [HttpGet]
        public ActionResult PaymentProof(long id)
        {
            ActionResult authError;
            var account = Authenticate(OwnerRoles, false, out authError);
            if (account == null) return authError;

            var fileName = _ownerService.GetInvoicePaymentProofFileName(account.TenDangNhap, id);
            var contentType = PaymentProofStorage.GetContentType(fileName);
            if (contentType == null)
            {
                return Fail(404, "Không tìm thấy chứng từ hợp lệ.", "NOT_FOUND");
            }

            var path = Path.Combine(Server.MapPath("~/App_Data/PaymentProofs"), fileName);
            if (!System.IO.File.Exists(path))
            {
                return Fail(404, "Tệp ảnh chứng từ không tồn tại.", "FILE_NOT_FOUND");
            }

            Response.Headers["X-Content-Type-Options"] = "nosniff";
            Response.Cache.SetCacheability(HttpCacheability.Private);
            Response.Cache.SetNoStore();
            return File(path, contentType);
        }

        [HttpPost]
        public ActionResult ConfirmPaymentProof(long id)
        {
            ActionResult authError;
            var account = Authenticate(OwnerRoles, false, out authError);
            if (account == null) return authError;

            var fileName = _ownerService.GetInvoicePaymentProofFileName(account.TenDangNhap, id);
            var contentType = PaymentProofStorage.GetContentType(fileName);
            var path = contentType == null ? null : Path.Combine(Server.MapPath("~/App_Data/PaymentProofs"), fileName);
            if (path == null || !System.IO.File.Exists(path))
            {
                return Fail(404, MessageCatalog.Get("05021"), "PROOF_NOT_FOUND");
            }

            string err = _ownerService.ConfirmInvoicePayment(account.TenDangNhap, id);
            if (err != null)
            {
                return Fail(400, err);
            }

            return Ok(new { thanhToanId = id }, MessageCatalog.Get("02021"));
        }

        [HttpPost]
        public ActionResult ConfirmInvoicePaymentManual()
        {
            ActionResult authError;
            var account = Authenticate(OwnerRoles, false, out authError);
            if (account == null) return authError;

            var owner = _ownerRepository.GetOwnerByUsername(account.TenDangNhap);
            if (owner == null)
            {
                return Fail(403, "Vui lòng hoàn thiện hồ sơ chủ trọ trước khi sử dụng.", "OWNER_PROFILE_REQUIRED");
            }

            ManualConfirmInvoicePaymentViewModel model;
            ActionResult bodyError;
            if (!TryReadJsonBody(out model, out bodyError))
            {
                return bodyError;
            }

            string err = _subscriptionService.ConfirmInvoicePaymentManual(owner.Id, account.Id, model);
            if (err != null)
            {
                return Fail(400, err);
            }

            return Ok(new { hoaDonId = model.HoaDonId, soTien = model.SoTien }, "Đã xác nhận thanh toán và cập nhật công nợ hóa đơn.");
        }

        [HttpPost]
        public ActionResult SetContractReminder()
        {
            ActionResult authError;
            var account = Authenticate(OwnerRoles, false, out authError);
            if (account == null) return authError;

            ContractReminderToggleRequest model;
            ActionResult bodyError;
            if (!TryReadJsonBody(out model, out bodyError))
            {
                return bodyError;
            }

            string err = _ownerService.SetContractReminderEnabled(account.TenDangNhap, model.Enabled);
            if (err != null)
            {
                return Fail(400, err);
            }

            return Ok(
                new { enabled = model.Enabled },
                model.Enabled ? "Đã bật nhắc hợp đồng sắp hết hạn." : "Đã tắt nhắc hợp đồng sắp hết hạn.");
        }

        [HttpGet]
        public ActionResult Notifications()
        {
            TaiKhoan account;
            ChuTro owner;
            ActionResult error;
            var model = LoadDashboard(out account, out owner, out error);
            if (model == null) return error;

            var items = model.ThongBao.Select(n => new
            {
                id = n.Id,
                tieuDe = n.ThongBao.TieuDe,
                noiDung = n.ThongBao.NoiDung,
                loaiThongBao = n.ThongBao.LoaiThongBao,
                daDoc = n.DaDoc,
                thoiGianDoc = n.ThoiGianDoc,
                ngayTao = n.ThongBao.NgayTao
            }).ToList();

            return Ok(new { chuaDoc = model.SoThongBaoChuaDoc, items = items });
        }

        [HttpPost]
        public ActionResult MarkNotificationRead(long id)
        {
            ActionResult authError;
            var account = Authenticate(OwnerRoles, false, out authError);
            if (account == null) return authError;

            if (!_ownerService.MarkNotificationRead(account.TenDangNhap, id))
            {
                return Fail(404, MessageCatalog.Get("05014"), "NOTIFICATION_NOT_FOUND");
            }

            return Ok(new { id = id, daDoc = true }, "Đã đánh dấu thông báo đã đọc.");
        }

        [HttpGet]
        public ActionResult Subscriptions()
        {
            TaiKhoan account;
            ChuTro owner;
            ActionResult error;
            var model = LoadDashboard(out account, out owner, out error);
            if (model == null) return error;

            var sub = model.GoiSuDung;
            return Ok(new
            {
                maGoi = sub.MaGoi,
                tenGoi = sub.TenGoi,
                loaiDangKy = sub.LoaiDangKy,
                trangThai = sub.TrangThai,
                soPhongHienTai = sub.SoPhongHienTai,
                soPhongToiDa = sub.SoPhongToiDa,
                ngayBatDau = sub.NgayBatDau,
                ngayKetThuc = sub.NgayKetThuc,
                soNgayConLai = sub.SoNgayConLai,
                daSuDungDungThu = sub.DaSuDungDungThu,
                daHetHan = sub.DaHetHan,
                vuotGioiHanPhong = sub.VuotGioiHanPhong,
                danhSachGoi = sub.DanhSachGoi.Select(p => new
                {
                    id = p.Id,
                    maGoi = p.MaGoi,
                    tenGoi = p.TenGoi,
                    soPhongToiThieu = p.SoPhongToiThieu,
                    soPhongToiDa = p.SoPhongToiDa,
                    laGoiMienPhi = p.LaGoiMienPhi,
                    choPhepDungThu = p.ChoPhepDungThu,
                    soNgayDungThu = p.SoNgayDungThu,
                    moTa = p.MoTa,
                    bangGia = p.BangGiaGoiDichVu.Select(b => new
                    {
                        id = b.Id,
                        soThang = b.SoThang,
                        tenChuKy = b.TenChuKy,
                        giaGoc = b.GiaGoc,
                        phanTramGiam = b.PhanTramGiam,
                        giaThanhToan = b.GiaThanhToan
                    }).ToList()
                }).ToList(),
                donMuaGoi = sub.DonMuaGoi.Select(item => new
                {
                    id = item.DonHang.Id,
                    maDonHang = item.DonHang.MaDonHang,
                    tenGoi = item.DonHang.GoiDichVu == null ? null : item.DonHang.GoiDichVu.TenGoi,
                    soThang = item.DonHang.SoThang,
                    soTien = item.DonHang.SoTien,
                    trangThai = item.DonHang.TrangThai,
                    maGiaoDichNganHang = item.DonHang.MaGiaoDichNganHang,
                    hanThanhToan = item.DonHang.HanThanhToan,
                    ngayThanhToan = item.DonHang.NgayThanhToan,
                    ngayTao = item.DonHang.NgayTao,
                    paymentQrUrl = item.PaymentQrUrl
                }).ToList(),
                lichSuGoi = sub.LichSuGoi.Select(h => new
                {
                    id = h.Id,
                    tenGoi = h.GoiDichVu == null ? null : h.GoiDichVu.TenGoi,
                    loaiDangKy = h.LoaiDangKy,
                    soThang = h.SoThang,
                    soPhongToiDa = h.SoPhongToiDa,
                    giaDaMua = h.GiaDaMua,
                    ngayBatDau = h.NgayBatDau,
                    ngayKetThuc = h.NgayKetThuc,
                    trangThai = h.TrangThai,
                    ghiChu = h.GhiChu
                }).ToList()
            });
        }

        [HttpPost]
        public ActionResult StartTrial()
        {
            ActionResult authError;
            var account = Authenticate(OwnerRoles, false, out authError);
            if (account == null) return authError;

            var owner = _ownerRepository.GetOwnerByUsername(account.TenDangNhap);
            if (owner == null) return Fail(403, "Vui lòng hoàn thiện hồ sơ chủ trọ.");

            StartTrialViewModel model;
            ActionResult bodyError;
            if (!TryReadJsonBody(out model, out bodyError)) return bodyError;

            string err = _subscriptionService.StartTrial(owner.Id, model.GoiDichVuId);
            if (err != null) return Fail(400, err);

            return Ok(null, "Đã kích hoạt dùng thử thành công.");
        }

        [HttpPost]
        public ActionResult CreateSubscriptionOrder()
        {
            ActionResult authError;
            var account = Authenticate(OwnerRoles, false, out authError);
            if (account == null) return authError;

            var owner = _ownerRepository.GetOwnerByUsername(account.TenDangNhap);
            if (owner == null) return Fail(403, "Vui lòng hoàn thiện hồ sơ chủ trọ.");

            CreateSubscriptionOrderViewModel model;
            ActionResult bodyError;
            if (!TryReadJsonBody(out model, out bodyError)) return bodyError;

            string orderCode;
            string err = _subscriptionService.CreateOrder(owner.Id, model.BangGiaGoiDichVuId, out orderCode);
            if (err != null) return Fail(400, err);

            return Created(new { maDonHang = orderCode }, "Đã tạo đơn mua gói " + orderCode + ".");
        }

        [HttpPost]
        public ActionResult CancelSubscriptionOrder(long id)
        {
            ActionResult authError;
            var account = Authenticate(OwnerRoles, false, out authError);
            if (account == null) return authError;

            var owner = _ownerRepository.GetOwnerByUsername(account.TenDangNhap);
            if (owner == null) return Fail(403, "Vui lòng hoàn thiện hồ sơ chủ trọ.");

            string err = _subscriptionService.CancelOrder(owner.Id, id);
            if (err != null) return Fail(400, err);

            return Ok(new { id = id, trangThai = "DaHuy" }, "Đã hủy đơn mua gói.");
        }

        [HttpGet]
        public ActionResult BankSettings()
        {
            TaiKhoan account;
            ChuTro owner;
            ActionResult error;
            var model = LoadDashboard(out account, out owner, out error);
            if (model == null) return error;

            var cfg = model.CauHinhNganHang;
            return Ok(new
            {
                webhookUrl = cfg.WebhookUrl,
                nganHangBatBuoc = cfg.NganHangBatBuoc == null ? null : new
                {
                    maNganHang = cfg.NganHangBatBuoc.MaNganHang,
                    tenNganHang = cfg.NganHangBatBuoc.TenNganHang,
                    nhaCungCapWebhook = cfg.NganHangBatBuoc.TenNhaCungCapWebhook,
                    choPhepTuDongDoiSoat = cfg.NganHangBatBuoc.ChoPhepTuDongDoiSoat,
                    batBuocCungNganHang = cfg.NganHangBatBuoc.BatBuocCungNganHang,
                    coApiPull = !string.IsNullOrWhiteSpace(cfg.NganHangBatBuoc.ApiEndpoint),
                    ghiChu = cfg.NganHangBatBuoc.GhiChu
                },
                taiKhoanHienTai = cfg.TaiKhoanHienTai == null ? null : new
                {
                    id = cfg.TaiKhoanHienTai.Id,
                    maNganHang = cfg.TaiKhoanHienTai.MaNganHang,
                    tenNganHang = cfg.TaiKhoanHienTai.TenNganHang,
                    soTaiKhoan = cfg.TaiKhoanHienTai.SoTaiKhoan,
                    tenChuTaiKhoan = cfg.TaiKhoanHienTai.TenChuTaiKhoan,
                    chiNhanh = cfg.TaiKhoanHienTai.ChiNhanh,
                    webhookLienKetId = cfg.TaiKhoanHienTai.WebhookLienKetId,
                    daXacMinh = cfg.TaiKhoanHienTai.DaXacMinh
                },
                nhatKyDoiSoat = cfg.NhatKyDoiSoat.Select(l => new
                {
                    id = l.Id,
                    maGiaoDichNganHang = l.MaGiaoDichNganHang,
                    soTien = l.SoTien,
                    loaiThamChieu = l.LoaiThamChieu,
                    maThamChieu = l.MaThamChieu,
                    trangThaiXuLy = l.TrangThaiXuLy,
                    thongBaoXuLy = l.ThongBaoXuLy,
                    nguonDuLieu = l.NguonDuLieu,
                    ngayNhan = l.NgayNhan
                }).ToList()
            });
        }

        [HttpPost]
        public ActionResult SaveBankAccount()
        {
            ActionResult authError;
            var account = Authenticate(OwnerRoles, false, out authError);
            if (account == null) return authError;

            SaveOwnerBankAccountViewModel model;
            ActionResult bodyError;
            if (!TryReadJsonBody(out model, out bodyError)) return bodyError;

            string err = _subscriptionService.SaveOwnerBankAccount(account.Id, model);
            if (err != null) return Fail(400, err);

            return Ok(null, "Đã lưu tài khoản nhận tiền theo ngân hàng bắt buộc của hệ thống.");
        }

        [HttpPost]
        public ActionResult SyncBank()
        {
            ActionResult authError;
            var account = Authenticate(OwnerRoles, false, out authError);
            if (account == null) return authError;

            string err;
            var results = _webhookService.SyncFromConfiguredBankApi(out err);
            if (err != null) return Fail(400, err);

            return Ok(new { processed = results.Count, results = results }, "Đã đồng bộ API ngân hàng.");
        }

        private ActionResult ExecuteOwnerPost<T>(Func<string, T, string> operation, string successMessage) where T : class
        {
            ActionResult authError;
            var account = Authenticate(OwnerRoles, false, out authError);
            if (account == null) return authError;

            if (!_ownerService.IsOwnerActive(account.TenDangNhap))
            {
                return Fail(403, "Vui lòng hoàn thiện hồ sơ chủ trọ trước khi sử dụng.", "OWNER_PROFILE_REQUIRED");
            }

            T model;
            ActionResult bodyError;
            if (!TryReadJsonBody(out model, out bodyError)) return bodyError;

            string err = operation(account.TenDangNhap, model);
            if (err != null) return Fail(400, err);

            return Ok(null, successMessage);
        }

        public class ContractReminderToggleRequest
        {
            public bool Enabled { get; set; }
        }
    }
}
