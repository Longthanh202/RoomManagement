using System.Web.Mvc;
using System.Web.Security;
using Web.Helpers;
using Web.Models.ViewModel;
using Web.Services.EmployeeService;
using Web.Services.TaiKhoanService;

namespace Web.Controllers
{
    [Authorize]
    public class EmployeeController : Controller
    {
        private readonly IEmployeeService _employeeService;
        private readonly ITaiKhoanService _taiKhoanService;

        public EmployeeController(
            IEmployeeService employeeService,
            ITaiKhoanService taiKhoanService)
        {
            _employeeService = employeeService;
            _taiKhoanService = taiKhoanService;
        }

        [HttpGet]
        public ActionResult Index(int month = 0, int year = 0)
        {
            var passwordRedirect = GetPasswordChangeRedirect();
            if (passwordRedirect != null)
            {
                return passwordRedirect;
            }

            var model = _employeeService.GetDashboard(User.Identity.Name, month, year);
            if (model == null)
            {
                FormsAuthentication.SignOut();
                return RedirectToAction("Login", "Account");
            }

            return View(model);
        }

        [HttpGet]
        public ActionResult InvoicePaymentProof(long id)
        {
            var passwordRedirect = GetPasswordChangeRedirect();
            if (passwordRedirect != null)
            {
                return passwordRedirect;
            }

            var fileName = _employeeService.GetInvoicePaymentProofFileName(
                User.Identity.Name,
                id);
            var contentType = PaymentProofStorage.GetContentType(fileName);
            if (contentType == null)
            {
                return HttpNotFound();
            }

            var path = System.IO.Path.Combine(
                Server.MapPath("~/App_Data/PaymentProofs"),
                fileName);
            if (!System.IO.File.Exists(path))
            {
                return HttpNotFound();
            }

            Response.Headers["X-Content-Type-Options"] = "nosniff";
            Response.Cache.SetCacheability(System.Web.HttpCacheability.Private);
            Response.Cache.SetNoStore();
            return File(path, contentType);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateRepairStatus(UpdateRepairStatusViewModel update)
        {
            var passwordRedirect = GetPasswordChangeRedirect();
            if (passwordRedirect != null)
            {
                return passwordRedirect;
            }

            if (!ModelState.IsValid)
            {
                return ReturnDashboardWithValidationErrors();
            }

            string error = _employeeService.UpdateRepairStatus(User.Identity.Name, update);
            if (error != null)
            {
                TempData["Error"] = error;
            }
            else
            {
                TempData["Success"] = MessageCatalog.Get("02018");
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateGuestStatus(UpdateGuestStatusViewModel update)
        {
            var passwordRedirect = GetPasswordChangeRedirect();
            if (passwordRedirect != null)
            {
                return passwordRedirect;
            }

            if (!ModelState.IsValid)
            {
                return ReturnDashboardWithValidationErrors();
            }

            string error = _employeeService.UpdateGuestStatus(User.Identity.Name, update);
            if (error != null)
            {
                TempData["Error"] = error;
            }
            else
            {
                TempData["Success"] = MessageCatalog.Get("02019");
            }

            return RedirectToAction("Index");
        }

        private ActionResult ReturnDashboardWithValidationErrors()
        {
            var dashboard = _employeeService.GetDashboard(
                User.Identity.Name,
                System.DateTime.Today.Month,
                System.DateTime.Today.Year);
            if (dashboard == null)
            {
                FormsAuthentication.SignOut();
                return RedirectToAction("Login", "Account");
            }

            return View("Index", dashboard);
        }

        private ActionResult GetPasswordChangeRedirect()
        {
            var portal = _taiKhoanService.GetPortal(User.Identity.Name);
            if (portal == null || portal.LoaiTaiKhoan != "NhanVien")
            {
                FormsAuthentication.SignOut();
                return RedirectToAction("Login", "Account");
            }

            return portal.YeuCauDoiMatKhau
                ? (ActionResult)RedirectToAction("ChangePassword", "Account")
                : null;
        }
    }
}
