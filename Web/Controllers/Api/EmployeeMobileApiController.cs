using System;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Web.Helpers;
using Web.Models;
using Web.Models.ViewModel;
using Web.Services.EmployeeService;
using Web.Services.TaiKhoanService;

namespace Web.Controllers.Api
{
    public class EmployeeMobileApiController : MobileApiBaseController
    {
        private static readonly string[] EmployeeRoles = { "NhanVien" };
        private readonly IEmployeeService _employeeService;

        public EmployeeMobileApiController(
            ITaiKhoanService taiKhoanService,
            IEmployeeService employeeService)
            : base(taiKhoanService)
        {
            _employeeService = employeeService;
        }

        private EmployeeDashboardViewModel LoadDashboard(
            out TaiKhoan account,
            out ActionResult error,
            int month = 0,
            int year = 0)
        {
            account = Authenticate(EmployeeRoles, false, out error);
            if (account == null)
            {
                return null;
            }

            var model = _employeeService.GetDashboard(account.TenDangNhap, month, year);
            if (model == null)
            {
                error = Fail(404, "Không tìm thấy hồ sơ nhân viên đang hoạt động.");
                return null;
            }

            return model;
        }

        [HttpGet]
        public ActionResult Dashboard(int month = 0, int year = 0)
        {
            TaiKhoan account;
            ActionResult error;
            var model = LoadDashboard(out account, out error, month, year);
            if (model == null) return error;

            return Ok(new
            {
                hoTen = model.HoTen,
                tenDangNhap = model.TenDangNhap,
                chucVu = model.ChucVu,
                soThongBaoChuaDoc = model.SoThongBaoChuaDoc,
                quyen = new
                {
                    coQuyenXuLySuaChua = model.CoQuyenXuLySuaChua,
                    coQuyenXuLyKhach = model.CoQuyenXuLyKhach,
                    coQuyenXemCuDan = model.CoQuyenXemCuDan,
                    coQuyenXemHoaDon = model.CoQuyenXemHoaDon
                },
                thongKe = new
                {
                    soKhuTroPhuTrach = model.KhuTro.Count,
                    soYeuCauSuaChua = model.CoQuyenXuLySuaChua ? model.YeuCauSuaChua.Count : 0,
                    soDangKyKhach = model.CoQuyenXuLyKhach ? model.DangKyKhach.Count : 0,
                    soCuDan = model.CoQuyenXemCuDan ? model.HopDong.Count : 0,
                    soHoaDon = model.CoQuyenXemHoaDon ? model.LichSuHoaDon.Count : 0
                },
                khuTro = model.KhuTro.Select(k => new
                {
                    id = k.Id,
                    maKhuTro = k.MaKhuTro,
                    tenKhuTro = k.TenKhuTro,
                    diaChi = k.DiaChi
                }).ToList()
            });
        }

        [HttpGet]
        public ActionResult Repairs()
        {
            TaiKhoan account;
            ActionResult error;
            var model = LoadDashboard(out account, out error);
            if (model == null) return error;

            if (!model.CoQuyenXuLySuaChua)
            {
                return Fail(403, "Bạn không có quyền xử lý yêu cầu sửa chữa.", "PERMISSION_DENIED");
            }

            var items = model.YeuCauSuaChua.Select(r => new
            {
                id = r.Id,
                maYeuCau = r.MaYeuCau,
                tieuDe = r.TieuDe,
                noiDung = r.NoiDung,
                mucDoUuTien = r.MucDoUuTien,
                mucDoUuTienNhan = DisplayLabels.Status(r.MucDoUuTien),
                trangThai = r.TrangThai,
                trangThaiNhan = DisplayLabels.Status(r.TrangThai),
                tenKhuTro = r.Phong.Tang.DayTro.KhuTro.TenKhuTro,
                maPhong = r.Phong.MaPhong,
                tenCuDan = r.CuDan == null ? null : r.CuDan.HoTen,
                ngayTao = r.NgayTao,
                ngayHoanThanh = r.NgayHoanThanh
            }).ToList();

            return Ok(items);
        }

        [HttpPost]
        public ActionResult UpdateRepairStatus()
        {
            ActionResult authError;
            var account = Authenticate(EmployeeRoles, false, out authError);
            if (account == null) return authError;

            UpdateRepairStatusViewModel model;
            ActionResult bodyError;
            if (!TryReadJsonBody(out model, out bodyError)) return bodyError;

            string err = _employeeService.UpdateRepairStatus(account.TenDangNhap, model);
            if (err != null) return Fail(400, err);

            return Ok(new { id = model.YeuCauSuaChuaId, trangThai = model.TrangThai }, MessageCatalog.Get("02018"));
        }

        [HttpGet]
        public ActionResult Guests()
        {
            TaiKhoan account;
            ActionResult error;
            var model = LoadDashboard(out account, out error);
            if (model == null) return error;

            if (!model.CoQuyenXuLyKhach)
            {
                return Fail(403, "Bạn không có quyền quản lý đăng ký khách.", "PERMISSION_DENIED");
            }

            var items = model.DangKyKhach.Select(g => new
            {
                id = g.Id,
                tenKhach = g.TenKhach,
                soDienThoai = g.SoDienThoai,
                soCCCD = g.SoCCCD,
                soLuongKhach = g.SoLuongKhach,
                thoiGianDuKienDen = g.ThoiGianDuKienDen,
                thoiGianDuKienVe = g.ThoiGianDuKienVe,
                ghiChu = g.GhiChu,
                trangThai = g.TrangThai,
                trangThaiNhan = DisplayLabels.Status(g.TrangThai),
                tenKhuTro = g.Phong.Tang.DayTro.KhuTro.TenKhuTro,
                maPhong = g.Phong.MaPhong,
                tenCuDan = g.CuDan == null ? null : g.CuDan.HoTen
            }).ToList();

            return Ok(items);
        }

        [HttpPost]
        public ActionResult UpdateGuestStatus()
        {
            ActionResult authError;
            var account = Authenticate(EmployeeRoles, false, out authError);
            if (account == null) return authError;

            UpdateGuestStatusViewModel model;
            ActionResult bodyError;
            if (!TryReadJsonBody(out model, out bodyError)) return bodyError;

            string err = _employeeService.UpdateGuestStatus(account.TenDangNhap, model);
            if (err != null) return Fail(400, err);

            return Ok(new { id = model.DangKyKhachId, trangThai = model.TrangThai }, MessageCatalog.Get("02019"));
        }

        [HttpGet]
        public ActionResult Residents()
        {
            TaiKhoan account;
            ActionResult error;
            var model = LoadDashboard(out account, out error);
            if (model == null) return error;

            if (!model.CoQuyenXemCuDan)
            {
                return Fail(403, "Bạn không có quyền xem danh sách cư dân.", "PERMISSION_DENIED");
            }

            var items = model.HopDong.Select(c =>
            {
                var occupants = c.HopDongThanhVien
                    .Where(x => x.TrangThai && x.CuDan != null &&
                        x.NgayBatDau <= DateTime.Today &&
                        (!x.NgayKetThuc.HasValue || x.NgayKetThuc >= DateTime.Today))
                    .Select(x => x.CuDan.HoTen)
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct()
                    .ToList();

                if (c.CuDan != null && !occupants.Contains(c.CuDan.HoTen))
                {
                    occupants.Insert(0, c.CuDan.HoTen);
                }

                return new
                {
                    hopDongId = c.Id,
                    maHopDong = c.MaHopDong,
                    tenKhuTro = c.Phong.Tang.DayTro.KhuTro.TenKhuTro,
                    maPhong = c.Phong.MaPhong,
                    tenCuDanDaiDien = c.CuDan == null ? null : c.CuDan.HoTen,
                    soDienThoaiDaiDien = c.CuDan == null ? null : c.CuDan.SoDienThoai,
                    ngayBatDau = c.NgayBatDau,
                    ngayKetThuc = c.NgayKetThuc,
                    thanhVienDangO = occupants
                };
            }).ToList();

            return Ok(items);
        }

        [HttpGet]
        public ActionResult Invoices(int month = 0, int year = 0)
        {
            TaiKhoan account;
            ActionResult error;
            var model = LoadDashboard(out account, out error, month, year);
            if (model == null) return error;

            if (!model.CoQuyenXemHoaDon)
            {
                return Fail(403, "Bạn không có quyền xem hóa đơn.", "PERMISSION_DENIED");
            }

            var items = model.LichSuHoaDon.Select(h =>
            {
                var inv = h.HoaDon;
                return new
                {
                    id = inv.Id,
                    maHoaDon = inv.MaHoaDon,
                    maPhong = inv.Phong == null ? null : inv.Phong.MaPhong,
                    ngayLap = inv.NgayLap,
                    hanThanhToan = inv.HanThanhToan,
                    tongThanhToan = inv.TongThanhToan,
                    daThanhToan = inv.DaThanhToan,
                    conNo = inv.TongThanhToan - inv.DaThanhToan,
                    trangThai = inv.TrangThai,
                    trangThaiNhan = DisplayLabels.Status(inv.TrangThai),
                    lichSuThanhToan = h.LichSuThanhToan.Select(p => new
                    {
                        thanhToanId = p.ThanhToanId,
                        soTien = p.SoTien,
                        trangThai = p.TrangThai,
                        trangThaiNhan = DisplayLabels.Status(p.TrangThai),
                        ngayTao = p.NgayTao,
                        ngayThanhToan = p.NgayThanhToan,
                        coChungTu = p.CoChungTu,
                        proofUrl = p.CoChungTu ? "/api/v1/employee/payments/" + p.ThanhToanId + "/proof" : null
                    }).ToList()
                };
            }).ToList();

            return Ok(new
            {
                month = model.InvoiceMonth,
                year = model.InvoiceYear,
                years = model.InvoiceYears,
                hoaDon = items
            });
        }

        [HttpGet]
        public ActionResult PaymentProof(long id)
        {
            ActionResult authError;
            var account = Authenticate(EmployeeRoles, false, out authError);
            if (account == null) return authError;

            var fileName = _employeeService.GetInvoicePaymentProofFileName(account.TenDangNhap, id);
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

        [HttpGet]
        public ActionResult Notifications()
        {
            TaiKhoan account;
            ActionResult error;
            var model = LoadDashboard(out account, out error);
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
            var account = Authenticate(EmployeeRoles, false, out authError);
            if (account == null) return authError;

            if (!TaiKhoanService.MarkNotificationRead(account.TenDangNhap, id))
            {
                return Fail(404, MessageCatalog.Get("05015"), "NOTIFICATION_NOT_FOUND");
            }

            return Ok(new { id = id, daDoc = true }, "Đã đánh dấu thông báo đã đọc.");
        }
    }
}
