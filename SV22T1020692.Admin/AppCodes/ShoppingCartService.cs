using SV22T1020692.Models.Sales;

namespace SV22T1020692.Admin.AppCodes
{
    /// <summary>
    /// Cung cấp các chức năng xửu lý trên giỏ hàng
    /// (Giỏ hàng lưu trong sesion)
    /// </summary>
    public class ShoppingCartService
    {
        /// <summary>
        /// Tên biến để lưu giỏ hàng trong session
        /// </summary>
        private const string Cart = "ShoppingCart";

        /// <summary>
        /// Lấy giỏ hàng từ session
        /// </summary>
        /// <returns></returns>
        public static List<OrderDetailViewInfo> GetShoppingCart()
        {
            var cart = ApplicationContext.GetSessionData<List<OrderDetailViewInfo>>(Cart);
            if(cart == null)
            {
                cart = new List<OrderDetailViewInfo>();
                ApplicationContext.SetSessionData(Cart, cart);
            }
            return cart;
        }

        /// <summary>
        /// Lấy thông tin 1 mặt hàng từ giở hàng
        /// </summary>
        /// <param name="productID"></param>
        /// <returns></returns>
        public static OrderDetailViewInfo? GetCartItem(int productID)
        {
            var cart = GetShoppingCart();   
            return cart.Find(m => m.ProductID == productID);
        }

        /// <summary>
        /// Thêm hàng vào giỏ hàng
        /// </summary>
        /// <param name="item"></param>
        public static void AddCartItem(OrderDetailViewInfo item)
        {
            var cart = GetShoppingCart();

            var existItem = cart.Find(m => m.ProductID == item.ProductID);

            if (existItem == null)
            {
                cart.Add(item);
            }
            else
            {
                existItem.Quantity += item.Quantity;

                existItem.SalePrice = item.SalePrice;
            }

            ApplicationContext.SetSessionData(Cart, cart);
        }

        /// <summary>
        /// CẬp nhật số lượng và giá của một mặt hàng trong giỏ hàng
        /// </summary>
        /// <param name="productID"></param>
        /// <param name="quantity"></param>
        /// <param name="salePrice"></param>
        public static void UpdateCartItem(int productID, int  quantity, decimal salePrice)
        {
            var cart = GetShoppingCart();
            var item = cart.Find(m =>m.ProductID == productID);
            if (item != null)
            {
                item.Quantity = quantity;
                item.SalePrice = salePrice;
                ApplicationContext.SetSessionData(Cart, cart);
            }
        }

        /// <summary>
        /// Xóa một hàng ra khỏi giỏ hàng
        /// </summary>
        /// <param name="productID"></param>
        public static void RemoveCartItem(int productID)
        {
            var cart = GetShoppingCart();
            int index = cart.FindIndex(m => m.ProductID == productID);
            if(index >= 0)
            {
                cart.RemoveAt(index);
                ApplicationContext.SetSessionData(Cart, cart);
            }
        }

        //Xóa giỏ hàng
        public static void CleanCart()
        {
            var cart = new List<OrderDetailViewInfo>();
            ApplicationContext.SetSessionData(Cart, cart);
        }

        internal static void ClearCart()
        {
            ApplicationContext.SetSessionData(Cart, Cart);
        }

        internal static void RemoteCartItem(int productId)
        {
            throw new NotImplementedException();
        }

        public static void DeleteCartItem(int productId)
        {
            var cart = GetShoppingCart();

            if (cart != null)
            {
                var item = cart.FirstOrDefault(m => m.ProductID == productId);
                if (item != null)
                {
                    cart.Remove(item);
                    ApplicationContext.SetSessionData(Cart, cart);
                }
            }
        }
    }
}
