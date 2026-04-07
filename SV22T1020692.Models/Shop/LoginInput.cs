using System.ComponentModel.DataAnnotations;

namespace SV22T1020692.Shop.Models
{
    public class LoginInput
    {
        [Required(ErrorMessage = "Vui lòng nhập email")]
        public string Email { get; set; } = "";
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        public string Password { get; set; } = "";
    }
}
