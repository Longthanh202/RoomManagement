using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace Web
{
    public class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");


            routes.MapRoute(
                name: "RegisterOwner",
                url: "register",
                defaults: new
                {
                    controller = "Account",
                    action = "RegisterOwner"
                });

            routes.MapRoute(
                name: "Login",
                url: "login",
                defaults: new
                {
                    controller = "Account",
                    action = "Login"
                }
            );

            routes.MapRoute(
                name: "Logout",
                url: "logout",
                defaults: new
                {
                    controller = "Account",
                    action = "Logout"
                });

            routes.MapRoute(
                name: "MemberPortal",
                url: "portal",
                defaults: new
                {
                    controller = "Account",
                    action = "Portal"
                });

            routes.MapRoute(
                name: "MemberNotificationRead",
                url: "portal/thong-bao/read/{id}",
                defaults: new
                {
                    controller = "Account",
                    action = "MarkMemberNotificationRead"
                });

            routes.MapRoute(
                name: "ResidentDashboard",
                url: "cu-dan",
                defaults: new
                {
                    controller = "Resident",
                    action = "Index"
                });

            routes.MapRoute(
                name: "ResidentCreateRepair",
                url: "cu-dan/yeu-cau-sua-chua",
                defaults: new
                {
                    controller = "Resident",
                    action = "CreateRepairRequest"
                });

            routes.MapRoute(
                name: "ResidentRegisterGuest",
                url: "cu-dan/dang-ky-khach",
                defaults: new
                {
                    controller = "Resident",
                    action = "RegisterGuest"
                });

            routes.MapRoute(
                name: "ResidentSubmitInvoicePaymentProof",
                url: "cu-dan/hoa-don/{id}/da-thanh-toan",
                defaults: new
                {
                    controller = "Resident",
                    action = "SubmitInvoicePaymentProof"
                });

            routes.MapRoute(
                name: "ResidentInvoicePaymentProof",
                url: "cu-dan/thanh-toan/{id}/chung-tu",
                defaults: new
                {
                    controller = "Resident",
                    action = "InvoicePaymentProof"
                });

            routes.MapRoute(
                name: "OwnerConfirmInvoicePayment",
                url: "owner/thanh-toan/{id}/xac-nhan",
                defaults: new
                {
                    controller = "Owner",
                    action = "ConfirmInvoicePayment"
                });

            routes.MapRoute(
                name: "OwnerInvoicePaymentProof",
                url: "owner/thanh-toan/{id}/chung-tu",
                defaults: new
                {
                    controller = "Owner",
                    action = "InvoicePaymentProof"
                });

            routes.MapRoute(
                name: "EmployeeInvoicePaymentProof",
                url: "nhan-vien/thanh-toan/{id}/chung-tu",
                defaults: new
                {
                    controller = "Employee",
                    action = "InvoicePaymentProof"
                });

            routes.MapRoute(
                name: "EmployeeDashboard",
                url: "nhan-vien",
                defaults: new
                {
                    controller = "Employee",
                    action = "Index"
                });

            routes.MapRoute(
                name: "EmployeeUpdateRepair",
                url: "nhan-vien/yeu-cau-sua-chua/cap-nhat",
                defaults: new
                {
                    controller = "Employee",
                    action = "UpdateRepairStatus"
                });

            routes.MapRoute(
                name: "EmployeeUpdateGuest",
                url: "nhan-vien/dang-ky-khach/cap-nhat",
                defaults: new
                {
                    controller = "Employee",
                    action = "UpdateGuestStatus"
                });

            routes.MapRoute(
                name: "CompleteOwnerProfile",
                url: "owner/profile/complete",
                defaults: new
                {
                    controller = "Account",
                    action = "CompleteOwnerProfile"
                });

            routes.MapRoute(
                name: "OwnerCreateKhuTro",
                url: "owner/khu-tro/create",
                defaults: new
                {
                    controller = "Owner",
                    action = "CreateKhuTro"
                });

            routes.MapRoute(
                name: "OwnerCreateDayTro",
                url: "owner/day-tro/create",
                defaults: new
                {
                    controller = "Owner",
                    action = "CreateDayTro"
                });

            routes.MapRoute(
                name: "OwnerCreateFloor",
                url: "owner/tang/create",
                defaults: new
                {
                    controller = "Owner",
                    action = "CreateFloor"
                });

            routes.MapRoute(
                name: "OwnerCreateRoom",
                url: "owner/phong/create",
                defaults: new
                {
                    controller = "Owner",
                    action = "CreateRoom"
                });

            routes.MapRoute(
                name: "OwnerCreateEmployee",
                url: "owner/nhan-vien/create",
                defaults: new
                {
                    controller = "Owner",
                    action = "CreateEmployee"
                });

            routes.MapRoute(
                name: "OwnerCreateResident",
                url: "owner/cu-dan/create",
                defaults: new
                {
                    controller = "Owner",
                    action = "CreateResident"
                });

            routes.MapRoute(
                name: "OwnerAssignEmployee",
                url: "owner/nhan-vien/assign",
                defaults: new
                {
                    controller = "Owner",
                    action = "AssignEmployee"
                });

            routes.MapRoute(
                name: "OwnerAddRoomMember",
                url: "owner/hop-dong/thanh-vien/add",
                defaults: new
                {
                    controller = "Owner",
                    action = "AddRoomMember"
                });

            routes.MapRoute(
                name: "OwnerEndRoomMember",
                url: "owner/hop-dong/thanh-vien/end",
                defaults: new
                {
                    controller = "Owner",
                    action = "EndRoomMember"
                });

            routes.MapRoute(
                name: "OwnerUpdateContract",
                url: "owner/hop-dong/status",
                defaults: new
                {
                    controller = "Owner",
                    action = "UpdateContract"
                });

            routes.MapRoute(
                name: "OwnerCreateService",
                url: "owner/dich-vu/create",
                defaults: new
                {
                    controller = "Owner",
                    action = "CreateService"
                });

            routes.MapRoute(
                name: "OwnerSetServicePrice",
                url: "owner/dich-vu/pricing",
                defaults: new
                {
                    controller = "Owner",
                    action = "SetServicePrice"
                });

            routes.MapRoute(
                name: "OwnerGenerateMonthlyInvoice",
                url: "owner/hoa-don/create",
                defaults: new
                {
                    controller = "Owner",
                    action = "GenerateMonthlyInvoice"
                });

            routes.MapRoute(
                name: "OwnerMarkNotificationRead",
                url: "owner/thong-bao/read/{id}",
                defaults: new
                {
                    controller = "Owner",
                    action = "MarkNotificationRead"
                });

            routes.MapRoute(
                name: "OwnerStartTrial",
                url: "owner/goi-dich-vu/dung-thu",
                defaults: new
                {
                    controller = "Owner",
                    action = "StartTrial"
                });

            routes.MapRoute(
                name: "OwnerCreateSubscriptionOrder",
                url: "owner/goi-dich-vu/mua",
                defaults: new
                {
                    controller = "Owner",
                    action = "CreateSubscriptionOrder"
                });

            routes.MapRoute(
                name: "OwnerCancelSubscriptionOrder",
                url: "owner/goi-dich-vu/huy",
                defaults: new
                {
                    controller = "Owner",
                    action = "CancelSubscriptionOrder"
                });

            routes.MapRoute(
                name: "OwnerSaveBankAccount",
                url: "owner/ngan-hang/save",
                defaults: new
                {
                    controller = "Owner",
                    action = "SaveBankAccount"
                });

            routes.MapRoute(
                name: "OwnerConfirmInvoicePaymentManual",
                url: "owner/hoa-don/xac-nhan-thanh-toan",
                defaults: new
                {
                    controller = "Owner",
                    action = "ConfirmInvoicePaymentManual"
                });

            routes.MapRoute(
                name: "OwnerSyncBankTransactions",
                url: "owner/ngan-hang/doi-soat",
                defaults: new
                {
                    controller = "Owner",
                    action = "SyncBankTransactions"
                });

            routes.MapRoute(
                name: "PaymentWebhookReceive",
                url: "api/payment/webhook",
                defaults: new
                {
                    controller = "PaymentWebhook",
                    action = "Receive"
                });

            routes.MapRoute(
                name: "PaymentWebhookSync",
                url: "api/payment/sync",
                defaults: new
                {
                    controller = "PaymentWebhook",
                    action = "Sync"
                });

            // ===== MOBILE API v1: AUTH =====
            routes.MapRoute("MobileApiAuthLogin", "api/v1/auth/login",
                new { controller = "MobileAuthApi", action = "Login" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiAuthRegisterOwner", "api/v1/auth/register-owner",
                new { controller = "MobileAuthApi", action = "RegisterOwner" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiAuthMe", "api/v1/auth/me",
                new { controller = "MobileAuthApi", action = "Me" },
                new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute("MobileApiAuthCompleteOwnerProfile", "api/v1/auth/complete-owner-profile",
                new { controller = "MobileAuthApi", action = "CompleteOwnerProfile" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiAuthChangePassword", "api/v1/auth/change-password",
                new { controller = "MobileAuthApi", action = "ChangePassword" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiAuthNotificationRead", "api/v1/auth/notifications/{id}/read",
                new { controller = "MobileAuthApi", action = "MarkNotificationRead" },
                new { httpMethod = new HttpMethodConstraint("POST"), id = @"\d+" });

            // ===== MOBILE API v1: OWNER =====
            routes.MapRoute("MobileApiOwnerDashboard", "api/v1/owner/dashboard",
                new { controller = "OwnerMobileApi", action = "Dashboard" },
                new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute("MobileApiOwnerProperties", "api/v1/owner/properties",
                new { controller = "OwnerMobileApi", action = "Properties" },
                new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute("MobileApiOwnerCreateKhuTro", "api/v1/owner/khu-tro",
                new { controller = "OwnerMobileApi", action = "CreateKhuTro" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiOwnerCreateDayTro", "api/v1/owner/day-tro",
                new { controller = "OwnerMobileApi", action = "CreateDayTro" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiOwnerCreateFloor", "api/v1/owner/tang",
                new { controller = "OwnerMobileApi", action = "CreateFloor" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiOwnerCreateRoom", "api/v1/owner/phong",
                new { controller = "OwnerMobileApi", action = "CreateRoom" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiOwnerEmployeesGet", "api/v1/owner/employees",
                new { controller = "OwnerMobileApi", action = "Employees" },
                new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute("MobileApiOwnerEmployeesPost", "api/v1/owner/employees",
                new { controller = "OwnerMobileApi", action = "CreateEmployee" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiOwnerEmployeesAssign", "api/v1/owner/employees/assign",
                new { controller = "OwnerMobileApi", action = "AssignEmployee" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiOwnerResidentsGet", "api/v1/owner/residents",
                new { controller = "OwnerMobileApi", action = "Residents" },
                new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute("MobileApiOwnerResidentsPost", "api/v1/owner/residents",
                new { controller = "OwnerMobileApi", action = "CreateResident" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiOwnerContracts", "api/v1/owner/contracts",
                new { controller = "OwnerMobileApi", action = "Contracts" },
                new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute("MobileApiOwnerContractsStatus", "api/v1/owner/contracts/status",
                new { controller = "OwnerMobileApi", action = "UpdateContractStatus" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiOwnerContractsMembersAdd", "api/v1/owner/contracts/members",
                new { controller = "OwnerMobileApi", action = "AddRoomMember" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiOwnerContractsMembersEnd", "api/v1/owner/contracts/members/end",
                new { controller = "OwnerMobileApi", action = "EndRoomMember" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiOwnerOccupancyHistory", "api/v1/owner/occupancy-history",
                new { controller = "OwnerMobileApi", action = "OccupancyHistory" },
                new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute("MobileApiOwnerServicesGet", "api/v1/owner/services",
                new { controller = "OwnerMobileApi", action = "Services" },
                new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute("MobileApiOwnerServicesPost", "api/v1/owner/services",
                new { controller = "OwnerMobileApi", action = "CreateService" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiOwnerServicesPricing", "api/v1/owner/services/pricing",
                new { controller = "OwnerMobileApi", action = "SetServicePrice" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiOwnerInvoicesGet", "api/v1/owner/invoices",
                new { controller = "OwnerMobileApi", action = "Invoices" },
                new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute("MobileApiOwnerInvoicesPost", "api/v1/owner/invoices",
                new { controller = "OwnerMobileApi", action = "GenerateInvoice" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiOwnerInvoicesConfirmManual", "api/v1/owner/invoices/confirm-manual",
                new { controller = "OwnerMobileApi", action = "ConfirmInvoicePaymentManual" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiOwnerPaymentsPending", "api/v1/owner/payments/pending",
                new { controller = "OwnerMobileApi", action = "PendingPayments" },
                new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute("MobileApiOwnerPaymentProof", "api/v1/owner/payments/{id}/proof",
                new { controller = "OwnerMobileApi", action = "PaymentProof" },
                new { httpMethod = new HttpMethodConstraint("GET"), id = @"\d+" });

            routes.MapRoute("MobileApiOwnerPaymentConfirm", "api/v1/owner/payments/{id}/confirm",
                new { controller = "OwnerMobileApi", action = "ConfirmPaymentProof" },
                new { httpMethod = new HttpMethodConstraint("POST"), id = @"\d+" });

            routes.MapRoute("MobileApiOwnerContractReminder", "api/v1/owner/settings/contract-reminder",
                new { controller = "OwnerMobileApi", action = "SetContractReminder" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiOwnerNotifications", "api/v1/owner/notifications",
                new { controller = "OwnerMobileApi", action = "Notifications" },
                new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute("MobileApiOwnerNotificationRead", "api/v1/owner/notifications/{id}/read",
                new { controller = "OwnerMobileApi", action = "MarkNotificationRead" },
                new { httpMethod = new HttpMethodConstraint("POST"), id = @"\d+" });

            routes.MapRoute("MobileApiOwnerSubscriptions", "api/v1/owner/subscriptions",
                new { controller = "OwnerMobileApi", action = "Subscriptions" },
                new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute("MobileApiOwnerSubscriptionsTrial", "api/v1/owner/subscriptions/trial",
                new { controller = "OwnerMobileApi", action = "StartTrial" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiOwnerSubscriptionsOrderCreate", "api/v1/owner/subscriptions/orders",
                new { controller = "OwnerMobileApi", action = "CreateSubscriptionOrder" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiOwnerSubscriptionsOrderCancel", "api/v1/owner/subscriptions/orders/{id}/cancel",
                new { controller = "OwnerMobileApi", action = "CancelSubscriptionOrder" },
                new { httpMethod = new HttpMethodConstraint("POST"), id = @"\d+" });

            routes.MapRoute("MobileApiOwnerBankGet", "api/v1/owner/bank",
                new { controller = "OwnerMobileApi", action = "BankSettings" },
                new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute("MobileApiOwnerBankPost", "api/v1/owner/bank",
                new { controller = "OwnerMobileApi", action = "SaveBankAccount" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiOwnerBankSync", "api/v1/owner/bank/sync",
                new { controller = "OwnerMobileApi", action = "SyncBank" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            // ===== MOBILE API v1: EMPLOYEE =====
            routes.MapRoute("MobileApiEmployeeDashboard", "api/v1/employee/dashboard",
                new { controller = "EmployeeMobileApi", action = "Dashboard" },
                new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute("MobileApiEmployeeRepairs", "api/v1/employee/repairs",
                new { controller = "EmployeeMobileApi", action = "Repairs" },
                new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute("MobileApiEmployeeRepairsStatus", "api/v1/employee/repairs/status",
                new { controller = "EmployeeMobileApi", action = "UpdateRepairStatus" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiEmployeeGuests", "api/v1/employee/guests",
                new { controller = "EmployeeMobileApi", action = "Guests" },
                new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute("MobileApiEmployeeGuestsStatus", "api/v1/employee/guests/status",
                new { controller = "EmployeeMobileApi", action = "UpdateGuestStatus" },
                new { httpMethod = new HttpMethodConstraint("POST") });

            routes.MapRoute("MobileApiEmployeeResidents", "api/v1/employee/residents",
                new { controller = "EmployeeMobileApi", action = "Residents" },
                new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute("MobileApiEmployeeInvoices", "api/v1/employee/invoices",
                new { controller = "EmployeeMobileApi", action = "Invoices" },
                new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute("MobileApiEmployeePaymentProof", "api/v1/employee/payments/{id}/proof",
                new { controller = "EmployeeMobileApi", action = "PaymentProof" },
                new { httpMethod = new HttpMethodConstraint("GET"), id = @"\d+" });

            routes.MapRoute("MobileApiEmployeeNotifications", "api/v1/employee/notifications",
                new { controller = "EmployeeMobileApi", action = "Notifications" },
                new { httpMethod = new HttpMethodConstraint("GET") });

            routes.MapRoute("MobileApiEmployeeNotificationRead", "api/v1/employee/notifications/{id}/read",
                new { controller = "EmployeeMobileApi", action = "MarkNotificationRead" },
                new { httpMethod = new HttpMethodConstraint("POST"), id = @"\d+" });

            routes.MapRoute(
                name: "OwnerDashboard",
                url: "owner",
                defaults: new
                {
                    controller = "Owner",
                    action = "Index"
                }
            );

            routes.MapRoute(
                name: "ChangePassWord",
                url: "change-password",
                defaults: new
                {
                    controller = "Account",
                    action = "ChangePassword"
                }
            );

            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                defaults: new { controller = "Account", action = "Login", id = UrlParameter.Optional }
            );
        }
    }
}
