# RoomManagement

## 🖥️ Desktop Version

<img width="1763" height="986" alt="Desktop Dashboard" src="https://github.com/user-attachments/assets/5abe8874-28b2-4963-b560-edbb06be8435" />

<img width="1763" height="887" alt="Desktop Page 2" src="https://github.com/user-attachments/assets/11102893-af7d-42f8-bbee-810b7a11a4be" />

<img width="1763" height="1029" alt="Desktop Page 3" src="https://github.com/user-attachments/assets/fb4ac194-969d-40ab-81f9-20f84aa8c57f" />

<img width="1763" height="853" alt="Desktop Page 4" src="https://github.com/user-attachments/assets/6a3ad9d9-f61e-4a88-b322-cc71b5107493" />

<img width="1763" height="853" alt="Desktop Page 5" src="https://github.com/user-attachments/assets/dbdb7b9a-8c27-46f0-821a-98d4ac3aa7f8" />

<img width="1763" height="922" alt="Desktop Page 6" src="https://github.com/user-attachments/assets/1c17d823-32e9-4193-a79b-3508b0c66e3e" />

---

## 📱 Mobile Version

<img width="515" height="1155" alt="Mobile Page 1" src="https://github.com/user-attachments/assets/f0501ad9-1555-4488-8811-62c565be9715" />

<img width="515" height="1696" alt="Mobile Page 2" src="https://github.com/user-attachments/assets/7d4c32ec-8478-4db8-aec3-d30e8e2d19f8" />

<img width="515" height="1591" alt="Mobile Page 3" src="https://github.com/user-attachments/assets/6b29a9e5-a444-445b-9aeb-6fa8f4cd5dc4" />

<img width="515" height="1155" alt="Mobile Page 4" src="https://github.com/user-attachments/assets/eef1052d-e238-4255-bb5e-ef80dc8fc082" />

<img width="515" height="1155" alt="Mobile Page 5" src="https://github.com/user-attachments/assets/9dbf4ce0-e30b-49bc-b4c6-83abcba87266" />

<img width="515" height="2005" alt="Mobile Page 6" src="https://github.com/user-attachments/assets/745e8150-576f-485e-b7e6-499c77664558" />

<img width="515" height="1155" alt="Mobile Page 7" src="https://github.com/user-attachments/assets/fbd7a043-e476-451f-a006-0bd9793b97a3" />

---

## Hóa đơn và thanh toán VietQR

- Hợp đồng lưu chỉ số điện/nước đầu kỳ và số xe ban đầu. Cơ sở dữ liệu cũ cần chạy `Web/Documents/UpgradeBillingContractFields.sql` trước khi cập nhật ứng dụng; cơ sở dữ liệu tạo mới đã có các cột này.
- Chủ trọ lập hóa đơn theo tháng trong mục **Hóa đơn**. Điện/nước được tính theo chỉ số tiêu thụ; phí theo xe, theo người và phí cố định áp dụng số lượng tương ứng. Dịch vụ nhập số lượng tùy chỉnh cho phép cập nhật theo thực tế từng kỳ. Giá được chụp vào chi tiết hóa đơn để giữ lịch sử.
- Khi lập hóa đơn, cư dân thuộc hợp đồng nhận thông báo trong tài khoản. Cư dân có thể quét mã VietQR hoặc gửi ảnh chứng từ để chủ trọ đối soát.

## Dùng thử, Gói sử dụng, Ngân hàng bắt buộc & Webhook/API

- Chạy script `Web/Documents/UpgradeSubscriptionAndBankWebhook.sql` trên SQL Server để tạo các bảng: `GoiDichVu`, `BangGiaGoiDichVu`, `DangKyGoiChuTro`, `DonMuaGoi`, `CauHinhNganHangHeThong`, `NhatKyWebhookNganHang` và bổ sung cột cho `TaiKhoanNganHang`.
- Phân hạng mặc định: **FREE** (`0–9` phòng miễn phí), **BASIC** (`10–20` phòng), **PRO** (`21–50` phòng), **ENTERPRISE** (`51+` phòng không giới hạn) với chu kỳ **3 tháng, 6 tháng, 1 năm, 2 năm** và **14 ngày dùng thử** (mỗi chủ trọ 1 lần).
- Toàn hệ thống dùng chung **1 ngân hàng bắt buộc** cấu hình tại `dbo.CauHinhNganHangHeThong` (không gán cứng trong `Web.config`). Chủ trọ bắt buộc liên kết tài khoản thuộc đúng ngân hàng này trong mục **Ngân hàng & Webhook**.
- **Webhook nhận giao dịch:** `POST /api/payment/webhook` (header `X-Api-Key` hoặc `Authorization: Bearer <key>` / `Apikey <key>` khớp `SHA-256` hex lưu trong `CauHinhNganHangHeThong.WebhookApiKeyHash`). Hỗ trợ payload đơn/mảng theo định dạng phổ biến (SePay, Casso, Direct Webhook). Tự động kích hoạt đơn mua gói (`PKG-...`) và gạch nợ hóa đơn phòng (`RC-...`) kèm chống xử lý trùng (`UNIQUE MaGiaoDichNganHang`).
- **Chủ động gọi API đối soát (Pull):** Cấu hình `ApiEndpoint` và biến môi trường/appSettings `ApiKeyEnvName` trong `CauHinhNganHangHeThong`, sau đó gọi `POST /api/payment/sync` hoặc bấm **Đồng bộ API ngân hàng** trong mục **Ngân hàng & Webhook**.

## Mobile App API v1 (Chủ trọ & Nhân viên)

- Xác thực stateless bằng **JWT Bearer (HS256)** — không cần thêm package ngoài. Cấu hình biến môi trường `ROOMCARE_JWT_SECRET` hoặc `appSettings["JwtSecretKey"]` khi triển khai (`JwtExpireMinutes` mặc định 7 ngày).
- Xem danh sách đầy đủ các endpoint tại `Web/Documents/MobileApiSpec.md`:
  - Auth: `/api/v1/auth/...` (đăng nhập, đăng ký chủ trọ, hoàn thiện hồ sơ, đổi mật khẩu lần đầu, `/me`).
  - Chủ trọ: `/api/v1/owner/...` (dashboard, khu/dãy/tầng/phòng, nhân viên, cư dân, hợp đồng, lịch sử cư trú, dịch vụ & giá, hóa đơn, duyệt chứng từ, gói dịch vụ & dùng thử, ngân hàng bắt buộc & đồng bộ webhook).
  - Nhân viên: `/api/v1/employee/...` (dashboard phân quyền theo vai trò, sửa chữa, đăng ký khách, cư dân đang ở, hóa đơn, chứng từ, thông báo).
