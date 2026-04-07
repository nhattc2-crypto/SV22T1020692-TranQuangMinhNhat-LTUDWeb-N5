using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using SV22T1020692.BusinessLayers;
using SV22T1020692.Shop.Models;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using SV22T1020692.Models.Sales;

namespace SV22T1020692.Shop.Controllers
{
    public class CartController : Controller
    {
        // KEY dùng để lưu giỏ hàng trong Session
        private const string CART_KEY = "SHOPPING_CART";

        /// <summary>
        /// Kiểm tra xem người dùng đã đăng nhập chưa, nếu chưa thì chuyển về trang Login
        /// </summary>
        /// <returns></returns>
        private IActionResult? CheckLogin()
        {
            // Nếu chưa đăng nhập thì chuyển về trang Login
            if (!User.Identity.IsAuthenticated)
                return RedirectToAction("Login", "Account");

            return null;
        }

        /// <summary>
        /// Lấy giỏ hàng từ Session
        /// </summary>
        /// <returns></returns>
        private List<CartItem> GetCart()
        {
            // Lấy dữ liệu giỏ hàng dạng JSON trong Session
            var data = HttpContext.Session.GetString(CART_KEY);

            // Nếu chưa có dữ liệu → trả về giỏ rỗng
            // Nếu có → chuyển JSON thành List<CartItem>
            return string.IsNullOrEmpty(data)
                ? new List<CartItem>()
                : JsonConvert.DeserializeObject<List<CartItem>>(data) ?? new List<CartItem>();
        }

        /// <summary>
        /// Lưu giỏ hàng vào Session dưới dạng JSON
        /// </summary>
        /// <param name="cart"></param>
        private void SaveCart(List<CartItem> cart)
        {
            // Chuyển List<CartItem> → JSON rồi lưu vào Session
            HttpContext.Session.SetString(CART_KEY,
                JsonConvert.SerializeObject(cart));
        }

        /// <summary>
        /// Thêm sản phẩm vào giỏ hàng dựa vào ProductID (id) 
        /// và số lượng (quantity) được truyền vào
        /// </summary>
        /// <param name="id"></param>
        /// <param name="quantity"></param>
        /// <returns></returns>
        public async Task<IActionResult> AddToCart(int id, int quantity = 1)
        {
            // Kiểm tra đăng nhập
            var check = CheckLogin();
            if (check != null) return check;

            // Lấy giỏ hiện tại
            var cart = GetCart();

            // Kiểm tra sản phẩm đã có trong giỏ chưa
            var item = cart.FirstOrDefault(x => x.ProductID == id);

            if (item == null)
            {
                // Nếu chưa có → lấy thông tin sản phẩm từ database
                var product = await CatalogDataService.GetProductAsync(id);
                if (product == null)
                    return NotFound();

                // Thêm mới vào giỏ
                cart.Add(new CartItem
                {
                    ProductID = product.ProductID,
                    ProductName = product.ProductName,
                    Price = product.Price,
                    Quantity = quantity > 0 ? quantity : 1 // tránh số âm
                });
            }
            else
            {
                // Nếu đã có → tăng số lượng
                item.Quantity += quantity > 0 ? quantity : 1;
            }

            // Lưu lại giỏ
            SaveCart(cart);

            // Quay về trang giỏ hàng
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Hiển thị giỏ hàng hiện tại với danh sách sản phẩm đã chọn, số lượng và tổng tiền
        /// </summary>
        /// <returns></returns>
        public IActionResult Index()
        {
            var check = CheckLogin();
            if (check != null) return check;

            // Truyền danh sách giỏ hàng sang View
            return View(GetCart());
        }

        /// <summary>
        /// Xóa một sản phẩm khỏi giỏ hàng dựa vào ProductID (id) được truyền vào
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public IActionResult Remove(int id)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var cart = GetCart();

            // Xóa tất cả item có ProductID = id
            cart.RemoveAll(x => x.ProductID == id);

            SaveCart(cart);

            return RedirectToAction("Index");
        }

        /// <summary>
        /// Cập nhật số lượng sản phẩm trong giỏ 
        /// </summary>
        /// <param name="id"></param>
        /// <param name="quantity"></param>
        /// <returns></returns>
        public IActionResult Update(int id, int quantity)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var cart = GetCart();

            // Tìm sản phẩm trong giỏ
            var item = cart.FirstOrDefault(x => x.ProductID == id);

            if (item != null)
                // Cập nhật số lượng (>=1)
                item.Quantity = quantity > 0 ? quantity : 1;

            SaveCart(cart);

            return RedirectToAction("Index");
        }

        /// <summary>
        /// Xóa toan bộ giỏ hàng (xóa Session) → reset giỏ
        /// </summary>
        /// <returns></returns>
        public IActionResult Clear()
        {
            var check = CheckLogin();
            if (check != null) return check;

            // Lưu giỏ rỗng → reset
            SaveCart(new List<CartItem>());

            return RedirectToAction("Index");
        }

        /// <summary>
        /// Trang nhập thông tin đặt hàng (địa chỉ giao hàng, tỉnh thành)
        /// </summary>
        /// <returns></returns>
        public IActionResult Checkout()
        {
            var check = CheckLogin();
            if (check != null) return check;

            var cart = GetCart();

            // Nếu giỏ rỗng → quay lại giỏ
            if (cart.Count == 0)
                return RedirectToAction("Index");

            return View();
        }

        /// <summary>
        /// Xử lý đặt hàng: tạo Order, lưu OrderDetails, xóa giỏ sau khi đặt thành công
        /// </summary>
        /// <param name="DeliveryProvince"></param>
        /// <param name="DeliveryAddress"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> Checkout(string DeliveryProvince, string DeliveryAddress)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var cart = GetCart();

            if (cart.Count == 0)
                return RedirectToAction("Index");

            int customerID = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            // Tạo đơn hàng
            var order = new Order
            {
                CustomerID = customerID,
                DeliveryProvince = DeliveryProvince,
                DeliveryAddress = DeliveryAddress
            };

            int orderID = await SalesDataService.AddOrderAsync(order);

            // Lưu từng sản phẩm trong đơn hàng
            foreach (var item in cart)
            {
                var detail = new OrderDetail
                {
                    OrderID = orderID,
                    ProductID = item.ProductID,
                    Quantity = item.Quantity,
                    SalePrice = item.Price
                };

                await SalesDataService.AddDetailAsync(detail);
            }

            // Xóa giỏ sau khi đặt thành công
            SaveCart(new List<CartItem>());

            return RedirectToAction("Success");
        }

        /// <summary>
        /// Trang cám ơn sau khi đặt hàng thành công
        /// </summary>
        /// <returns></returns>
        public IActionResult Success()
        {
            return View();
        }
    }
}