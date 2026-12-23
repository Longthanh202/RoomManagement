# RoomManagement

## Hóa đơn và thanh toán VietQR

- Hợp đồng lưu chỉ số điện/nước đầu kỳ và số xe ban đầu. Cơ sở dữ liệu cũ cần chạy `Web/Documents/UpgradeBillingContractFields.sql` trước khi cập nhật ứng dụng; cơ sở dữ liệu tạo mới đã có các cột này.
- Chủ trọ lập hóa đơn theo tháng trong mục **Hóa đơn**. Điện/nước được tính theo chỉ số tiêu thụ; phí theo xe, theo người và phí cố định áp dụng số lượng tương ứng. Dịch vụ nhập số lượng tùy chỉnh cho phép cập nhật theo thực tế từng kỳ. Giá được chụp vào chi tiết hóa đơn để giữ lịch sử.
- Khi lập hóa đơn, cư dân thuộc hợp đồng nhận thông báo trong tài khoản. Hóa đơn chỉ xuất hiện QR cho khoản còn nợ sau khi cấu hình đủ `VietQrBankCode`, `VietQrAccountNumber` và `VietQrAccountName` trong `Web.config` của môi trường triển khai. Không đưa thông tin tài khoản thật vào kho mã.
- QR VietQR khởi tạo lệnh chuyển khoản, không tự xác nhận tiền vào tài khoản; chủ trọ vẫn cần xác nhận thanh toán để cập nhật hóa đơn.

## Dùng thử, Gói sử dụng, Ngân hàng bắt buộc & Webhook/API

- Chạy script `Web/Documents/UpgradeSubscriptionAndBankWebhook.sql` trên SQL Server để tạo các bảng: `GoiDichVu`, `BangGiaGoiDichVu`, `DangKyGoiChuTro`, `DonMuaGoi`, `CauHinhNganHangHeThong`, `NhatKyWebhookNganHang` và bổ sung cột cho `TaiKhoanNganHang`.
- Phân hạng mặc định: **FREE** (`0–9` phòng miễn phí), **BASIC** (`10–20` phòng), **PRO** (`21–50` phòng), **ENTERPRISE** (`51+` phòng không giới hạn) với chu kỳ **3 tháng, 6 tháng, 1 năm, 2 năm** và **14 ngày dùng thử** (mỗi chủ trọ 1 lần).
- Toàn hệ thống dùng chung **1 ngân hàng bắt buộc** cấu hình tại `dbo.CauHinhNganHangHeThong` (không gán cứng trong `Web.config`). Chủ trọ bắt buộc liên kết tài khoản thuộc đúng ngân hàng này trong mục **Ngân hàng & Webhook**.
- **Webhook nhận giao dịch:** `POST /api/payment/webhook` (header `X-Api-Key` hoặc `Authorization: Bearer <key>` / `Apikey <key>` khớp `SHA-256` hex lưu trong `CauHinhNganHangHeThong.WebhookApiKeyHash`). Hỗ trợ payload đơn/mảng theo định dạng phổ biến (SePay, Casso, Direct Webhook). Tự động kích hoạt đơn mua gói (`PKG-...`) và gạch nợ hóa đơn phòng (`RC-...`) kèm chống xử lý trùng (`UNIQUE MaGiaoDichNganHang`).
- **Chủ động gọi API đối soát (Pull):** Cấu hình `ApiEndpoint` và biến môi trường/appSettings `ApiKeyEnvName` trong `CauHinhNganHangHeThong`, sau đó gọi `POST /api/payment/sync` hoặc bấm **Đồng bộ API ngân hàng** trong mục **Ngân hàng & Webhook**.