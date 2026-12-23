using System;
using System.Collections.Generic;

namespace Web.Helpers
{
    public static class MessageCodes
    {
        public const string OwnerRegistered = "02001";
        public const string OwnerProfileCompleted = "02002";
        public const string BoardingHouseCreated = "02003";
        public const string BuildingCreated = "02004";
        public const string FloorCreated = "02005";
        public const string RoomCreated = "02006";
        public const string EmployeeCreated = "02007";
        public const string ResidentCreated = "02008";
        public const string EmployeeAssigned = "02009";
        public const string RoomMemberAdded = "02010";
        public const string RoomMemberUpdated = "02011";
        public const string ContractStatusUpdated = "02012";
        public const string ServiceCreated = "02013";
        public const string ServicePriceUpdated = "02014";
        public const string InvoiceGenerated = "02015";
        public const string RepairRequestSent = "02016";
        public const string GuestRegistrationSent = "02017";
        public const string RepairStatusUpdated = "02018";
        public const string GuestRegistrationUpdated = "02019";
        public const string PaymentProofSubmitted = "02020";
        public const string InvoicePaymentConfirmed = "02021";

        public const string InvalidBoardingHouse = "05001";
        public const string InvalidBuilding = "05002";
        public const string InvalidFloor = "05003";
        public const string InvalidRoom = "05004";
        public const string InvalidEmployee = "05005";
        public const string InvalidResident = "05006";
        public const string InvalidEmployeeAssignment = "05007";
        public const string InvalidRoomMember = "05008";
        public const string InvalidRoomMemberDetails = "05009";
        public const string InvalidContract = "05010";
        public const string InvalidService = "05011";
        public const string InvalidServicePrice = "05012";
        public const string InvalidInvoice = "05013";
        public const string OwnerNotificationNotFound = "05014";
        public const string AccountNotificationNotFound = "05015";
        public const string InvalidCredentials = "05016";
        public const string InvalidCurrentPassword = "05017";
        public const string PaymentProofRequired = "05018";
        public const string PaymentProofTooLarge = "05019";
        public const string InvalidPaymentProof = "05020";
        public const string PaymentProofNotFound = "05021";
        public const string InvalidInvoicePayment = "05022";

        public const string ReviewInformation = "07001";
    }

    public static class MessageCatalog
    {
        private static readonly IDictionary<string, string> Messages =
            new Dictionary<string, string>
            {
                { MessageCodes.OwnerRegistered, "Đăng ký tài khoản chủ trọ thành công!" },
                { MessageCodes.OwnerProfileCompleted, "Đã hoàn thiện hồ sơ chủ trọ." },
                { MessageCodes.BoardingHouseCreated, "Đã tạo khu trọ." },
                { MessageCodes.BuildingCreated, "Đã tạo dãy trọ." },
                { MessageCodes.FloorCreated, "Đã tạo tầng." },
                { MessageCodes.RoomCreated, "Đã tạo phòng." },
                { MessageCodes.EmployeeCreated, "Đã tạo tài khoản nhân viên." },
                { MessageCodes.ResidentCreated, "Đã tạo tài khoản cư dân và hợp đồng ở trạng thái chờ duyệt." },
                { MessageCodes.EmployeeAssigned, "Đã phân công nhân viên." },
                { MessageCodes.RoomMemberAdded, "Đã thêm thành viên vào hợp đồng và lịch sử cư trú." },
                { MessageCodes.RoomMemberUpdated, "Đã cập nhật thành viên và lịch sử cư trú." },
                { MessageCodes.ContractStatusUpdated, "Đã cập nhật trạng thái hợp đồng." },
                { MessageCodes.ServiceCreated, "Đã thêm dịch vụ." },
                { MessageCodes.ServicePriceUpdated, "Đã cập nhật giá dịch vụ." },
                { MessageCodes.InvoiceGenerated, "Đã lập hóa đơn và gửi thông báo cho cư dân." },
                { MessageCodes.RepairRequestSent, "Đã gửi yêu cầu sửa chữa." },
                { MessageCodes.GuestRegistrationSent, "Đã gửi đăng ký khách chờ lễ tân xác nhận." },
                { MessageCodes.RepairStatusUpdated, "Đã cập nhật tiến độ sửa chữa." },
                { MessageCodes.GuestRegistrationUpdated, "Đã cập nhật đăng ký khách." },
                { MessageCodes.PaymentProofSubmitted, "Đã gửi chứng từ thanh toán. Chủ trọ sẽ xác nhận sau khi kiểm tra." },
                { MessageCodes.InvoicePaymentConfirmed, "Đã xác nhận thanh toán hóa đơn." },

                { MessageCodes.InvalidBoardingHouse, "Vui lòng kiểm tra lại thông tin khu trọ." },
                { MessageCodes.InvalidBuilding, "Vui lòng kiểm tra lại thông tin dãy trọ." },
                { MessageCodes.InvalidFloor, "Vui lòng kiểm tra lại số tầng." },
                { MessageCodes.InvalidRoom, "Vui lòng kiểm tra lại thông tin phòng." },
                { MessageCodes.InvalidEmployee, "Vui lòng kiểm tra lại thông tin nhân viên." },
                { MessageCodes.InvalidResident, "Vui lòng kiểm tra lại thông tin cư dân." },
                { MessageCodes.InvalidEmployeeAssignment, "Vui lòng kiểm tra lại thông tin phân công." },
                { MessageCodes.InvalidRoomMember, "Vui lòng kiểm tra lại thành viên và hợp đồng." },
                { MessageCodes.InvalidRoomMemberDetails, "Vui lòng kiểm tra lại thông tin thành viên." },
                { MessageCodes.InvalidContract, "Vui lòng kiểm tra lại thông tin hợp đồng." },
                { MessageCodes.InvalidService, "Vui lòng kiểm tra lại thông tin dịch vụ." },
                { MessageCodes.InvalidServicePrice, "Vui lòng kiểm tra lại đơn giá dịch vụ." },
                { MessageCodes.InvalidInvoice, "Vui lòng kiểm tra lại thông tin lập hóa đơn." },
                { MessageCodes.OwnerNotificationNotFound, "Không tìm thấy thông báo trong tài khoản của bạn." },
                { MessageCodes.AccountNotificationNotFound, "Không tìm thấy thông báo trong tài khoản này." },
                { MessageCodes.InvalidCredentials, "Tên đăng nhập hoặc mật khẩu không chính xác." },
                { MessageCodes.InvalidCurrentPassword, "Mật khẩu hiện tại không chính xác." },
                { MessageCodes.PaymentProofRequired, "Vui lòng chọn ảnh chuyển khoản định dạng JPG hoặc PNG." },
                { MessageCodes.PaymentProofTooLarge, "Ảnh chuyển khoản không được vượt quá 2 MB." },
                { MessageCodes.InvalidPaymentProof, "Ảnh chuyển khoản không hợp lệ. Vui lòng chọn ảnh JPG hoặc PNG rõ nét." },
                { MessageCodes.PaymentProofNotFound, "Không tìm thấy chứng từ thanh toán." },
                { MessageCodes.InvalidInvoicePayment, "Không tìm thấy khoản thanh toán đang chờ xác nhận." },

                { MessageCodes.ReviewInformation, "Vui lòng kiểm tra thông tin trước khi tiếp tục." }
            };

        public static string Get(string code)
        {
            string message;
            if (!Messages.TryGetValue(code, out message))
            {
                throw new ArgumentException("Unknown message code.", "code");
            }

            return message;
        }
    }
}
