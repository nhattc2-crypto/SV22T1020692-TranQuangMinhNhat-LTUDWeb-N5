using Microsoft.AspNetCore.Mvc;
using SV22T1020692.BusinessLayers;
using SV22T1020692.Models.Catalog;
using SV22T1020692.Models.Common;

namespace SV22T1020692.Shop.Controllers
{
    public class ProductController : Controller
    {
       /// <summary>
       /// Trang danh sách sản phẩm
       /// </summary>
       /// <param name="input"></param>
       /// <returns></returns>
        public async Task<IActionResult> Index(ProductSearchInput input)
        {
            input ??= new ProductSearchInput();

            NormalizeInput(input);

            // Gọi async 2 task song song:
            // 1. Lấy danh sách sản phẩm
            var dataTask = CatalogDataService.ListProductsAsync(input);

            // 2. Lấy danh sách danh mục (category)
            var categoryTask = CatalogDataService.ListCategoriesAsync(input);

            await Task.WhenAll(dataTask, categoryTask);

            ViewBag.SearchInput = input;
            ViewBag.Categories = categoryTask.Result;

            return View(dataTask.Result);
        }

        /// <summary>
        /// Trang chi tiết sản phẩm
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<IActionResult> Detail(int id)
        {
            var product = await CatalogDataService.GetProductAsync(id);

            return product != null ? View(product) : NotFound();
        }


        private void NormalizeInput(ProductSearchInput input)
        {
            input.Page = input.Page > 0 ? input.Page : 1;

            input.PageSize = (input.PageSize > 0 && input.PageSize <= 20)
                ? input.PageSize
                : 10;
        }
    }
}