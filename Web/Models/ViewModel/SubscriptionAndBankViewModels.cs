using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Web.Models.Saas;

namespace Web.Models.ViewModel
{
    public class OwnerSubscriptionSummaryViewModel
    {
        public string MaGoi { get; set; }
        public string TenGoi { get; set; }
        public string LoaiDangKy { get; set; }
        public string TrangThai { get; set; }
        public int SoPhongHienTai { get; set; }
        public int? SoPhongToiDa { get; set; }
        public DateTime? NgayBatDau { get; set; }
        public DateTime? NgayKetThuc { get; set; }
        public int? SoNgayConLai { get; set; }
        public bool DaSuDungDungThu { get; set; }
        public bool DaHetHan { get; set; }
        public bool VuotGioiHanPhong { get; set; }
        public IList<GoiDichVu> DanhSachGoi { get; set; } = new List<GoiDichVu>();
        public IList<SubscriptionOrderItemViewModel> DonMuaGoi { get; set; } = new List<SubscriptionOrderItemViewModel>();
        public IList<DangKyGoiChuTro> LichSuGoi { get; set; } = new List<DangKyGoiChuTro>();
    }

    public class SubscriptionOrderItemViewModel
    {
        public DonMuaGoi DonHang { get; set; }
        public string PaymentQrUrl { get; set; }
    }

    public class StartTrialViewModel
    {
        [Required]
        public long GoiDichVuId { get; set; }
    }

    public class CreateSubscriptionOrderViewModel
    {
        [Required]
        public long BangGiaGoiDichVuId { get; set; }
    }

    public class OwnerBankSettingsViewModel
    {
        public CauHinhNganHangHeThong NganHangBatBuoc { get; set; }
        public TaiKhoanNganHangLink TaiKhoanHienTai { get; set; }
        public string WebhookUrl { get; set; }
        public IList<NhatKyWebhookNganHang> NhatKyDoiSoat { get; set; } = new List<NhatKyWebhookNganHang>();
    }

    public class SaveOwnerBankAccountViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập số tài khoản.")]
        [StringLength(100)]
        public string SoTaiKhoan { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên chủ tài khoản.")]
        [StringLength(200)]
        public string TenChuTaiKhoan { get; set; }

        [StringLength(200)]
        public string ChiNhanh { get; set; }

        [StringLength(100)]
        public string WebhookLienKetId { get; set; }
    }

    public class ManualConfirmInvoicePaymentViewModel
    {
        [Required]
        public long HoaDonId { get; set; }

        [Range(1, 999999999999, ErrorMessage = "Số tiền thanh toán không hợp lệ.")]
        public decimal SoTien { get; set; }

        [StringLength(200)]
        public string MaGiaoDichNganHang { get; set; }

        [StringLength(500)]
        public string GhiChu { get; set; }
    }

    public class BankWebhookTransactionInput
    {
        public string TransactionId { get; set; }
        public string ReceiverAccount { get; set; }
        public decimal Amount { get; set; }
        public string Content { get; set; }
        public string TransferType { get; set; }
        public DateTime? TransactionDate { get; set; }
        public string RawPayload { get; set; }
        public string Source { get; set; }
    }

    public class WebhookProcessResult
    {
        public bool Success { get; set; }
        public bool IsDuplicate { get; set; }
        public string Status { get; set; }
        public string Message { get; set; }
        public string ReferenceType { get; set; }
        public string ReferenceCode { get; set; }
        public long? ReferenceId { get; set; }
    }
}
