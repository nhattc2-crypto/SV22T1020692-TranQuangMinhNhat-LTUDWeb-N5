using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using SV22T1020692.BusinessLayers;
using SV22T1020692.Models.Partner;
using SV22T1020692.Shop.Models;
using System.Security.Claims;

namespace SV22T1020692.Shop.Controllers
{
    public class AccountController : Controller
    {
        private readonly CustomerService _service;

        public AccountController()
        {
            _service = new CustomerService();
        }

        // ================= REGISTER =================
        public IActionResult Register() => View();

        [HttpPost]
        public IActionResult Register(Customer model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // ❌ KHÔNG HASH
            int result = _service.Register(model);

            if (result <= 0)
            {
                ModelState.AddModelError(nameof(model.Email), "Email đã tồn tại");
                return View(model);
            }

            return RedirectToAction(nameof(Login));
        }

        // ================= LOGIN =================
        public IActionResult Login() => View();

        [HttpPost]
        public async Task<IActionResult> Login(LoginInput input)
        {
            // ❌ KHÔNG HASH
            var user = _service.Authorize(input.Email, input.Password);

            if (user == null)
            {
                ModelState.AddModelError("", "Sai tài khoản hoặc mật khẩu");
                return View(input);
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.CustomerID.ToString()),
                new Claim(ClaimTypes.Name, user.CustomerName),
                new Claim(ClaimTypes.Email, user.Email ?? "")
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            return RedirectToAction("Index", "Home");
        }

        // ================= PROFILE =================
        public IActionResult Profile(bool edit = false, bool changePass = false)
        {
            if (!User.Identity.IsAuthenticated)
                return RedirectToAction(nameof(Login));

            int userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);

            var customer = _service.GetById(userId);

            ViewBag.IsEdit = edit;
            ViewBag.IsChangePass = changePass;

            return View(customer);
        }

        // ================= UPDATE PROFILE =================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(Customer model)
        {
            if (!User.Identity.IsAuthenticated)
                return RedirectToAction("Login");

            int userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);

            model.CustomerID = userId;

            _service.Update(model);

            // UPDATE CLAIMS
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, model.CustomerID.ToString()),
                new Claim(ClaimTypes.Name, model.CustomerName),
                new Claim(ClaimTypes.Email, model.Email ?? "")
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            TempData["Success"] = "✅ Cập nhật thành công";

            return RedirectToAction("Profile");
        }

        // ================= LOGOUT =================
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync();
            HttpContext.Session.Clear();
            return RedirectToAction(nameof(Login));
        }
    }
}