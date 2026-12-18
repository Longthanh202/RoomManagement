using System;
using System.IO;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;
using Web.Helpers;
using Web.Models.ViewModel;
using Web.Services.OwnerService;

namespace Web.Controllers
{
    [Authorize]
    public class OwnerController : Controller
    {
        private readonly IOwnerService _ownerService;

        public OwnerController(IOwnerService ownerService)
        {
            _ownerService = ownerService;
        }

        [HttpGet]
        public ActionResult Index(int month = 0, int year = 0)
        {
            var model = _ownerService.GetDashboard(User.Identity.Name, month, year);
            if (model == null)
            {
                FormsAuthentication.SignOut();
                return RedirectToAction("Login", "Account");
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateKhuTro(CreateKhuTroViewModel model)
        {
            return Create(() => _ownerService.CreateKhuTro(User.Identity.Name, model),
                "05001",
                "02003");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateDayTro(CreateDayTroViewModel model)
        {
            return Create(() => _ownerService.CreateDayTro(User.Identity.Name, model),
                "05002",
                "02004");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateFloor(CreateFloorViewModel model)
        {
            return Create(() => _ownerService.CreateFloor(User.Identity.Name, model),
                "05003",
                "02005");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateRoom(CreateRoomViewModel model)
        {
            return Create(() => _ownerService.CreateRoom(User.Identity.Name, model),
                "05004",
                "02006");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateEmployee(CreateEmployeeViewModel model)
        {
            return Create(() => _ownerService.CreateEmployee(User.Identity.Name, model),
                "05005",
                "02007");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateResident(CreateResidentViewModel model)
        {
            return Create(() => _ownerService.CreateResident(User.Identity.Name, model),
                "05006",
                "02008");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AssignEmployee(AssignEmployeeViewModel model)
        {
            return Create(() => _ownerService.AssignEmployee(User.Identity.Name, model),
                "05007",
                "02009");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddRoomMember(AddRoomMemberViewModel model)
        {
            return Create(() => _ownerService.AddRoomMember(User.Identity.Name, model),
                "05008",
                "02010");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EndRoomMember(EndRoomMemberViewModel model)
        {
            return Create(() => _ownerService.EndRoomMember(User.Identity.Name, model),
                "05009",
                "02011");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateContract(UpdateContractStatusViewModel model)
        {
            return Create(() => _ownerService.UpdateContractStatus(User.Identity.Name, model),
                "05010",
                "02012");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateService(CreateServiceViewModel model)
        {
            return Create(() => _ownerService.CreateService(User.Identity.Name, model),
                "05011",
                "02013");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SetServicePrice(SetServicePriceViewModel model)
        {
            return Create(() => _ownerService.SetServicePrice(User.Identity.Name, model),
                "05012",
                "02014");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult GenerateMonthlyInvoice(GenerateInvoiceViewModel model)
        {
            return Create(() => _ownerService.GenerateMonthlyInvoice(User.Identity.Name, model),
                "05013",
                "02015");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult MarkNotificationRead(long id)
        {
            if (!_ownerService.MarkNotificationRead(User.Identity.Name, id))
            {
                TempData["Error"] = MessageCatalog.Get("05014");
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ConfirmInvoicePayment(long id)
        {
            if (!_ownerService.IsOwnerActive(User.Identity.Name))
            {
                FormsAuthentication.SignOut();
                return RedirectToAction("Login", "Account");
            }

            var proofFileName = _ownerService.GetInvoicePaymentProofFileName(
                User.Identity.Name,
                id);
            var proofContentType = PaymentProofStorage.GetContentType(proofFileName);
            var proofPath = proofContentType == null
                ? null
                : Path.Combine(
                    Server.MapPath("~/App_Data/PaymentProofs"),
                    proofFileName);
            if (proofPath == null || !System.IO.File.Exists(proofPath))
            {
                TempData["Error"] = MessageCatalog.Get("05021");
                return RedirectToAction("Index");
            }

            return Create(
                () => _ownerService.ConfirmInvoicePayment(User.Identity.Name, id),
                "05022",
                "02021");
        }

        [HttpGet]
        public ActionResult InvoicePaymentProof(long id)
        {
            if (!_ownerService.IsOwnerActive(User.Identity.Name))
            {
                FormsAuthentication.SignOut();
                return RedirectToAction("Login", "Account");
            }

            var fileName = _ownerService.GetInvoicePaymentProofFileName(
                User.Identity.Name,
                id);
            var contentType = PaymentProofStorage.GetContentType(fileName);
            if (contentType == null)
            {
                return HttpNotFound();
            }

            var path = Path.Combine(
                Server.MapPath("~/App_Data/PaymentProofs"),
                fileName);
            if (!System.IO.File.Exists(path))
            {
                return HttpNotFound();
            }

            Response.Headers["X-Content-Type-Options"] = "nosniff";
            Response.Cache.SetCacheability(HttpCacheability.Private);
            Response.Cache.SetNoStore();
            return File(path, contentType);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SetContractReminderEnabled(bool enabled)
        {
            string error = _ownerService.SetContractReminderEnabled(
                User.Identity.Name,
                enabled);
            if (error != null)
            {
                TempData["Error"] = error;
            }
            else
            {
                TempData["Success"] = enabled
                    ? "Đã bật nhắc hợp đồng sắp hết hạn."
                    : "Đã tắt nhắc hợp đồng sắp hết hạn.";
            }

            return RedirectToAction("Index", new { panel = "billing" });
        }

        private ActionResult Create(Func<string> operation, string invalidModelMessageCode, string successMessageCode)
        {
            if (!_ownerService.IsOwnerActive(User.Identity.Name))
            {
                FormsAuthentication.SignOut();
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = MessageCatalog.Get(invalidModelMessageCode);
                return RedirectToAction("Index");
            }

            string error = operation();
            if (error != null)
            {
                TempData["Error"] = error;
                return RedirectToAction("Index");
            }

            TempData["Success"] = MessageCatalog.Get(successMessageCode);
            return RedirectToAction("Index");
        }
    }
}
