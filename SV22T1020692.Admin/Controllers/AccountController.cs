using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020692.Admin;
using SV22T1020692.Models.Security;
using SV22T1020692.DataLayers.Interfaces; 
using System.Threading.Tasks;

namespace SV22T1020692.Admin.Controllers
{
    //các chức năng liên quan đến tài khoản
    public class AccountController : Controller
    {
       
        private readonly IUserAccountRepository _userAccountRepository;

        
        public AccountController(IUserAccountRepository userAccountRepository)
        {
            _userAccountRepository = userAccountRepository;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string username, string password)
        {
            ViewBag.UserName = username;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Nhập tên và mật khẩu");
                return View();
            }

            string hashedPassword = CryptHelper.HashMD5(password);

            //TODO: Lấy thông tin tài khoản dựa vào tên đăng nhập và mật khẩu, ví dụ:
            var userAccount = await _userAccountRepository.AuthenticateAsync(username, hashedPassword);

            // THÊM CHECK NULL (tránh crash)
            if (userAccount == null)
            {
                ModelState.AddModelError("Error", "Sai tài khoản hoặc mật khẩu");
                return View();
            }

            //Thông tin đăng nhập hợp lệ:

            //Chuẩn bị thông tin mà sẽ ghi lên "giấy chứng nhận"
            var userData = new WebUserData()
            {
                UserId = userAccount.UserId,
                UserName = userAccount.UserName,
                DisplayName = userAccount.DisplayName,
                Email = userAccount.Email,
                Photo = userAccount.Photo,
                Roles = userAccount.RoleNames.Split(',').ToList()
            };

            //Tạo ra giất chứng nhận (ClaimPrincipal)
            var principal = userData.CreatePrincipal();

            //trao giấy chứng nhận cho phía client
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            return RedirectToAction("Index", "Home");
        }

        /// <summary>
        /// Đăng xuất
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync();
            return RedirectToAction("Login");
        }

        [Authorize]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            // 1. Validate
            if (string.IsNullOrWhiteSpace(oldPassword) ||
                string.IsNullOrWhiteSpace(newPassword) ||
                string.IsNullOrWhiteSpace(confirmPassword))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ thông tin");
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("Error", "Mật khẩu xác nhận không đúng");
                return View();
            }

            // 2. Lấy user đang đăng nhập
            var user = User.GetUserData();
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            // 3. Hash mật khẩu cũ
            string oldHashed = CryptHelper.HashMD5(oldPassword);

            // 4. Check mật khẩu cũ đúng không
            var account = await _userAccountRepository.AuthenticateAsync(user.UserName, oldHashed);

            if (account == null)
            {
                ModelState.AddModelError("Error", "Mật khẩu cũ không đúng");
                return View();
            }

            // 5. Hash mật khẩu mới
            string newHashed = CryptHelper.HashMD5(newPassword);

            // 6. Update mật khẩu
            bool result = await _userAccountRepository.ChangePasswordAsync(user.UserName, newHashed);

            if (!result)
            {
                ModelState.AddModelError("Error", "Đổi mật khẩu thất bại");
                return View();
            }

            ViewBag.Success = "Đổi mật khẩu thành công";
            return View();
        }

        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}