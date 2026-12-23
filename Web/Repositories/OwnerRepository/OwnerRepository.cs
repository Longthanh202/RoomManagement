using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Data.SqlClient;
using Web.Helpers;
using Web.Models;
using Web.Models.ViewModel;

namespace Web.Repositories.OwnerRepository
{
    public class OwnerRepository : IOwnerRepository
    {
        private readonly QuanLyPhongTroEntities _db;

        public OwnerRepository(QuanLyPhongTroEntities db)
        {
            _db = db;
        }

        public ChuTro GetOwnerByUsername(string username)
        {
            var account = GetOwnerAccount(username);

            return account == null
                ? null
                : _db.ChuTro.FirstOrDefault(x =>
                    x.Email == account.Email && x.TrangThai);
        }

        public TaiKhoan GetOwnerAccount(string username)
        {
            return _db.TaiKhoan.FirstOrDefault(x =>
                x.TenDangNhap == username &&
                x.TrangThai &&
                x.LoaiTaiKhoan == "ChuTro");
        }

        public OwnerDashboardViewModel GetDashboard(
            long ownerId,
            long accountId,
            string ownerName,
            int month,
            int year)
        {
            var rooms = _db.Phong
                .Include("Tang.DayTro.KhuTro")
                .Where(x => x.Tang.DayTro.KhuTro.ChuTroId == ownerId)
                .OrderBy(x => x.Tang.DayTro.KhuTro.TenKhuTro)
                .ThenBy(x => x.Tang.DayTro.TenDayTro)
                .ThenBy(x => x.Tang.SoTang)
                .ThenBy(x => x.MaPhong)
                .ToList();
            var residents = _db.CuDan
                .Include("TaiKhoan")
                .Include("HopDongThanhVien.HopDong.Phong.Tang.DayTro.KhuTro")
                .Include("HopDong.Phong.Tang.DayTro.KhuTro")
                .Where(x =>
                    x.HopDong.Any(h =>
                        h.Phong.Tang.DayTro.KhuTro.ChuTroId == ownerId) ||
                    x.HopDongThanhVien.Any(m =>
                        m.HopDong.Phong.Tang.DayTro.KhuTro.ChuTroId == ownerId))
                .OrderBy(x => x.HoTen)
                .ToList();
            var employees = _db.NhanVien
                .Include("TaiKhoan")
                .Include("PhanCongNhanVien.KhuTro")
                .Where(x => x.ChuTroId == ownerId)
                .OrderBy(x => x.HoTen)
                .ToList();
            var contracts = _db.HopDong
                .Include("Phong.Tang.DayTro.KhuTro")
                .Include("CuDan")
                .Include("HopDongThanhVien.CuDan")
                .Where(x => x.Phong.Tang.DayTro.KhuTro.ChuTroId == ownerId)
                .OrderByDescending(x => x.NgayTao)
                .ToList();
            var activeBillingContracts = contracts
                .Where(x => x.TrangThai == "DangHieuLuc" &&
                    x.NgayBatDau.Date <= DateTime.Today &&
                    x.NgayKetThuc.Date >= DateTime.Today)
                .ToList();
            NormalizeInvoicePeriod(ref month, ref year);
            var invoices = FilterInvoices(
                _db.HoaDon
                    .Include("Phong")
                    .Include("HopDong.CuDan")
                    .Include("ChiTietHoaDon.DichVu")
                    .Include("PhanBoThanhToan.ThanhToan")
                    .Where(x => x.Phong.Tang.DayTro.KhuTro.ChuTroId == ownerId),
                month,
                year)
                .OrderByDescending(x => x.NgayLap)
                .ToList();
            var contractReminderSetting = _db.Database.SqlQuery<ContractReminderSetting>(
                "SELECT IsEnabled FROM dbo.CauHinhNhacHopDong WHERE ChuTroId = @p0",
                ownerId).FirstOrDefault();

            return new OwnerDashboardViewModel
            {
                HoTenChuTro = ownerName,
                KhuTro = _db.KhuTro
                    .Include("DayTro.Tang.Phong")
                    .Where(x => x.ChuTroId == ownerId)
                    .OrderBy(x => x.TenKhuTro)
                    .ToList(),
                NhanVien = employees,
                CuDan = residents,
                Phong = rooms,
                HopDong = contracts,
                HopDongTinhTien = BuildContractBillingViews(activeBillingContracts),
                HoaDon = _db.HoaDon
                    .Include("Phong.Tang.DayTro.KhuTro")
                    .Include("HopDong.CuDan")
                    .Where(x => x.Phong.Tang.DayTro.KhuTro.ChuTroId == ownerId)
                    .OrderByDescending(x => x.NgayLap)
                    .ThenByDescending(x => x.Id)
                    .Take(100)
                    .ToList(),
                InvoiceMonth = month,
                InvoiceYear = year,
                InvoiceYears = GetInvoiceYears(),
                LichSuHoaDon = BuildInvoiceHistory(invoices),
                LichSuHopDong = GetContractAuditHistory(contracts),
                ContractReminderEnabled = contractReminderSetting == null ||
                    contractReminderSetting.IsEnabled,
                LichSuCuTru = _db.LichSuCuTru
                    .Include("CuDan")
                    .Include("HopDong")
                    .Include("Phong.Tang.DayTro.KhuTro")
                    .Where(x => x.Phong.Tang.DayTro.KhuTro.ChuTroId == ownerId)
                    .OrderByDescending(x => x.NgayVao)
                    .Take(100)
                    .ToList(),
                DichVu = _db.DichVu
                    .Where(x => x.TrangThai)
                    .OrderBy(x => x.TenDichVu)
                    .ToList(),
                BangGiaDichVu = _db.BangGiaDichVu
                    .Include("KhuTro")
                    .Where(x => x.KhuTro.ChuTroId == ownerId)
                    .OrderByDescending(x => x.TuNgay)
                    .ToList(),
                ThongBao = _db.NguoiNhanThongBao
                    .Include("ThongBao")
                    .Where(x => x.TaiKhoanId == accountId)
                    .OrderByDescending(x => x.ThongBao.NgayTao)
                    .Take(20)
                    .ToList(),
                ThanhToanChoXacNhan = GetPendingInvoicePayments(ownerId),
                SoThongBaoChuaDoc = _db.NguoiNhanThongBao.Count(x =>
                    x.TaiKhoanId == accountId && !x.DaDoc),
                DayTroOptions = _db.DayTro
                    .Include("KhuTro")
                    .Where(x => x.KhuTro.ChuTroId == ownerId)
                    .OrderBy(x => x.KhuTro.TenKhuTro)
                    .ThenBy(x => x.TenDayTro)
                    .ToList(),
                TangOptions = _db.Tang
                    .Include("DayTro.KhuTro")
                    .Where(x => x.DayTro.KhuTro.ChuTroId == ownerId)
                    .OrderBy(x => x.DayTro.TenDayTro)
                    .ThenBy(x => x.SoTang)
                    .ToList(),
                PhongTrongOptions = rooms
                    .Where(x => x.TrangThai == "Trong")
                    .ToList(),
                SoKhuTro = _db.KhuTro.Count(x => x.ChuTroId == ownerId),
                SoPhong = rooms.Count,
                SoPhongTrong = rooms.Count(x => x.TrangThai == "Trong"),
                SoNhanVien = employees.Count,
                SoCuDan = residents.Count
            };
        }

        public bool IsKhuTroCodeUsed(long ownerId, string code)
        {
            return _db.KhuTro.Any(x => x.ChuTroId == ownerId && x.MaKhuTro == code);
        }

        public void CreateKhuTro(KhuTro khuTro)
        {
            _db.KhuTro.Add(khuTro);
            _db.SaveChanges();
        }

        public KhuTro GetOwnedKhuTro(long ownerId, long khuTroId)
        {
            return _db.KhuTro.FirstOrDefault(x =>
                x.Id == khuTroId && x.ChuTroId == ownerId);
        }

        public bool IsDayTroCodeUsed(long khuTroId, string code)
        {
            return _db.DayTro.Any(x => x.KhuTroId == khuTroId && x.MaDayTro == code);
        }

        public void CreateDayTro(DayTro dayTro)
        {
            _db.DayTro.Add(dayTro);
            _db.SaveChanges();
        }

        public DayTro GetOwnedDayTro(long ownerId, long dayTroId)
        {
            return _db.DayTro.FirstOrDefault(x =>
                x.Id == dayTroId && x.KhuTro.ChuTroId == ownerId);
        }

        public bool FloorExists(long dayTroId, int floorNumber)
        {
            return _db.Tang.Any(x =>
                x.DayTroId == dayTroId && x.SoTang == floorNumber);
        }

        public void CreateFloor(Tang floor)
        {
            _db.Tang.Add(floor);
            _db.SaveChanges();
        }

        public Tang GetOwnedFloor(long ownerId, long floorId)
        {
            return _db.Tang.FirstOrDefault(x =>
                x.Id == floorId && x.DayTro.KhuTro.ChuTroId == ownerId);
        }

        public bool IsRoomCodeUsed(long floorId, string code)
        {
            return _db.Phong.Any(x => x.TangId == floorId && x.MaPhong == code);
        }

        public void CreateRoom(Phong room)
        {
            _db.Phong.Add(room);
            _db.SaveChanges();
        }

        public bool IsUsernameUsed(string username)
        {
            return _db.TaiKhoan.Any(x => x.TenDangNhap == username);
        }

        public bool IsEmailUsed(string email)
        {
            return !string.IsNullOrWhiteSpace(email) &&
                _db.TaiKhoan.Any(x => x.Email == email);
        }

        public bool IsEmployeeCodeUsed(long ownerId, string employeeCode)
        {
            return _db.NhanVien.Any(x =>
                x.ChuTroId == ownerId && x.MaNhanVien == employeeCode);
        }

        public VaiTro FindActiveRole(IEnumerable<string> roleCodes)
        {
            var codes = roleCodes.ToArray();
            return _db.VaiTro.FirstOrDefault(x =>
                codes.Contains(x.MaVaiTro) && x.TrangThai);
        }

        public void CreateEmployee(
            TaiKhoan account,
            TaiKhoanVaiTro roleAssignment,
            NhanVien employee,
            PhanCongNhanVien assignment)
        {
            using (var transaction = _db.Database.BeginTransaction())
            {
                _db.TaiKhoan.Add(account);
                _db.SaveChanges();

                roleAssignment.TaiKhoanId = account.Id;
                _db.TaiKhoanVaiTro.Add(roleAssignment);

                employee.TaiKhoanId = account.Id;
                _db.NhanVien.Add(employee);
                _db.SaveChanges();

                if (assignment != null)
                {
                    assignment.NhanVienId = employee.Id;
                    _db.PhanCongNhanVien.Add(assignment);
                }

                _db.SaveChanges();
                transaction.Commit();
            }
        }

        public Phong GetAvailableRoom(long ownerId, long roomId)
        {
            return _db.Phong.FirstOrDefault(x =>
                x.Id == roomId &&
                x.Tang.DayTro.KhuTro.ChuTroId == ownerId &&
                x.TrangThai == "Trong");
        }

        public VaiTro FindResidentRole()
        {
            return _db.VaiTro.FirstOrDefault(x =>
                (x.MaVaiTro == "CUDAN" || x.MaVaiTro == "CU_DAN") &&
                x.TrangThai);
        }

        public void CreateResident(
            long ownerId,
            long roomId,
            TaiKhoan account,
            TaiKhoanVaiTro roleAssignment,
            CuDan resident,
            HopDong contract,
            HopDongThanhVien contractMember)
        {
            using (var transaction = _db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var room = GetAvailableRoom(ownerId, roomId);
                if (room == null)
                {
                    throw new RoomUnavailableException();
                }

                _db.TaiKhoan.Add(account);
                _db.SaveChanges();

                roleAssignment.TaiKhoanId = account.Id;
                _db.TaiKhoanVaiTro.Add(roleAssignment);

                resident.TaiKhoanId = account.Id;
                _db.CuDan.Add(resident);
                _db.SaveChanges();

                contract.PhongId = room.Id;
                contract.CuDanDaiDienId = resident.Id;
                _db.HopDong.Add(contract);
                _db.SaveChanges();

                contractMember.HopDongId = contract.Id;
                contractMember.CuDanId = resident.Id;
                _db.HopDongThanhVien.Add(contractMember);

                room.TrangThai = "DaDat";
                _db.SaveChanges();
                _db.NhatKyHeThong.Add(new NhatKyHeThong
                {
                    TaiKhoanId = contract.NguoiTao,
                    TenBang = "HopDong",
                    IdBanGhi = contract.Id,
                    HanhDong = "TaoHopDong",
                    DuLieuMoi = "ChoDuyet",
                    ThoiGian = DateTime.Now
                });
                _db.SaveChanges();
                transaction.Commit();
            }
        }

        public bool AssignEmployee(long ownerId, AssignEmployeeViewModel model)
        {
            using (var transaction = _db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var employee = _db.NhanVien.FirstOrDefault(x =>
                    x.Id == model.NhanVienId &&
                    x.ChuTroId == ownerId &&
                    x.TrangThai);
                var property = _db.KhuTro.FirstOrDefault(x =>
                    x.Id == model.KhuTroId &&
                    x.ChuTroId == ownerId &&
                    x.TrangThai);
                if (employee == null || property == null ||
                    _db.PhanCongNhanVien.Any(x =>
                        x.NhanVienId == employee.Id &&
                        x.KhuTroId == property.Id &&
                        !x.NgayKetThuc.HasValue))
                {
                    return false;
                }

                _db.PhanCongNhanVien.Add(new PhanCongNhanVien
                {
                    NhanVienId = employee.Id,
                    KhuTroId = property.Id,
                    NgayBatDau = model.NgayBatDau.Date,
                    GhiChu = string.IsNullOrWhiteSpace(model.GhiChu)
                        ? null
                        : model.GhiChu.Trim()
                });
                _db.SaveChanges();
                transaction.Commit();
                return true;
            }
        }

        public bool AddRoomMember(long ownerId, AddRoomMemberViewModel model)
        {
            using (var transaction = _db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var contract = _db.HopDong
                    .Include("Phong")
                    .FirstOrDefault(x =>
                        x.Id == model.HopDongId &&
                        x.Phong.Tang.DayTro.KhuTro.ChuTroId == ownerId &&
                        x.TrangThai == "DangHieuLuc");
                var resident = _db.CuDan.FirstOrDefault(x =>
                    x.Id == model.CuDanId &&
                    x.TrangThai &&
                    (x.HopDong.Any(h =>
                        h.Phong.Tang.DayTro.KhuTro.ChuTroId == ownerId) ||
                     x.HopDongThanhVien.Any(member =>
                        member.HopDong.Phong.Tang.DayTro.KhuTro.ChuTroId == ownerId)));
                if (contract == null ||
                    resident == null ||
                    model.NgayBatDau.Date < contract.NgayBatDau.Date ||
                    model.NgayBatDau.Date > contract.NgayKetThuc.Date)
                {
                    return false;
                }

                bool alreadyLivingElsewhere = _db.HopDong.Any(x =>
                    x.CuDanDaiDienId == resident.Id &&
                    (x.TrangThai == "ChoDuyet" || x.TrangThai == "DangHieuLuc")) ||
                    _db.HopDongThanhVien.Any(x =>
                        x.CuDanId == resident.Id &&
                        x.TrangThai &&
                        (x.HopDong.TrangThai == "ChoDuyet" ||
                         x.HopDong.TrangThai == "DangHieuLuc"));
                int currentMembers = _db.HopDongThanhVien.Count(x =>
                    x.HopDongId == contract.Id && x.TrangThai);
                if (alreadyLivingElsewhere ||
                    currentMembers >= contract.Phong.SoNguoiToiDa ||
                    _db.HopDongThanhVien.Any(x =>
                        x.HopDongId == contract.Id && x.CuDanId == resident.Id))
                {
                    return false;
                }

                var startDate = model.NgayBatDau.Date;
                _db.HopDongThanhVien.Add(new HopDongThanhVien
                {
                    HopDongId = contract.Id,
                    CuDanId = resident.Id,
                    LoaiThanhVien = "ThanhVien",
                    LaNguoiDaiDien = false,
                    NgayBatDau = startDate,
                    TrangThai = true
                });
                _db.LichSuCuTru.Add(new LichSuCuTru
                {
                    CuDanId = resident.Id,
                    PhongId = contract.PhongId,
                    HopDongId = contract.Id,
                    NgayVao = startDate
                });
                _db.NhatKyHeThong.Add(new NhatKyHeThong
                {
                    TaiKhoanId = GetOwnerAccountId(ownerId),
                    TenBang = "HopDong",
                    IdBanGhi = contract.Id,
                    HanhDong = "ThemThanhVien",
                    DuLieuMoi = resident.HoTen + "; NgayBatDau=" +
                        startDate.ToString("dd/MM/yyyy"),
                    ThoiGian = DateTime.Now
                });
                _db.SaveChanges();
                transaction.Commit();
                return true;
            }
        }

        public bool EndRoomMember(long ownerId, EndRoomMemberViewModel model)
        {
            using (var transaction = _db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var member = _db.HopDongThanhVien
                    .Include("HopDong.Phong")
                    .Include("CuDan")
                    .FirstOrDefault(x =>
                        x.Id == model.HopDongThanhVienId &&
                        x.TrangThai &&
                        x.HopDong.TrangThai == "DangHieuLuc" &&
                        x.HopDong.Phong.Tang.DayTro.KhuTro.ChuTroId == ownerId);
                if (member == null)
                {
                    return false;
                }

                var today = DateTime.Today;
                member.TrangThai = false;
                member.NgayKetThuc = member.NgayBatDau > today
                    ? member.NgayBatDau
                    : today;
                var history = _db.LichSuCuTru.FirstOrDefault(x =>
                    x.HopDongId == member.HopDongId &&
                    x.CuDanId == member.CuDanId &&
                    !x.NgayRa.HasValue);
                if (history != null)
                {
                    history.NgayRa = history.NgayVao > today
                        ? history.NgayVao
                        : today;
                    history.LyDo = string.IsNullOrWhiteSpace(model.LyDo)
                        ? "Kết thúc cư trú"
                        : model.LyDo.Trim();
                }

                _db.NhatKyHeThong.Add(new NhatKyHeThong
                {
                    TaiKhoanId = GetOwnerAccountId(ownerId),
                    TenBang = "HopDong",
                    IdBanGhi = member.HopDongId,
                    HanhDong = "KetThucThanhVien",
                    DuLieuCu = member.CuDan.HoTen,
                    DuLieuMoi = "NgayKetThuc=" + member.NgayKetThuc.Value.ToString("dd/MM/yyyy") +
                        "; LyDo=" + (string.IsNullOrWhiteSpace(model.LyDo)
                            ? "Kết thúc cư trú"
                            : model.LyDo.Trim()),
                    ThoiGian = DateTime.Now
                });
                _db.SaveChanges();
                transaction.Commit();
                return true;
            }
        }

        public bool UpdateContractStatus(long ownerId, UpdateContractStatusViewModel model)
        {
            using (var transaction = _db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var contract = _db.HopDong
                    .Include("Phong")
                    .FirstOrDefault(x =>
                        x.Id == model.HopDongId &&
                        x.Phong.Tang.DayTro.KhuTro.ChuTroId == ownerId);
                if (contract == null)
                {
                    return false;
                }

                var previousStatus = contract.TrangThai;
                if (model.TrangThai == "DangHieuLuc" &&
                    contract.TrangThai == "ChoDuyet" &&
                    contract.NgayKetThuc.Date >= DateTime.Today)
                {
                    bool roomHasAnotherCurrentContract = _db.HopDong.Any(x =>
                        x.Id != contract.Id &&
                        x.PhongId == contract.PhongId &&
                        (x.TrangThai == "DangHieuLuc" || x.TrangThai == "ChoDuyet"));
                    if (roomHasAnotherCurrentContract)
                    {
                        return false;
                    }

                    contract.TrangThai = "DangHieuLuc";
                    contract.Phong.TrangThai = "DangThue";
                    var members = _db.HopDongThanhVien
                        .Where(x => x.HopDongId == contract.Id && x.TrangThai)
                        .ToList();
                    foreach (var member in members)
                    {
                        bool hasOpenHistory = _db.LichSuCuTru.Any(x =>
                            x.HopDongId == contract.Id &&
                            x.CuDanId == member.CuDanId &&
                            !x.NgayRa.HasValue);
                        if (!hasOpenHistory)
                        {
                            _db.LichSuCuTru.Add(new LichSuCuTru
                            {
                                CuDanId = member.CuDanId,
                                PhongId = contract.PhongId,
                                HopDongId = contract.Id,
                                NgayVao = member.NgayBatDau
                            });
                        }
                    }
                }
                else if (model.TrangThai == "DaKetThuc" &&
                    contract.TrangThai == "DangHieuLuc")
                {
                    var today = DateTime.Today;
                    contract.TrangThai = "DaKetThuc";
                    foreach (var member in _db.HopDongThanhVien
                        .Where(x => x.HopDongId == contract.Id && x.TrangThai))
                    {
                        member.TrangThai = false;
                        member.NgayKetThuc = member.NgayBatDau > today
                            ? member.NgayBatDau
                            : today;
                    }

                    foreach (var history in _db.LichSuCuTru
                        .Where(x => x.HopDongId == contract.Id && !x.NgayRa.HasValue))
                    {
                        history.NgayRa = history.NgayVao > today
                            ? history.NgayVao
                            : today;
                        history.LyDo = "Kết thúc hợp đồng";
                    }

                    bool hasOtherCurrentContract = _db.HopDong.Any(x =>
                        x.Id != contract.Id &&
                        x.PhongId == contract.PhongId &&
                        (x.TrangThai == "DangHieuLuc" || x.TrangThai == "ChoDuyet"));
                    if (!hasOtherCurrentContract)
                    {
                        contract.Phong.TrangThai = "Trong";
                    }
                }
                else if (model.TrangThai == "TuChoi" &&
                    contract.TrangThai == "ChoDuyet")
                {
                    contract.TrangThai = "TuChoi";
                    var today = DateTime.Today;
                    foreach (var member in _db.HopDongThanhVien
                        .Where(x => x.HopDongId == contract.Id && x.TrangThai))
                    {
                        member.TrangThai = false;
                        member.NgayKetThuc = member.NgayBatDau > today
                            ? member.NgayBatDau
                            : today;
                    }

                    bool hasOtherCurrentContract = _db.HopDong.Any(x =>
                        x.Id != contract.Id &&
                        x.PhongId == contract.PhongId &&
                        (x.TrangThai == "DangHieuLuc" || x.TrangThai == "ChoDuyet"));
                    if (!hasOtherCurrentContract)
                    {
                        contract.Phong.TrangThai = "Trong";
                    }
                }
                else
                {
                    return false;
                }

                _db.NhatKyHeThong.Add(new NhatKyHeThong
                {
                    TaiKhoanId = GetOwnerAccountId(ownerId),
                    TenBang = "HopDong",
                    IdBanGhi = contract.Id,
                    HanhDong = "CapNhatTrangThai",
                    DuLieuCu = previousStatus,
                    DuLieuMoi = contract.TrangThai,
                    ThoiGian = DateTime.Now
                });
                _db.SaveChanges();
                transaction.Commit();
                return true;
            }
        }

        public bool SetServicePrice(long ownerId, SetServicePriceViewModel model)
        {
            using (var transaction = _db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var property = _db.KhuTro.FirstOrDefault(x =>
                    x.Id == model.KhuTroId &&
                    x.ChuTroId == ownerId &&
                    x.TrangThai);
                var service = _db.DichVu.FirstOrDefault(x =>
                    x.Id == model.DichVuId && x.TrangThai);
                if (property == null || service == null)
                {
                    return false;
                }

                var effectiveDate = model.TuNgay.Date;
                var currentPrices = _db.BangGiaDichVu
                    .Where(x =>
                        x.DichVuId == service.Id &&
                        x.KhuTroId == property.Id &&
                        x.TrangThai)
                    .ToList();
                if (currentPrices.Any(x => x.TuNgay >= effectiveDate))
                {
                    return false;
                }

                foreach (var current in currentPrices.Where(x =>
                    !x.DenNgay.HasValue || x.DenNgay.Value >= effectiveDate))
                {
                    current.DenNgay = effectiveDate.AddDays(-1);
                    current.TrangThai = false;
                }

                _db.BangGiaDichVu.Add(new BangGiaDichVu
                {
                    DichVuId = service.Id,
                    KhuTroId = property.Id,
                    DonGia = model.DonGia,
                    TuNgay = effectiveDate,
                    TrangThai = true
                });
                _db.SaveChanges();
                transaction.Commit();
                return true;
            }
        }

        public bool IsServiceCodeUsed(string code)
        {
            return _db.DichVu.Any(x => x.MaDichVu == code);
        }

        public void CreateService(DichVu service)
        {
            _db.DichVu.Add(service);
            _db.SaveChanges();
        }

        public bool MarkNotificationRead(long accountId, long notificationRecipientId)
        {
            var notification = _db.NguoiNhanThongBao.FirstOrDefault(x =>
                x.Id == notificationRecipientId && x.TaiKhoanId == accountId);
            if (notification == null)
            {
                return false;
            }

            if (!notification.DaDoc)
            {
                notification.DaDoc = true;
                notification.ThoiGianDoc = DateTime.Now;
                _db.SaveChanges();
            }

            return true;
        }

        public string GenerateMonthlyInvoice(
            long ownerId,
            long ownerAccountId,
            GenerateInvoiceViewModel model)
        {
            var monthStart = new DateTime(model.Nam, model.Thang, 1);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);
            using (var transaction = _db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var contract = _db.HopDong
                    .Include("Phong.Tang.DayTro.KhuTro")
                    .Include("CuDan")
                    .Include("HopDongThanhVien.CuDan.TaiKhoan")
                    .FirstOrDefault(x =>
                        x.Id == model.HopDongId &&
                        x.Phong.Tang.DayTro.KhuTro.ChuTroId == ownerId &&
                        x.TrangThai == "DangHieuLuc" &&
                        x.NgayBatDau <= monthEnd &&
                        x.NgayKetThuc >= monthStart);
                if (contract == null)
                {
                    return "Không tìm thấy hợp đồng đang hiệu lực trong kỳ đã chọn.";
                }

                var propertyId = contract.Phong.Tang.DayTro.KhuTroId;
                var cycle = _db.KyTinhTien.FirstOrDefault(x =>
                    x.KhuTroId == propertyId &&
                    x.TuNgay == monthStart &&
                    x.DenNgay == monthEnd);
                if (cycle == null)
                {
                    cycle = new KyTinhTien
                    {
                        KhuTroId = propertyId,
                        TenKy = "Tháng " + model.Thang.ToString("00") + "/" + model.Nam,
                        TuNgay = monthStart,
                        DenNgay = monthEnd,
                        HanThanhToan = GetDueDate(monthStart, contract.NgayThanhToan),
                        TrangThai = "Moi"
                    };
                    _db.KyTinhTien.Add(cycle);
                    _db.SaveChanges();
                }

                if (_db.HoaDon.Any(x =>
                    x.PhongId == contract.PhongId && x.KyTinhTienId == cycle.Id))
                {
                    return "Phòng này đã có hóa đơn trong kỳ đã chọn.";
                }

                var roomRates = _db.DichVuPhong
                    .Include("DichVu")
                    .Where(x =>
                        x.PhongId == contract.PhongId &&
                        x.NgayBatDau <= monthEnd &&
                        (!x.NgayKetThuc.HasValue || x.NgayKetThuc >= monthStart) &&
                        x.DichVu.TrangThai)
                    .ToList()
                    .GroupBy(x => x.DichVuId)
                    .ToDictionary(
                        x => x.Key,
                        x => x.OrderByDescending(rate => rate.NgayBatDau).First());
                var propertyRates = _db.BangGiaDichVu
                    .Include("DichVu")
                    .Where(x =>
                        x.KhuTroId == propertyId &&
                        x.TuNgay <= monthEnd &&
                        (!x.DenNgay.HasValue || x.DenNgay >= monthStart) &&
                        x.DichVu.TrangThai)
                    .ToList()
                    .GroupBy(x => x.DichVuId)
                    .ToDictionary(
                        x => x.Key,
                        x => x.OrderByDescending(rate => rate.TuNgay).First());

                var invoice = new HoaDon
                {
                    MaHoaDon = "RC-" + model.Nam + model.Thang.ToString("00") + "-" +
                        Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant(),
                    PhongId = contract.PhongId,
                    HopDongId = contract.Id,
                    KyTinhTienId = cycle.Id,
                    NgayLap = DateTime.Today,
                    HanThanhToan = GetDueDate(monthStart, contract.NgayThanhToan),
                    GiamGia = 0,
                    DaThanhToan = 0,
                    TrangThai = "ChuaThanhToan",
                    NgayTao = DateTime.Now
                };
                var lines = new List<ChiTietHoaDon>
                {
                    new ChiTietHoaDon
                    {
                        TenKhoanThu = "Tiền thuê phòng",
                        SoLuong = 1,
                        DonViTinh = "tháng",
                        DonGia = contract.GiaThue,
                        ThanhTien = contract.GiaThue
                    }
                };
                var recordedReadings = new List<ChiSoDongHo>();
                foreach (var serviceId in propertyRates.Keys.Union(roomRates.Keys))
                {
                    var roomRate = roomRates.ContainsKey(serviceId)
                        ? roomRates[serviceId]
                        : null;
                    var propertyRate = propertyRates.ContainsKey(serviceId)
                        ? propertyRates[serviceId]
                        : null;
                    var service = roomRate != null
                        ? roomRate.DichVu
                        : propertyRate.DichVu;
                    var unitPrice = roomRate != null
                        ? roomRate.DonGia
                        : propertyRate.DonGia;
                    decimal quantity;
                    string note = null;
                    if (service.LoaiTinhPhi == "TheoChiSo" &&
                        IsElectricityService(service))
                    {
                        if (!TryAddMeterReading(
                            contract,
                            service,
                            model.ChiSoDienCuoi,
                            monthStart,
                            monthEnd,
                            recordedReadings,
                            out quantity,
                            out note))
                        {
                            return "Chỉ số điện cuối kỳ không được nhỏ hơn chỉ số trước đó.";
                        }
                    }
                    else if (service.LoaiTinhPhi == "TheoChiSo" &&
                        IsWaterService(service))
                    {
                        if (!TryAddMeterReading(
                            contract,
                            service,
                            model.ChiSoNuocCuoi,
                            monthStart,
                            monthEnd,
                            recordedReadings,
                            out quantity,
                            out note))
                        {
                            return "Chỉ số nước cuối kỳ không được nhỏ hơn chỉ số trước đó.";
                        }
                    }
                    else if (service.LoaiTinhPhi == "TheoXe")
                    {
                        quantity = model.SoXe;
                    }
                    else if (service.LoaiTinhPhi == "TheoNguoi")
                    {
                        quantity = contract.HopDongThanhVien.Count(x =>
                            x.TrangThai &&
                            x.NgayBatDau <= monthEnd &&
                            (!x.NgayKetThuc.HasValue || x.NgayKetThuc >= monthStart));
                    }
                    else if (service.LoaiTinhPhi == "CoDinh")
                    {
                        quantity = 1;
                    }
                    else
                    {
                        var input = model.SoLuongDichVu == null
                            ? null
                            : model.SoLuongDichVu.FirstOrDefault(x =>
                                x.DichVuId == service.Id);
                        if (input == null || input.SoLuong < 0 ||
                            input.SoLuong > 999999999999999)
                        {
                            return "Vui lòng nhập số lượng hợp lệ cho dịch vụ " +
                                service.TenDichVu + ".";
                        }

                        quantity = input.SoLuong;
                    }

                    const decimal maximumInvoiceAmount = 9999999999999999.99m;
                    if (quantity > 0 && unitPrice > maximumInvoiceAmount / quantity)
                    {
                        return "Số tiền dịch vụ " + service.TenDichVu +
                            " vượt giới hạn cho phép.";
                    }

                    decimal amount = decimal.Round(quantity * unitPrice, 2);
                    lines.Add(new ChiTietHoaDon
                    {
                        DichVuId = service.Id,
                        TenKhoanThu = service.TenDichVu,
                        SoLuong = quantity,
                        DonViTinh = service.DonViTinh,
                        DonGia = unitPrice,
                        ThanhTien = amount,
                        GhiChu = note
                    });
                }

                invoice.TongTien = lines.Sum(x => x.ThanhTien);
                if (invoice.TongTien > 9999999999999999.99m)
                {
                    return "Tổng hóa đơn vượt giới hạn cho phép.";
                }
                invoice.TongThanhToan = invoice.TongTien;
                foreach (var line in lines)
                {
                    invoice.ChiTietHoaDon.Add(line);
                }

                _db.HoaDon.Add(invoice);
                _db.SaveChanges();
                _db.NhatKyHeThong.Add(new NhatKyHeThong
                {
                    TaiKhoanId = ownerAccountId,
                    TenBang = "HoaDon",
                    IdBanGhi = invoice.Id,
                    HanhDong = "LapHoaDon",
                    DuLieuMoi = invoice.MaHoaDon + "; Ky=" +
                        model.Thang.ToString("00") + "/" + model.Nam +
                        "; TongTien=" + invoice.TongThanhToan.ToString("0.##"),
                    ThoiGian = DateTime.Now
                });

                foreach (var reading in recordedReadings)
                {
                    _db.ChiSoDongHo.Add(reading);
                }

                var recipients = contract.HopDongThanhVien
                    .Where(x => x.TrangThai &&
                        x.NgayBatDau <= monthEnd &&
                        (!x.NgayKetThuc.HasValue || x.NgayKetThuc >= monthStart))
                    .Select(x => x.CuDan.TaiKhoanId)
                    .Where(x => x.HasValue)
                    .Select(x => x.Value)
                    .ToList();
                if (contract.CuDan.TaiKhoanId.HasValue)
                {
                    recipients.Add(contract.CuDan.TaiKhoanId.Value);
                }
                recipients = recipients.Distinct().ToList();

                var notification = new ThongBao
                {
                    TieuDe = "Hóa đơn tháng " + model.Thang.ToString("00") + "/" + model.Nam,
                    NoiDung = "Hóa đơn phòng " + contract.Phong.MaPhong +
                        " đã được lập. Tổng thanh toán: " +
                        invoice.TongThanhToan.ToString("N0") + " ₫, hạn thanh toán " +
                        invoice.HanThanhToan.ToString("dd/MM/yyyy") + ".",
                    LoaiThongBao = "HoaDon",
                    KhuTroId = propertyId,
                    NguoiTao = ownerAccountId,
                    LoaiDoiTuongThamChieu = "HoaDon",
                    DoiTuongThamChieuId = invoice.Id,
                    NgayTao = DateTime.Now
                };
                _db.ThongBao.Add(notification);
                _db.SaveChanges();
                foreach (var accountId in recipients)
                {
                    _db.NguoiNhanThongBao.Add(new NguoiNhanThongBao
                    {
                        ThongBaoId = notification.Id,
                        TaiKhoanId = accountId,
                        DaDoc = false
                    });
                }

                _db.SaveChanges();
                transaction.Commit();
                return null;
            }
        }

        public bool ConfirmInvoicePayment(long ownerId, long ownerAccountId, long paymentId)
        {
            using (var transaction = _db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var payment = _db.ThanhToan
                    .Include("TaiKhoan.CuDan")
                    .Include("PhanBoThanhToan.HoaDon.HopDong.Phong.Tang.DayTro.KhuTro")
                    .FirstOrDefault(x =>
                        x.Id == paymentId &&
                        x.TrangThai == "ChoXacNhan" &&
                        x.PhanBoThanhToan.Any(candidate =>
                            candidate.HoaDon.Phong.Tang.DayTro.KhuTro.ChuTroId == ownerId));
                string proofFileName;
                if (payment == null ||
                    !PaymentProofStorage.TryGetFileName(payment.GhiChu, out proofFileName))
                {
                    return false;
                }

                var allocations = payment.PhanBoThanhToan
                    .Where(x =>
                        x.HoaDon.Phong.Tang.DayTro.KhuTro.ChuTroId == ownerId)
                    .ToList();
                if (allocations.Count != 1 || payment.PhanBoThanhToan.Count != 1)
                {
                    return false;
                }

                var allocation = allocations[0];
                var invoice = allocation.HoaDon;
                var outstanding = invoice.TongThanhToan - invoice.DaThanhToan;
                var amountToApply = Math.Min(allocation.SoTienPhanBo, outstanding);
                if (amountToApply <= 0)
                {
                    return false;
                }

                payment.SoTien = amountToApply;
                payment.TrangThai = "ThanhCong";
                payment.NgayThanhToan = DateTime.Now;
                allocation.SoTienPhanBo = amountToApply;
                invoice.DaThanhToan += amountToApply;
                invoice.TrangThai = invoice.DaThanhToan >= invoice.TongThanhToan
                    ? "DaThanhToan"
                    : "ThanhToanMotPhan";

                _db.SaveChanges();
                _db.NhatKyHeThong.Add(new NhatKyHeThong
                {
                    TaiKhoanId = ownerAccountId,
                    TenBang = "HoaDon",
                    IdBanGhi = invoice.Id,
                    HanhDong = "XacNhanThanhToan",
                    DuLieuCu = "ChoXacNhan",
                    DuLieuMoi = "ThanhCong; SoTien=" + amountToApply.ToString("0.##") +
                        "; MaGiaoDich=" + payment.MaGiaoDich,
                    ThoiGian = DateTime.Now
                });
                _db.SaveChanges();

                var notification = new ThongBao
                {
                    TieuDe = "Chủ trọ đã xác nhận thanh toán",
                    NoiDung = "Khoản thanh toán cho hóa đơn " + invoice.MaHoaDon +
                        " đã được xác nhận. Trạng thái hóa đơn: " +
                        invoice.TrangThai + ".",
                    LoaiThongBao = "ThanhToan",
                    KhuTroId = invoice.HopDong.Phong.Tang.DayTro.KhuTroId,
                    NguoiTao = ownerAccountId,
                    LoaiDoiTuongThamChieu = "HoaDon",
                    DoiTuongThamChieuId = invoice.Id,
                    NgayTao = DateTime.Now
                };
                _db.ThongBao.Add(notification);
                _db.SaveChanges();

                if (payment.TaiKhoanId.HasValue)
                {
                    _db.NguoiNhanThongBao.Add(new NguoiNhanThongBao
                    {
                        ThongBaoId = notification.Id,
                        TaiKhoanId = payment.TaiKhoanId.Value,
                        DaDoc = false
                    });
                    _db.SaveChanges();
                }

                transaction.Commit();
                return true;
            }
        }

        public string GetInvoicePaymentProofFileName(long ownerId, long paymentId)
        {
            var payment = _db.ThanhToan
                .Include("PhanBoThanhToan.HoaDon.Phong.Tang.DayTro.KhuTro")
                .FirstOrDefault(x =>
                    x.Id == paymentId &&
                    (x.TrangThai == "ChoXacNhan" || x.TrangThai == "ThanhCong") &&
                    x.PhanBoThanhToan.Any(allocation =>
                        allocation.HoaDon.Phong.Tang.DayTro.KhuTro.ChuTroId == ownerId));
            string fileName;
            return payment != null &&
                PaymentProofStorage.TryGetFileName(payment.GhiChu, out fileName)
                    ? fileName
                    : null;
        }

        public bool SetContractReminderEnabled(long ownerId, bool enabled)
        {
            return _db.Database.ExecuteSqlCommand(
                    @"MERGE dbo.CauHinhNhacHopDong AS target
                      USING (SELECT @ownerId AS ChuTroId, @enabled AS IsEnabled) AS source
                      ON target.ChuTroId = source.ChuTroId
                      WHEN MATCHED THEN
                        UPDATE SET IsEnabled = source.IsEnabled, UpdatedAt = SYSDATETIME()
                      WHEN NOT MATCHED THEN
                        INSERT (ChuTroId, IsEnabled) VALUES (source.ChuTroId, source.IsEnabled);",
                    new SqlParameter("@ownerId", ownerId),
                    new SqlParameter("@enabled", enabled)) >= 0;
        }

        private IList<PendingInvoicePaymentViewModel> GetPendingInvoicePayments(long ownerId)
        {
            var payments = _db.ThanhToan
                .Include("TaiKhoan.CuDan")
                .Include("PhanBoThanhToan.HoaDon.Phong.Tang.DayTro.KhuTro")
                .Include("PhanBoThanhToan.HoaDon.HopDong.CuDan")
                .Where(x =>
                    x.TrangThai == "ChoXacNhan" &&
                    x.PhanBoThanhToan.Any(allocation =>
                        allocation.HoaDon.Phong.Tang.DayTro.KhuTro.ChuTroId == ownerId))
                .OrderByDescending(x => x.NgayTao)
                .ToList();

            return payments.Select(payment =>
            {
                var allocation = payment.PhanBoThanhToan.FirstOrDefault(x =>
                    x.HoaDon.Phong.Tang.DayTro.KhuTro.ChuTroId == ownerId);
                if (allocation == null)
                {
                    return null;
                }

                var payer = payment.TaiKhoan == null
                    ? null
                    : payment.TaiKhoan.CuDan.FirstOrDefault();
                string proofFileName;
                PaymentProofStorage.TryGetFileName(payment.GhiChu, out proofFileName);
                return new PendingInvoicePaymentViewModel
                {
                    ThanhToanId = payment.Id,
                    MaHoaDon = allocation.HoaDon.MaHoaDon,
                    MaPhong = allocation.HoaDon.Phong.MaPhong,
                    TenCuDan = allocation.HoaDon.HopDong.CuDan.HoTen,
                    NguoiChuyenTien = payer == null
                        ? payment.TaiKhoan == null
                            ? "Không rõ"
                            : payment.TaiKhoan.TenDangNhap
                        : payer.HoTen,
                    SoTien = payment.SoTien,
                    NgayTao = payment.NgayTao,
                    ProofFileName = proofFileName
                };
            })
            .Where(x => x != null)
            .ToList();
        }

        private IList<InvoiceHistoryViewModel> BuildInvoiceHistory(
            IList<HoaDon> invoices)
        {
            return invoices.Select(invoice => new InvoiceHistoryViewModel
            {
                HoaDon = invoice,
                LichSuThanhToan = invoice.PhanBoThanhToan
                    .OrderByDescending(x => x.ThanhToan.NgayTao)
                    .Select(x => new InvoicePaymentHistoryViewModel
                    {
                        ThanhToanId = x.ThanhToan.Id,
                        SoTien = x.SoTienPhanBo,
                        TrangThai = x.ThanhToan.TrangThai,
                        NgayTao = x.ThanhToan.NgayTao,
                        NgayThanhToan = x.ThanhToan.NgayThanhToan,
                        CoChungTu = PaymentProofStorage.TryGetFileName(
                            x.ThanhToan.GhiChu,
                            out var ignoredFileName)
                    })
                    .ToList()
            }).ToList();
        }

        private IList<ContractAuditViewModel> GetContractAuditHistory(
            IList<HopDong> contracts)
        {
            var contractIds = contracts.Select(x => x.Id).ToList();
            if (contractIds.Count == 0)
            {
                return new List<ContractAuditViewModel>();
            }

            var contractsById = contracts.ToDictionary(x => x.Id);
            return _db.NhatKyHeThong
                .Where(x =>
                    x.TenBang == "HopDong" &&
                    x.IdBanGhi.HasValue &&
                    contractIds.Contains(x.IdBanGhi.Value))
                .OrderByDescending(x => x.ThoiGian)
                .Take(200)
                .ToList()
                .Select(x =>
                {
                    var contract = contractsById[x.IdBanGhi.Value];
                    return new ContractAuditViewModel
                    {
                        HopDongId = contract.Id,
                        MaHopDong = contract.MaHopDong,
                        HanhDong = x.HanhDong,
                        DuLieuCu = x.DuLieuCu,
                        DuLieuMoi = x.DuLieuMoi,
                        ThoiGian = x.ThoiGian
                    };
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

        private long? GetOwnerAccountId(long ownerId)
        {
            var ownerEmail = _db.ChuTro
                .Where(x => x.Id == ownerId)
                .Select(x => x.Email)
                .FirstOrDefault();
            return _db.TaiKhoan
                .Where(x =>
                    x.Email == ownerEmail &&
                    x.TrangThai &&
                    x.LoaiTaiKhoan == "ChuTro")
                .Select(x => (long?)x.Id)
                .FirstOrDefault();
        }

        private sealed class ContractReminderSetting
        {
            public bool IsEnabled { get; set; }
        }

        private IList<ContractBillingViewModel> BuildContractBillingViews(
            IList<HopDong> contracts)
        {
            var roomIds = contracts.Select(x => x.PhongId).Distinct().ToList();
            var propertyIds = contracts.Select(x => x.Phong.Tang.DayTro.KhuTroId)
                .Distinct().ToList();
            var roomRates = _db.DichVuPhong
                .Include("DichVu")
                .Where(x => roomIds.Contains(x.PhongId) &&
                    x.NgayBatDau <= DateTime.Today &&
                    x.DichVu.TrangThai)
                .ToList();
            var propertyRates = _db.BangGiaDichVu
                .Include("DichVu")
                .Where(x => propertyIds.Contains(x.KhuTroId) &&
                    x.TuNgay <= DateTime.Today &&
                    x.DichVu.TrangThai)
                .ToList();
            var meters = _db.DongHo
                .Include("DichVu")
                .Where(x => roomIds.Contains(x.PhongId) && x.TrangThai)
                .ToList();

            return contracts.Select(contract =>
            {
                var roomOverrides = roomRates
                    .Where(x => x.PhongId == contract.PhongId)
                    .GroupBy(x => x.DichVuId)
                    .Select(x => x.OrderByDescending(rate => rate.NgayBatDau).First())
                    .ToList();
                var serviceRows = roomOverrides.Select(rate =>
                    new BillingServiceViewModel
                    {
                        DichVuId = rate.DichVuId,
                        MaDichVu = rate.DichVu.MaDichVu,
                        TenDichVu = rate.DichVu.TenDichVu,
                        LoaiTinhPhi = rate.DichVu.LoaiTinhPhi,
                        DonViTinh = rate.DichVu.DonViTinh,
                        DonGia = rate.DonGia
                    }).ToList();
                var overrides = roomOverrides.Select(x => x.DichVuId).ToList();
                serviceRows.AddRange(propertyRates
                    .Where(x => x.KhuTroId == contract.Phong.Tang.DayTro.KhuTroId &&
                        !overrides.Contains(x.DichVuId))
                    .GroupBy(x => x.DichVuId)
                    .Select(x => x.OrderByDescending(rate => rate.TuNgay).First())
                    .Select(rate => new BillingServiceViewModel
                    {
                        DichVuId = rate.DichVuId,
                        MaDichVu = rate.DichVu.MaDichVu,
                        TenDichVu = rate.DichVu.TenDichVu,
                        LoaiTinhPhi = rate.DichVu.LoaiTinhPhi,
                        DonViTinh = rate.DichVu.DonViTinh,
                        DonGia = rate.DonGia
                    }));
                var roomMeters = meters.Where(x => x.PhongId == contract.PhongId).ToList();
                var electricityMeter = roomMeters.FirstOrDefault(x =>
                    IsElectricityService(x.DichVu));
                var waterMeter = roomMeters.FirstOrDefault(x =>
                    IsWaterService(x.DichVu));
                return new ContractBillingViewModel
                {
                    HopDong = contract,
                    DichVu = serviceRows.OrderBy(x => x.TenDichVu).ToList(),
                    ChiSoDienHienTai = GetLatestMeterValue(
                        electricityMeter,
                        contract.ChiSoDienDauKy,
                        contract.NgayBatDau),
                    ChiSoNuocHienTai = GetLatestMeterValue(
                        waterMeter,
                        contract.ChiSoNuocDauKy,
                        contract.NgayBatDau)
                };
            }).ToList();
        }

        private decimal GetLatestMeterValue(
            DongHo meter,
            decimal fallback,
            DateTime contractStart)
        {
            if (meter == null)
            {
                return fallback;
            }

            var reading = _db.ChiSoDongHo
                .Where(x =>
                    x.DongHoId == meter.Id &&
                    x.NgayGhi >= contractStart)
                .OrderByDescending(x => x.NgayGhi)
                .FirstOrDefault();
            return reading == null ? fallback : reading.ChiSoMoi;
        }

        private bool TryAddMeterReading(
            HopDong contract,
            DichVu service,
            decimal currentReading,
            DateTime monthStart,
            DateTime monthEnd,
            IList<ChiSoDongHo> readings,
            out decimal consumption,
            out string note)
        {
            var meter = _db.DongHo.FirstOrDefault(x =>
                x.PhongId == contract.PhongId &&
                x.DichVuId == service.Id &&
                x.TrangThai);
            var initialReading = IsElectricityService(service)
                ? contract.ChiSoDienDauKy
                : contract.ChiSoNuocDauKy;
            if (meter == null)
            {
                meter = new DongHo
                {
                    PhongId = contract.PhongId,
                    DichVuId = service.Id,
                    MaDongHo = "RC-" + Guid.NewGuid().ToString("N").Substring(0, 16).ToUpperInvariant(),
                    ChiSoBanDau = initialReading,
                    NgayLapDat = contract.NgayBatDau.Date,
                    TrangThai = true
                };
                _db.DongHo.Add(meter);
                _db.SaveChanges();
            }

            var previous = _db.ChiSoDongHo
                .Where(x =>
                    x.DongHoId == meter.Id &&
                    x.NgayGhi >= contract.NgayBatDau &&
                    x.NgayGhi < monthStart)
                .OrderByDescending(x => x.NgayGhi)
                .FirstOrDefault();
            var previousReading = previous == null ? initialReading : previous.ChiSoMoi;
            if (currentReading < previousReading)
            {
                consumption = 0;
                note = null;
                return false;
            }

            consumption = currentReading - previousReading;
            note = "Chỉ số " + previousReading.ToString("0.###") + " → " +
                currentReading.ToString("0.###");
            readings.Add(new ChiSoDongHo
            {
                DongHoId = meter.Id,
                NgayGhi = monthEnd.AddDays(1).AddTicks(-1),
                ChiSoCu = previousReading,
                ChiSoMoi = currentReading,
                GhiChu = note
            });
            return true;
        }

        private static bool IsElectricityService(DichVu service)
        {
            return string.Equals(service.MaDichVu, "DIEN", StringComparison.OrdinalIgnoreCase) ||
                service.TenDichVu.IndexOf("điện", StringComparison.OrdinalIgnoreCase) >= 0 ||
                service.TenDichVu.IndexOf("dien", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsWaterService(DichVu service)
        {
            return string.Equals(service.MaDichVu, "NUOC", StringComparison.OrdinalIgnoreCase) ||
                service.TenDichVu.IndexOf("nước", StringComparison.OrdinalIgnoreCase) >= 0 ||
                service.TenDichVu.IndexOf("nuoc", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static DateTime GetDueDate(DateTime monthStart, int day)
        {
            var lastDay = DateTime.DaysInMonth(monthStart.Year, monthStart.Month);
            return new DateTime(monthStart.Year, monthStart.Month, Math.Min(day, lastDay));
        }
    }

    public class RoomUnavailableException : System.Exception
    {
    }
}
