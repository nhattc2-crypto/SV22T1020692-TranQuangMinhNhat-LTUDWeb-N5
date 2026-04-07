using Microsoft.AspNetCore.Mvc;
using SV22T1020692.BusinessLayers;
using System.Security.Claims;
using SV22T1020692.Models.Sales;

namespace SV22T1020692.Shop.Controllers
{
    /// <summary>
    ///Controller xử lý các chức năng liên quan đến đơn hàng
    /// </summary>
    public class OrderController : Controller
    {

        /// <summary>
        /// Hiển thị danh sách đơn hàng của khách hàng đã đăng nhập
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
            int customerID = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var data = await SalesDataService.ListOrdersAsync(new OrderSearchInput
            {
                CustomerID = customerID, 
                Page = 1,
                PageSize = 20
            });

            return View(data);
        }
        /// <summary>
        /// Theo dõi đơn hàng của khách hàng đã đăng nhập, hiển thị chi tiết các đơn hàng đã đặt
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Tracking()
        {
            int customerID = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var data = await SalesDataService.ListOrdersAsync(new OrderSearchInput
            {
                CustomerID = customerID,
                Page = 1,
                PageSize = 20
            });

            return View(data);
        }
    }
}