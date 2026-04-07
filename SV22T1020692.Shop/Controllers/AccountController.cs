using Microsoft.AspNetCore.Mvc;
using SV22T1020692.BusinessLayers;
using SV22T1020692.Models.Partner;
using SV22T1020692.Shop.Models;

namespace SV22T1020692.Shop.Controllers
{
    public class AccountController : Controller
    {
        private readonly CustomerService _service;

        public AccountController()
        {
            _service = new CustomerService();
        }

        // ĐĂNG KÝ (Register)
        public IActionResult Register() => View();

        [HttpPost]
        public IActionResult Register(Customer model)
        {
            if (!ModelState.IsValid)
                return View(model);

            int result = _service.Register(model);

            if (result <= 0)
            {
                ModelState.AddModelError(nameof(model.Email), "Email đã tồn tại");
                return View(model);
            }

            return RedirectToAction(nameof(Login));
        }

        // ĐĂNG NHẬP (Login)
        public IActionResult Login() => View();

        [HttpPost]
        public IActionResult Login(LoginInput input)
        {
            var user = _service.Authorize(input.Email, input.Password);

            if (user == null)
            {
                ModelState.AddModelError("", "Sai tài khoản hoặc mật khẩu");
                return View(input);
            }

            // Lưu thông tin người dùng vào Session
            HttpContext.Session.SetString("USER_ID", user.CustomerID.ToString());
            HttpContext.Session.SetString("USER_NAME", user.CustomerName);

            return RedirectToAction("Index", "Home");
        }

        // HỒ SƠ (Profile)
        public IActionResult Profile(bool edit = false, bool changePass = false)
        {
            int? userId = GetUserId();

            if (userId == null)
                return RedirectToAction(nameof(Login));

            var customer = _service.GetById(userId.Value);

            // Trạng thái hiển thị giao diện
            ViewBag.IsEdit = edit;
            ViewBag.IsChangePass = changePass;

            return View(customer);
        }

        // CẬP NHẬT HỒ SƠ 
        private CustomerService _customerService = new CustomerService();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateProfile(Customer model)
        {
            var userId = HttpContext.Session.GetString("USER_ID");

            if (string.IsNullOrEmpty(userId))
                return RedirectToAction("Login");

            model.CustomerID = int.Parse(userId);

            _customerService.Update(model);

            // Thông báo cập nhật thành công
            TempData["Success"] = "✅ Cập nhật thành công";

            //  Quay lại trang hồ sơ
            return RedirectToAction("Profile");
        }

        // ĐỔI MẬT KHẨU
        [HttpPost]
        public IActionResult ChangePassword(ChangePasswordInput input)
        {
            var userId = HttpContext.Session.GetString("USER_ID");

            if (string.IsNullOrEmpty(userId))
                return RedirectToAction("Login");

            _customerService.ChangePassword(int.Parse(userId), input.NewPassword);

            // Thông báo đổi mật khẩu thành công
            TempData["Success"] = "🔐 Đổi mật khẩu thành công";

            // Quay lại trang hồ sơ
            return RedirectToAction("Profile");
        }

        // ĐĂNG XUẤT (Logout)
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction(nameof(Login));
        }

        // HÀM HỖ TRỢ 
        private int? GetUserId()
        {
            var id = HttpContext.Session.GetString("USER_ID");
            return int.TryParse(id, out int result) ? result : null;
        }
    }
}