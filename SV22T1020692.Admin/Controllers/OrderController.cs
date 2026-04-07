using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SV22T1020692.Admin.AppCodes;
using SV22T1020692.BusinessLayers;
using SV22T1020692.Models.Catalog;
using SV22T1020692.Models.Common;
using SV22T1020692.Models.Sales;
using System.Threading.Tasks;

namespace SV22T1020692.Admin.Controllers
{
    [Authorize(Roles = $"{WebUserRoles.Sales},{WebUserRoles.Administrator}")]
    /// <summary>
    /// Các chức năng liên quan đến nghiệp vụ bán hàng
    /// </summary>
    public class OrderController : Controller
    {
        private const string ORDER_SEARCH = "OrderSearchInput";

        /// <summary>
        /// Hiển thị trang tìm kiếm đơn hàng
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<OrderSearchInput>(ORDER_SEARCH)
                        ?? new OrderSearchInput
                        {
                            Page = 1,
                            PageSize = ApplicationContext.PageSize,
                            SearchValue = string.Empty
                        };

            return View(input);
        }

        /// <summary>
        /// Thực hiện tìm kiếm và trả kết quả
        /// </summary>
        public async Task<IActionResult> Search(OrderSearchInput input)
        {
            var result = await SalesDataService.ListOrdersAsync(input);
            ApplicationContext.SetSessionData(ORDER_SEARCH, input);
            return PartialView(result);
        }

        private const string SEARCH_PRODUCT = "SearchProductToSale";

        /// <summary>
        /// Giao diện thực hiện các chức năng lập đơn hàng mới
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Create()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(SEARCH_PRODUCT)
                        ?? new ProductSearchInput
                        {
                            Page = 1,
                            PageSize = 3,
                            SearchValue = string.Empty,
                            CategoryID = 0,
                            SupplierID = 0,
                            MinPrice = 0,
                            MaxPrice = 0
                        };

            var customers = await PartnerDataService.ListCustomersAsync(
                new PaginationSearchInput
                {
                    Page = 1,
                    PageSize = 1000,
                    SearchValue = string.Empty
                });

            ViewBag.Customers = new SelectList(
                customers.DataItems,
                "CustomerID",
                "CustomerName"
            );

            return View(input);
        }

        public async Task<IActionResult> SearchProduct(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(SEARCH_PRODUCT, input);
            return View(result);
        }

        public IActionResult ShowCart()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            return View(cart);
        }

        /// <summary>
        /// Hiển thị thông tin của 1 đơn hàng và điều hướng đến các chức năng xử lý đơn hàng
        /// </summary>
        /// <param name="id">Mã của đơn hàng</param>
        /// <returns></returns>
        public async Task<IActionResult> Detail(int id)
        {
            // Lấy thông tin đơn hàng
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return RedirectToAction(nameof(Index));

            // Lấy chi tiết đơn hàng
            var details = await SalesDataService.ListDetailsAsync(id);

            // Đưa sang View
            ViewBag.Details = details;

            return View(order);
        }

        /// <summary>
        /// Thêm hàng vào giỏ hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> AddCartItem(int productId = 0, int quantity = 0, decimal price = 0)
        {
            //TODO: Kiểm tra dữ liệu (vd: quantity = 0, price âm)
            var product = await CatalogDataService.GetProductAsync(productId);

            if (product == null)
                return Json(new ApiResult(0, "Mặt hàng không tồn tại"));

            if (!product.IsSelling)
                return Json(new ApiResult(0, "Mặt hàng này đã nhưng bán"));

            //Thêm hàng vào giỏ
            var item = new OrderDetailViewInfo
            {
                ProductID = productId,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = string.IsNullOrEmpty(product.Photo) ? "nophoto.pnj" : product.Photo,
                Quantity = quantity,
                SalePrice = price
            };

            ShoppingCartService.AddCartItem(item);

            return Json(new ApiResult(1, string.Empty));
        }

        /// <summary>
        /// Xóa mặt hàng ra khỏi giỏ hàng
        /// </summary>
        public IActionResult DeleteCartItem(int productId = 0)
        {
            //Post: Xóa hàng khỏi giỏ
            if (Request.Method == "POST")
            {
                ShoppingCartService.DeleteCartItem(productId);
                return Json(new ApiResult(1, string.Empty));
            }

            //Get: Hiển thị giao diện để xác nhận
            ViewBag.ProductID = productId;
            return PartialView();
        }

        /// <summary>
        /// Xóa giỏ hàng
        /// </summary>
        public IActionResult ClearCart()
        {
            //Post: Xóa giỏ hàng
            if (Request.Method == "POST")
            {
                ShoppingCartService.ClearCart();
                return Json(new ApiResult(1, string.Empty));
            }

            //Get: 
            return PartialView();
        }

        /// <summary>
        /// Cập nhật thông tin của 1 mặt hàng trong giỏ hàng
        /// </summary>
        public IActionResult EditCartItem(int productId)
        {
            var item = ShoppingCartService.GetCartItem(productId);
            return PartialView(item);
        }

        public IActionResult UpdateCartItem(int productID, int quantity, decimal salePrice)
        {
            //TODO: Ktra dl
            if (salePrice < 0)
                return Json(new ApiResult(1, "Giá phải lớn hơn 0"));

            //Update trong giỏ hàng
            ShoppingCartService.UpdateCartItem(productID, quantity, salePrice);

            return Json(new ApiResult(1, string.Empty));
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder(int customerID = 0, string province = "", string address = "")
        {
            //TODO: Ktra dl hợp lệ
            //TODO: check bug saledataservice
            var cart = ShoppingCartService.GetShoppingCart();

            if (cart == null || cart.Count == 0)
                return Json(new ApiResult(0, "Giỏ hàng đang trống"));

            //Lập đơn hàng và ghi chi tiết của đơn hàng
            var order = new Order
            {
                CustomerID = customerID == 0 ? null : customerID,
                DeliveryProvince = province,
                DeliveryAddress = address
            };

            int orderID = await SalesDataService.AddOrderAsync(order);

            foreach (var item in cart)
            {
                var detail = new OrderDetail
                {
                    OrderID = orderID,
                    ProductID = item.ProductID,
                    Quantity = item.Quantity,
                    SalePrice = item.SalePrice
                };

                await SalesDataService.AddDetailAsync(detail);
            }

            ShoppingCartService.ClearCart();

            return Json(new ApiResult(orderID, string.Empty));
        }

        /// <summary>
        /// Duyệt chấp nhận đơn hàng
        /// </summary>
        public IActionResult Accept(int id)
        {
            ViewBag.OrderID = id;
            return PartialView();
        }

        // POST: Xử lý duyệt đơn
        [HttpPost]
        [ActionName("Accept")]
        public async Task<IActionResult> AcceptPost(int id)
        {
            int employeeID = 5; // tạm hardcode (sau có thể lấy từ login)

            await SalesDataService.AcceptOrderAsync(id, employeeID);

            return Json(new { success = true });
        }

        /// <summary>
        /// Chuyển hàng cho người giao hàng
        /// </summary>
        public IActionResult Shipping(int id)
        {
            ViewBag.OrderID = id;
            return PartialView();
        }

        [HttpPost]
        [ActionName("Shipping")]
        public async Task<IActionResult> ShippingPost(int id, int shipperID)
        {
            await SalesDataService.ShipOrderAsync(id, shipperID);
            return Json(new { success = true });
        }

        /// <summary>
        /// Kết thúc thành công đơn hàng
        /// </summary>
        public IActionResult Finish(int id)
        {
            ViewBag.OrderID = id;
            return PartialView();
        }

        [HttpPost]
        [ActionName("Finish")]
        public async Task<IActionResult> FinishPost(int id)
        {
            await SalesDataService.CompleteOrderAsync(id);
            return Json(new { success = true });
        }

        /// <summary>
        /// Từ chối đơn hàng
        /// </summary>
        public IActionResult Reject(int id)
        {
            ViewBag.OrderID = id;
            return PartialView();
        }

        [HttpPost]
        [ActionName("Reject")]
        public async Task<IActionResult> RejectPost(int id)
        {
            int employeeID = 1;

            await SalesDataService.RejectOrderAsync(id, employeeID);

            return Json(new { success = true });
        }

        /// <summary>
        /// Hủy đơn hàng
        /// </summary>
        public IActionResult Cancel(int id)
        {
            ViewBag.OrderID = id;
            return PartialView();
        }

        [HttpPost]
        [ActionName("Cancel")]
        public async Task<IActionResult> CancelPost(int id)
        {
            await SalesDataService.CancelOrderAsync(id);
            return Json(new { success = true });
        }

        /// <summary>
        /// Xóa đơn hàng
        /// </summary>
        public IActionResult Delete(int id)
        {
            ViewBag.OrderID = id;
            return PartialView();
        }

        [HttpPost]
        [ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await SalesDataService.DeleteOrderAsync(id);
            return Json(new { success = true });
        }
    }
}