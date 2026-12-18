using System;
using System.Collections.Generic;

namespace Web.Helpers
{
    public static class DisplayLabels
    {
        private static readonly IDictionary<string, string> StatusLabels =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "ChoDuyet", "Chờ duyệt" },
                { "DangHieuLuc", "Đang hiệu lực" },
                { "DaKetThuc", "Đã kết thúc" },
                { "TuChoi", "Từ chối" },
                { "ChoTiepNhan", "Chờ tiếp nhận" },
                { "DangXuLy", "Đang xử lý" },
                { "ChoVatTu", "Chờ vật tư" },
                { "HoanThanh", "Hoàn thành" },
                { "DaHuy", "Đã hủy" },
                { "DaDuyet", "Đã duyệt" },
                { "DaDen", "Đã đến" },
                { "DaVe", "Đã về" },
                { "ChuaThanhToan", "Chưa thanh toán" },
                { "ThanhToanMotPhan", "Thanh toán một phần" },
                { "DaThanhToan", "Đã thanh toán" },
                { "ChoXacNhan", "Chờ xác nhận" },
                { "ThanhCong", "Thành công" },
                { "ChoXuLy", "Chờ xử lý" },
                { "ThatBai", "Thất bại" },
                { "Moi", "Mới" },
                { "DangApDung", "Đang áp dụng" },
                { "NgungApDung", "Ngừng áp dụng" },
                { "Trong", "Phòng trống" },
                { "DangThue", "Đang thuê" },
                { "DaDat", "Đã đặt" },
                { "DangSuaChua", "Đang sửa chữa" },
                { "NgungHoatDong", "Ngừng hoạt động" },
                { "Thap", "Thấp" },
                { "BinhThuong", "Bình thường" },
                { "Cao", "Cao" },
                { "KhanCap", "Khẩn cấp" }
            };

        private static readonly IDictionary<string, string> BillingTypeLabels =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "TheoChiSo", "Theo chỉ số" },
                { "CoDinh", "Cố định" },
                { "TheoNguoi", "Theo người" },
                { "TheoXe", "Theo xe" },
                { "TheoSoLuong", "Theo số lượng" },
                { "TuNhap", "Nhập thủ công" }
            };

        private static readonly IDictionary<string, string> ServiceLabels =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "DIEN", "Tiền điện" },
                { "NUOC", "Tiền nước" },
                { "INTERNET", "Internet" },
                { "RAC", "Phí rác" },
                { "VE_SINH", "Phí vệ sinh" },
                { "GUI_XE", "Phí gửi xe" },
                { "QUAN_LY", "Phí quản lý" }
            };

        private static readonly IDictionary<string, string> UnitLabels =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "m3", "m³" },
                { "Phong", "phòng" },
                { "Xe", "xe" },
                { "Nguoi", "người" }
            };

        private static readonly IDictionary<string, string> ActionLabels =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "TaoHopDong", "Tạo hợp đồng" },
                { "CapNhatTrangThai", "Cập nhật trạng thái" },
                { "ThemThanhVien", "Thêm thành viên" },
                { "KetThucThanhVien", "Kết thúc thành viên" }
            };

        public static string Status(string value)
        {
            return GetLabel(StatusLabels, value);
        }

        public static string BillingType(string value)
        {
            return GetLabel(BillingTypeLabels, value);
        }

        public static string Service(string code, string value)
        {
            string label;
            return !string.IsNullOrWhiteSpace(code) &&
                ServiceLabels.TryGetValue(code, out label)
                    ? label
                    : value;
        }

        public static string Unit(string value)
        {
            return GetLabel(UnitLabels, value);
        }

        public static string Action(string value)
        {
            return GetLabel(ActionLabels, value);
        }

        private static string GetLabel(IDictionary<string, string> labels, string value)
        {
            string label;
            return !string.IsNullOrWhiteSpace(value) &&
                labels.TryGetValue(value, out label)
                    ? label
                    : value;
        }
    }
}
