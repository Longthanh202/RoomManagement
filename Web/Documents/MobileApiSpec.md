# RoomCare Mobile API v1 (Chủ trọ & Nhân viên)

## Xác thực (JWT Bearer)
- Tất cả endpoint (trừ `/login`, `/register-owner`) yêu cầu header:
  `Authorization: Bearer <accessToken>`
- Cấu hình bảo mật khi triển khai (không commit secret thật):
  - Biến môi trường `ROOMCARE_JWT_SECRET` hoặc `appSettings["JwtSecretKey"]` (khóa ký HS256 tối thiểu 32 ký tự).
  - `appSettings["JwtExpireMinutes"]` (tùy chọn, mặc định `10080` = 7 ngày).
- Định dạng phản hồi chuẩn:
  ```json
  { "success": true, "message": "...", "data": { ... } }
  ```
  Lỗi:
  ```json
  { "success": false, "code": "ERROR_CODE", "message": "...", "errors": { ... } }
  ```

## 1. Auth (`/api/v1/auth/...`)
| Method | Endpoint | Mô tả |
|---|---|---|
| `POST` | `/api/v1/auth/login` | Đăng nhập (`ChuTro` / `NhanVien`), trả về `accessToken` + thông tin user. |
| `POST` | `/api/v1/auth/register-owner` | Đăng ký tài khoản Chủ trọ mới. |
| `GET` | `/api/v1/auth/me` | Lấy hồ sơ người dùng hiện tại. |
| `POST` | `/api/v1/auth/complete-owner-profile` | Hoàn thiện hồ sơ Chủ trọ. |
| `POST` | `/api/v1/auth/change-password` | Đổi mật khẩu Nhân viên (trả về token mới với `requiresPasswordChange: false`). |
| `POST` | `/api/v1/auth/notifications/{id}/read` | Đánh dấu thông báo đã đọc. |

## 2. Phân hệ Chủ trọ (`/api/v1/owner/...` — chỉ role `ChuTro`)
| Method | Endpoint | Mô tả |
|---|---|---|
| `GET` | `/api/v1/owner/dashboard` | Thống kê tổng quan, hợp đồng chờ duyệt, gói dịch vụ hiện tại. |
| `GET` | `/api/v1/owner/properties` | Cây `KhuTro -> DayTro -> Tang -> Phong` và danh sách phòng. |
| `POST` | `/api/v1/owner/khu-tro` | Tạo khu trọ. |
| `POST` | `/api/v1/owner/day-tro` | Tạo dãy trọ. |
| `POST` | `/api/v1/owner/tang` | Tạo tầng. |
| `POST` | `/api/v1/owner/phong` | Tạo phòng (có kiểm tra hạn mức gói dịch vụ). |
| `GET` | `/api/v1/owner/employees` | Danh sách nhân viên & khu trọ phụ trách. |
| `POST` | `/api/v1/owner/employees` | Tạo tài khoản nhân viên (`QUANLY`, `KETOAN`, `KYTHUAT`, `LETAN`). |
| `POST` | `/api/v1/owner/employees/assign` | Phân công nhân viên phụ trách khu trọ. |
| `GET` | `/api/v1/owner/residents` | Danh sách cư dân & phòng hiện tại. |
| `POST` | `/api/v1/owner/residents` | Tạo tài khoản cư dân + hợp đồng chờ duyệt. |
| `GET` | `/api/v1/owner/contracts` | Danh sách hợp đồng, thành viên & lịch sử thay đổi. |
| `POST` | `/api/v1/owner/contracts/status` | Duyệt (`DangHieuLuc`), từ chối (`TuChoi`) hoặc kết thúc (`DaKetThuc`). |
| `POST` | `/api/v1/owner/contracts/members` | Thêm thành viên vào hợp đồng. |
| `POST` | `/api/v1/owner/contracts/members/end` | Kết thúc cư trú thành viên. |
| `GET` | `/api/v1/owner/occupancy-history` | Lịch sử cư trú. |
| `GET` | `/api/v1/owner/services` | Danh mục dịch vụ & lịch sử bảng giá. |
| `POST` | `/api/v1/owner/services` | Thêm dịch vụ mới. |
| `POST` | `/api/v1/owner/services/pricing` | Cập nhật giá dịch vụ theo khu trọ. |
| `GET` | `/api/v1/owner/invoices?month=&year=` | Hợp đồng đủ điều kiện lập hóa đơn + lịch sử hóa đơn có lọc kỳ. |
| `POST` | `/api/v1/owner/invoices` | Lập hóa đơn tháng và gửi thông báo cư dân. |
| `GET` | `/api/v1/owner/payments/pending` | Danh sách chứng từ chuyển khoản chờ xác nhận. |
| `GET` | `/api/v1/owner/payments/{id}/proof` | Tải/xem ảnh chứng từ (yêu cầu Bearer token). |
| `POST` | `/api/v1/owner/payments/{id}/confirm` | Xác nhận ảnh chứng từ thanh toán của cư dân. |
| `POST` | `/api/v1/owner/invoices/confirm-manual` | Xác nhận thu tiền thủ công (tiền mặt/chuyển khoản). |
| `POST` | `/api/v1/owner/settings/contract-reminder` | Bật/tắt nhắc hợp đồng sắp hết hạn (`{ "enabled": true }`). |
| `GET` | `/api/v1/owner/notifications` | Danh sách thông báo + số chưa đọc. |
| `POST` | `/api/v1/owner/notifications/{id}/read` | Đánh dấu thông báo đã đọc. |
| `GET` | `/api/v1/owner/subscriptions` | Gói hiện tại, bảng gói/chu kỳ, đơn mua kèm QR, lịch sử. |
| `POST` | `/api/v1/owner/subscriptions/trial` | Kích hoạt dùng thử (`{ "goiDichVuId": 2 }`). |
| `POST` | `/api/v1/owner/subscriptions/orders` | Tạo đơn mua/gia hạn gói (`{ "bangGiaGoiDichVuId": 1 }`). |
| `POST` | `/api/v1/owner/subscriptions/orders/{id}/cancel` | Hủy đơn mua gói đang chờ. |
| `GET` | `/api/v1/owner/bank` | Thông tin ngân hàng bắt buộc, tài khoản đã liên kết & log webhook. |
| `POST` | `/api/v1/owner/bank` | Lưu/cập nhật tài khoản ngân hàng bắt buộc. |
| `POST` | `/api/v1/owner/bank/sync` | Chủ động gọi API đối soát ngân hàng. |

## 3. Phân hệ Nhân viên (`/api/v1/employee/...` — chỉ role `NhanVien`)
> Nếu tài khoản nhân viên có `YeuCauDoiMatKhau = true`, API trả về HTTP `403` với `code: "PASSWORD_CHANGE_REQUIRED"` cho tới khi đổi mật khẩu qua `/api/v1/auth/change-password`.

| Method | Endpoint | Mô tả |
|---|---|---|
| `GET` | `/api/v1/employee/dashboard?month=&year=` | Tổng quan, quyền theo vai trò, khu trọ phụ trách. |
| `GET` | `/api/v1/employee/repairs` | Yêu cầu sửa chữa trong khu phụ trách (Quản lý / Kỹ thuật). |
| `POST` | `/api/v1/employee/repairs/status` | Cập nhật tiến độ sửa chữa. |
| `GET` | `/api/v1/employee/guests` | Đăng ký khách trong khu phụ trách (Quản lý / Lễ tân). |
| `POST` | `/api/v1/employee/guests/status` | Duyệt / Check-in / Check-out / Hủy khách. |
| `GET` | `/api/v1/employee/residents` | Danh sách hợp đồng & cư dân đang ở (Quản lý / Lễ tân). |
| `GET` | `/api/v1/employee/invoices?month=&year=` | Danh sách hóa đơn trong khu phụ trách (Quản lý / Kế toán). |
| `GET` | `/api/v1/employee/payments/{id}/proof` | Tải/xem ảnh chứng từ hóa đơn. |
| `GET` | `/api/v1/employee/notifications` | Danh sách thông báo + số chưa đọc. |
| `POST` | `/api/v1/employee/notifications/{id}/read` | Đánh dấu thông báo đã đọc. |
