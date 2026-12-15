# RoomManagement

## Hóa đơn và thanh toán VietQR

- Hợp đồng lưu chỉ số điện/nước đầu kỳ và số xe ban đầu. Cơ sở dữ liệu cũ cần chạy `Web/Documents/UpgradeBillingContractFields.sql` trước khi cập nhật ứng dụng; cơ sở dữ liệu tạo mới đã có các cột này.
- Chủ trọ lập hóa đơn theo tháng trong mục **Hóa đơn**. Điện/nước được tính theo chỉ số tiêu thụ; phí theo xe, theo người và phí cố định áp dụng số lượng tương ứng. Dịch vụ nhập số lượng tùy chỉnh cho phép cập nhật theo thực tế từng kỳ. Giá được chụp vào chi tiết hóa đơn để giữ lịch sử.
- Khi lập hóa đơn, cư dân thuộc hợp đồng nhận thông báo trong tài khoản. Hóa đơn chỉ xuất hiện QR cho khoản còn nợ sau khi cấu hình đủ `VietQrBankCode`, `VietQrAccountNumber` và `VietQrAccountName` trong `Web.config` của môi trường triển khai. Không đưa thông tin tài khoản thật vào kho mã.
- QR VietQR khởi tạo lệnh chuyển khoản, không tự xác nhận tiền vào tài khoản; chủ trọ vẫn cần xác nhận thanh toán để cập nhật hóa đơn.