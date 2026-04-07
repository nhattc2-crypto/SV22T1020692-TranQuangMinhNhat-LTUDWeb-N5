using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using SV22T1020692.BusinessLayers;
using SV22T1020692.Shop.Models;
using System.Collections.Generic;
using System.Linq;

namespace SV22T1020692.Shop.Controllers
{
    public class CartController : Controller
    {
        private const string CART_KEY = "SHOPPING_CART";

        // ================= CHECK LOGIN =================
        private IActionResult? CheckLogin()
        {
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("USER_ID")))
                return RedirectToAction("Login", "Account");

            return null;
        }

        // ================= LẤY GIỎ =================
        private List<CartItem> GetCart()
        {
            var data = HttpContext.Session.GetString(CART_KEY);

            return string.IsNullOrEmpty(data)
                ? new List<CartItem>()
                : JsonConvert.DeserializeObject<List<CartItem>>(data) ?? new List<CartItem>();
        }

        // ================= LƯU GIỎ =================
        private void SaveCart(List<CartItem> cart)
        {
            HttpContext.Session.SetString(CART_KEY,
                JsonConvert.SerializeObject(cart));
        }

        // ================= THÊM VÀO GIỎ =================
        public async Task<IActionResult> AddToCart(int id, int quantity = 1)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var cart = GetCart();

            var item = cart.FirstOrDefault(x => x.ProductID == id);

            if (item == null)
            {
                var product = await CatalogDataService.GetProductAsync(id);
                if (product == null)
                    return NotFound();

                cart.Add(new CartItem
                {
                    ProductID = product.ProductID,
                    ProductName = product.ProductName,
                    Price = product.Price,
                    Quantity = quantity > 0 ? quantity : 1
                });
            }
            else
            {
                item.Quantity += quantity > 0 ? quantity : 1;
            }

            SaveCart(cart);

            return RedirectToAction("Index");
        }

        // ================= XEM GIỎ =================
        public IActionResult Index()
        {
            var check = CheckLogin();
            if (check != null) return check;

            return View(GetCart());
        }

        // ================= XÓA =================
        public IActionResult Remove(int id)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var cart = GetCart();
            cart.RemoveAll(x => x.ProductID == id);
            SaveCart(cart);

            return RedirectToAction("Index");
        }

        // ================= UPDATE =================
        public IActionResult Update(int id, int quantity)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var cart = GetCart();

            var item = cart.FirstOrDefault(x => x.ProductID == id);

            if (item != null)
                item.Quantity = quantity > 0 ? quantity : 1;

            SaveCart(cart);

            return RedirectToAction("Index");
        }

        // ================= CLEAR =================
        public IActionResult Clear()
        {
            var check = CheckLogin();
            if (check != null) return check;

            SaveCart(new List<CartItem>());
            return RedirectToAction("Index");
        }
    }
}