using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Web.Models.Saas
{
    [Table("GoiDichVu", Schema = "dbo")]
    public class GoiDichVu
    {
        public GoiDichVu()
        {
            BangGiaGoiDichVu = new HashSet<BangGiaGoiDichVu>();
        }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        [Required]
        [StringLength(50)]
        public string MaGoi { get; set; }

        [Required]
        [StringLength(150)]
        public string TenGoi { get; set; }

        public int SoPhongToiThieu { get; set; }
        public int? SoPhongToiDa { get; set; }
        public bool LaGoiMienPhi { get; set; }
        public bool ChoPhepDungThu { get; set; }
        public int SoNgayDungThu { get; set; }

        [StringLength(500)]
        public string MoTa { get; set; }

        public int ThuTuHienThi { get; set; }
        public bool TrangThai { get; set; }
        public DateTime NgayTao { get; set; }

        public virtual ICollection<BangGiaGoiDichVu> BangGiaGoiDichVu { get; set; }
    }

    [Table("BangGiaGoiDichVu", Schema = "dbo")]
    public class BangGiaGoiDichVu
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        public long GoiDichVuId { get; set; }
        public int SoThang { get; set; }

        [Required]
        [StringLength(100)]
        public string TenChuKy { get; set; }

        public decimal GiaGoc { get; set; }
        public decimal PhanTramGiam { get; set; }
        public decimal GiaThanhToan { get; set; }
        public bool TrangThai { get; set; }
        public DateTime NgayTao { get; set; }

        [ForeignKey("GoiDichVuId")]
        public virtual GoiDichVu GoiDichVu { get; set; }
    }

    [Table("DangKyGoiChuTro", Schema = "dbo")]
    public class DangKyGoiChuTro
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        public long ChuTroId { get; set; }
        public long GoiDichVuId { get; set; }
        public int SoThang { get; set; }

        [Required]
        [StringLength(30)]
        public string LoaiDangKy { get; set; }

        public int? SoPhongToiDa { get; set; }
        public decimal GiaDaMua { get; set; }
        public DateTime NgayBatDau { get; set; }
        public DateTime? NgayKetThuc { get; set; }

        [Required]
        [StringLength(30)]
        public string TrangThai { get; set; }

        public bool DaSuDungDungThu { get; set; }

        [StringLength(500)]
        public string GhiChu { get; set; }

        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }

        [ForeignKey("GoiDichVuId")]
        public virtual GoiDichVu GoiDichVu { get; set; }
    }

    [Table("DonMuaGoi", Schema = "dbo")]
    public class DonMuaGoi
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        [Required]
        [StringLength(60)]
        public string MaDonHang { get; set; }

        public long ChuTroId { get; set; }
        public long GoiDichVuId { get; set; }
        public long BangGiaGoiDichVuId { get; set; }
        public int SoThang { get; set; }
        public decimal SoTien { get; set; }

        [Required]
        [StringLength(30)]
        public string PhuongThuc { get; set; }

        [Required]
        [StringLength(30)]
        public string TrangThai { get; set; }

        [StringLength(200)]
        public string MaGiaoDichNganHang { get; set; }

        public DateTime? NgayThanhToan { get; set; }
        public DateTime HanThanhToan { get; set; }
        public long? DangKyGoiId { get; set; }

        [StringLength(500)]
        public string GhiChu { get; set; }

        public DateTime NgayTao { get; set; }

        [ForeignKey("GoiDichVuId")]
        public virtual GoiDichVu GoiDichVu { get; set; }

        [ForeignKey("BangGiaGoiDichVuId")]
        public virtual BangGiaGoiDichVu BangGiaGoiDichVu { get; set; }

        [ForeignKey("DangKyGoiId")]
        public virtual DangKyGoiChuTro DangKyGoiChuTro { get; set; }
    }

    [Table("CauHinhNganHangHeThong", Schema = "dbo")]
    public class CauHinhNganHangHeThong
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        [Required]
        [StringLength(50)]
        public string MaNganHang { get; set; }

        [Required]
        [StringLength(200)]
        public string TenNganHang { get; set; }

        [StringLength(100)]
        public string TenNhaCungCapWebhook { get; set; }

        [StringLength(500)]
        public string WebhookApiKeyHash { get; set; }

        [StringLength(500)]
        public string ApiEndpoint { get; set; }

        [StringLength(100)]
        public string ApiKeyEnvName { get; set; }

        public bool BatBuocCungNganHang { get; set; }
        public bool ChoPhepTuDongDoiSoat { get; set; }

        [StringLength(50)]
        public string SoTaiKhoanNhanTienGoi { get; set; }

        [StringLength(200)]
        public string TenChuTaiKhoanNhanTienGoi { get; set; }

        public bool TrangThai { get; set; }

        [StringLength(500)]
        public string GhiChu { get; set; }

        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }
    }

    [Table("NhatKyWebhookNganHang", Schema = "dbo")]
    public class NhatKyWebhookNganHang
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        [StringLength(50)]
        public string NganHangMa { get; set; }

        [Required]
        [StringLength(200)]
        public string MaGiaoDichNganHang { get; set; }

        [StringLength(50)]
        public string SoTaiKhoanNhan { get; set; }

        public decimal SoTien { get; set; }

        [StringLength(1000)]
        public string NoiDungChuyenKhoan { get; set; }

        [Required]
        [StringLength(30)]
        public string LoaiThamChieu { get; set; }

        [StringLength(100)]
        public string MaThamChieu { get; set; }

        public long? DoiTuongId { get; set; }

        [Required]
        [StringLength(30)]
        public string TrangThaiXuLy { get; set; }

        [StringLength(1000)]
        public string ThongBaoXuLy { get; set; }

        public string PayloadGoc { get; set; }

        [Required]
        [StringLength(30)]
        public string NguonDuLieu { get; set; }

        public DateTime? NgayGiaoDichNganHang { get; set; }
        public DateTime NgayNhan { get; set; }
        public DateTime? NgayXuLy { get; set; }
    }

    [Table("TaiKhoanNganHang", Schema = "dbo")]
    public class TaiKhoanNganHangLink
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }

        public long TaiKhoanId { get; set; }

        [Required]
        [StringLength(150)]
        public string TenNganHang { get; set; }

        [StringLength(50)]
        public string MaNganHang { get; set; }

        [Required]
        [StringLength(100)]
        public string SoTaiKhoan { get; set; }

        [Required]
        [StringLength(200)]
        public string TenChuTaiKhoan { get; set; }

        [StringLength(200)]
        public string ChiNhanh { get; set; }

        public bool LaMacDinh { get; set; }
        public bool TrangThai { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }

        public bool DaXacMinh { get; set; }

        [StringLength(100)]
        public string WebhookLienKetId { get; set; }

        public bool LaTaiKhoanApi { get; set; }
    }
}
