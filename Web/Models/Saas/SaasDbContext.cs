using System;
using System.Configuration;
using System.Data.Entity;
using System.Data.Entity.Core.EntityClient;

namespace Web.Models.Saas
{
    public class SaasDbContext : DbContext
    {
        static SaasDbContext()
        {
            Database.SetInitializer<SaasDbContext>(null);
        }

        public SaasDbContext()
            : base(ResolveSqlConnectionString())
        {
        }

        public DbSet<GoiDichVu> GoiDichVu { get; set; }
        public DbSet<BangGiaGoiDichVu> BangGiaGoiDichVu { get; set; }
        public DbSet<DangKyGoiChuTro> DangKyGoiChuTro { get; set; }
        public DbSet<DonMuaGoi> DonMuaGoi { get; set; }
        public DbSet<CauHinhNganHangHeThong> CauHinhNganHangHeThong { get; set; }
        public DbSet<NhatKyWebhookNganHang> NhatKyWebhookNganHang { get; set; }
        public DbSet<TaiKhoanNganHangLink> TaiKhoanNganHang { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            modelBuilder.Entity<BangGiaGoiDichVu>()
                .Property(x => x.GiaGoc).HasPrecision(18, 2);
            modelBuilder.Entity<BangGiaGoiDichVu>()
                .Property(x => x.PhanTramGiam).HasPrecision(5, 2);
            modelBuilder.Entity<BangGiaGoiDichVu>()
                .Property(x => x.GiaThanhToan).HasPrecision(18, 2);

            modelBuilder.Entity<DangKyGoiChuTro>()
                .Property(x => x.GiaDaMua).HasPrecision(18, 2);

            modelBuilder.Entity<DonMuaGoi>()
                .Property(x => x.SoTien).HasPrecision(18, 2);

            modelBuilder.Entity<NhatKyWebhookNganHang>()
                .Property(x => x.SoTien).HasPrecision(18, 2);

            base.OnModelCreating(modelBuilder);
        }

        private static string ResolveSqlConnectionString()
        {
            var setting = ConfigurationManager.ConnectionStrings["QuanLyPhongTroEntities"];
            if (setting == null || string.IsNullOrWhiteSpace(setting.ConnectionString))
            {
                throw new InvalidOperationException("Không tìm thấy chuỗi kết nối QuanLyPhongTroEntities.");
            }

            if (string.Equals(setting.ProviderName, "System.Data.EntityClient", StringComparison.OrdinalIgnoreCase))
            {
                var builder = new EntityConnectionStringBuilder(setting.ConnectionString);
                return builder.ProviderConnectionString;
            }

            return setting.ConnectionString;
        }
    }
}
