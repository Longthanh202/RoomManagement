using System;
using System.Data.Entity;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Web.Models;

namespace Web.Services
{
    public static class ContractReminderJob
    {
        private static readonly object SyncRoot = new object();
        private static Timer _timer;

        public static void Start()
        {
            lock (SyncRoot)
            {
                if (_timer != null)
                {
                    return;
                }

                _timer = new Timer(
                    RunAndScheduleNext,
                    null,
                    TimeSpan.Zero,
                    Timeout.InfiniteTimeSpan);
            }
        }

        public static void Stop()
        {
            lock (SyncRoot)
            {
                if (_timer == null)
                {
                    return;
                }

                _timer.Dispose();
                _timer = null;
            }
        }

        private static void RunAndScheduleNext(object state)
        {
            try
            {
                SendExpirationReminders();
            }
            catch (Exception exception)
            {
                Trace.TraceError(
                    "Contract expiration reminder job failed: {0}",
                    exception);
            }
            finally
            {
                lock (SyncRoot)
                {
                    if (_timer != null)
                    {
                        _timer.Change(GetNextRunDelay(), Timeout.InfiniteTimeSpan);
                    }
                }
            }
        }

        private static void SendExpirationReminders()
        {
            using (var db = new QuanLyPhongTroEntities())
            {
                var today = DateTime.Today;
                var reminderCutoff = today.AddMonths(1);
                var contracts = db.HopDong
                    .Include("Phong.Tang.DayTro.KhuTro")
                    .Where(x =>
                        x.TrangThai == "DangHieuLuc" &&
                        x.NgayKetThuc > today &&
                        x.NgayKetThuc <= reminderCutoff)
                    .ToList();
                var settings = db.Database.SqlQuery<ContractReminderSetting>(
                    "SELECT ChuTroId, IsEnabled FROM dbo.CauHinhNhacHopDong")
                    .ToList()
                    .ToDictionary(x => x.ChuTroId, x => x.IsEnabled);

                foreach (var contract in contracts)
                {
                    var ownerId = contract.Phong.Tang.DayTro.KhuTro.ChuTroId;
                    bool enabled;
                    if (settings.TryGetValue(ownerId, out enabled) && !enabled)
                    {
                        continue;
                    }

                    var ownerEmail = contract.Phong.Tang.DayTro.KhuTro.ChuTro.Email;
                    var ownerAccount = db.TaiKhoan.FirstOrDefault(x =>
                        x.Email == ownerEmail &&
                        x.TrangThai &&
                        x.LoaiTaiKhoan == "ChuTro");
                    if (ownerAccount == null ||
                        db.ThongBao.Any(x =>
                            x.LoaiThongBao == "HopDongSapHetHan" &&
                            x.DoiTuongThamChieuId == contract.Id))
                    {
                        continue;
                    }

                    using (var transaction = db.Database.BeginTransaction())
                    {
                        var notification = new ThongBao
                        {
                            TieuDe = "Hợp đồng sắp hết hạn",
                            NoiDung = "Hợp đồng " + contract.MaHopDong +
                                " của phòng " + contract.Phong.MaPhong +
                                " sẽ hết hạn ngày " +
                                contract.NgayKetThuc.ToString("dd/MM/yyyy") +
                                ". Vui lòng liên hệ cư dân để thống nhất gia hạn.",
                            LoaiThongBao = "HopDongSapHetHan",
                            KhuTroId = contract.Phong.Tang.DayTro.KhuTroId,
                            NguoiTao = ownerAccount.Id,
                            LoaiDoiTuongThamChieu = "HopDong",
                            DoiTuongThamChieuId = contract.Id,
                            NgayTao = DateTime.Now
                        };
                        db.ThongBao.Add(notification);
                        db.SaveChanges();
                        db.NguoiNhanThongBao.Add(new NguoiNhanThongBao
                        {
                            ThongBaoId = notification.Id,
                            TaiKhoanId = ownerAccount.Id,
                            DaDoc = false
                        });
                        db.SaveChanges();
                        transaction.Commit();
                    }
                }
            }
        }

        private static TimeSpan GetNextRunDelay()
        {
            var now = DateTime.Now;
            var nextRun = now.Date.AddHours(2);
            if (nextRun <= now)
            {
                nextRun = nextRun.AddDays(1);
            }

            return nextRun - now;
        }

        private sealed class ContractReminderSetting
        {
            public long ChuTroId { get; set; }
            public bool IsEnabled { get; set; }
        }
    }
}
