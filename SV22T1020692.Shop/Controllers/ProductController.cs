using Microsoft.AspNetCore.Mvc;
using SV22T1020692.BusinessLayers;
using SV22T1020692.Models.Catalog;
using SV22T1020692.Models.Common;

namespace SV22T1020692.Shop.Controllers
{
    public class ProductController : Controller
    {
        public async Task<IActionResult> Index(ProductSearchInput input)
        {
            input ??= new ProductSearchInput();

            NormalizeInput(input);

            var dataTask = CatalogDataService.ListProductsAsync(input);
            var categoryTask = CatalogDataService.ListCategoriesAsync(input);

            await Task.WhenAll(dataTask, categoryTask);

            ViewBag.SearchInput = input;
            ViewBag.Categories = categoryTask.Result;

            return View(dataTask.Result);
        }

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