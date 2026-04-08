using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020692.BusinessLayers;
using SV22T1020692.Models.Catalog;
using SV22T1020692.Models.Common;
using System.Threading.Tasks;

namespace SV22T1020692.Admin.Controllers
{
    /// <summary>
    /// các chức năng liên quan đến mặt hàng
    /// </summary>
    [Authorize]
    public class ProductController : Controller
    {
        /// <summary>
        /// tên của biến dùng để lưu điều kiện tìm kiếm mặt hàng trong session
        /// </summary>
        private const string PRODUCT_SEARCH = "ProductSearchInput";

        /// <summary>
        /// Nhập đầu vào tìm kiếm, Hiển thị kết quả tìm kiếm
        /// </summary>
        public async Task<IActionResult> Index()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH)
                        ?? new ProductSearchInput
                        {
                            Page = 1,
                            PageSize = ApplicationContext.PageSize,
                            SearchValue = string.Empty
                        };

            ViewBag.Categories = await CatalogDataService.ListCategoriesAsync(
                new PaginationSearchInput { Page = 1, PageSize = 1000 });

            ViewBag.Suppliers = await PartnerDataService.ListSuppliersAsync(
                new PaginationSearchInput { Page = 1, PageSize = 1000 });

            return View(input);
        }

        /// <summary>
        /// Tìm kiếm và trả về kết quả
        /// </summary>
        /// dòng 41 Search(PaginationSearchInput input) thay bằng Search(ProductSearchInput input)
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);
            return View(result);
        }

        /// <summary>
        /// bổ sung mặt hàng
        /// </summary>
        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Thêm mặt hàng";

            var model = new Product { ProductID = 0 };

            // Load dropdown
            ViewBag.Categories = await CatalogDataService.ListCategoriesAsync(
                new PaginationSearchInput { Page = 1, PageSize = 1000 });

            ViewBag.Suppliers = await PartnerDataService.ListSuppliersAsync(
                new PaginationSearchInput { Page = 1, PageSize = 1000 });

            return View("Edit", model);
        }

        /// <summary>
        /// cập nhật mặt hàng và các dữ liệu liên quan(thuộc tính, ảnh)
        /// </summary>
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin mặt hàng";

            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null)
                return RedirectToAction(nameof(Index));

            ViewBag.ProductID = id;
            ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);

            // Load dropdown
            ViewBag.Categories = await CatalogDataService.ListCategoriesAsync(
                new PaginationSearchInput { Page = 1, PageSize = 1000 });

            ViewBag.Suppliers = await PartnerDataService.ListSuppliersAsync(
                new PaginationSearchInput { Page = 1, PageSize = 1000 });

            return View(model);
        }

        // ================== SAVE ==================
        [HttpPost]
        public async Task<IActionResult> SaveData(Product data, IFormFile uploadPhoto)
        {
            try
            {
                ViewBag.Title = data.ProductID == 0
                    ? "Thêm mặt hàng"
                    : "Cập nhật thông tin mặt hàng";

                // ===== VALIDATE =====
                if (string.IsNullOrWhiteSpace(data.ProductName))
                    ModelState.AddModelError(nameof(data.ProductName), "Vui lòng nhập tên mặt hàng");

                if (data.CategoryID == 0)
                    ModelState.AddModelError(nameof(data.CategoryID), "Vui lòng chọn loại hàng");

                if (data.SupplierID == 0)
                    ModelState.AddModelError(nameof(data.SupplierID), "Vui lòng chọn nhà cung cấp");

                if (!ModelState.IsValid)
                {
                    // load lại dropdown khi lỗi
                    ViewBag.Categories = await CatalogDataService.ListCategoriesAsync(
                        new PaginationSearchInput { Page = 1, PageSize = 1000 });

                    ViewBag.Suppliers = await PartnerDataService.ListSuppliersAsync(
                        new PaginationSearchInput { Page = 1, PageSize = 1000 });

                    return View("Edit", data);
                }


                if (uploadPhoto != null && uploadPhoto.Length > 0)
                {
                    string fileName = $"{Guid.NewGuid()}_{uploadPhoto.FileName}";
                    string path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/products", fileName);

                    using (var stream = new FileStream(path, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }

                    data.Photo = fileName; 
                }

                // ===== SAVE =====
                if (data.ProductID == 0)
                    await CatalogDataService.AddProductAsync(data);
                else
                    await CatalogDataService.UpdateProductAsync(data);

                return RedirectToAction(nameof(Index));
            }
            catch
            {
                ModelState.AddModelError("", "Hệ thống đang bận, vui lòng thử lại sau");
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Xóa mặt hàng
        /// </summary>
        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                var result = await CatalogDataService.DeleteProductAsync(id);

                if (!result)
                {
                    ModelState.AddModelError("", "Không thể xóa mặt hàng vì đang được sử dụng");

                    var model = await CatalogDataService.GetProductAsync(id);
                    ViewBag.CanDelete = false;
                    return View(model);
                }

                return RedirectToAction(nameof(Index));
            }

            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction(nameof(Index));

            ViewBag.CanDelete = !await CatalogDataService.IsUsedProductAsync(id);

            return View(product);
        }

        public IActionResult Detail(int id) => View();

        /// <summary>
        /// hiển thị danh sách thuộc tính của mặt hàng
        /// </summary>
        public IActionResult ListAttributes(int id) => View();

        /// <summary>
        /// bổ sung thuộc tính cho mặt hàng
        /// </summary>
        public IActionResult CreateAttribute(int id)
        {
            return View(new ProductAttribute
            {
                ProductID = id,
                AttributeID = 0
            });
        }

        /// <summary>
        /// cập nhật thuộc tính của mặt hàng
        /// </summary>
        public async Task<IActionResult> EditAttribute(long attributeId, int id)
        {
            ViewBag.Title = "Cập nhật thuộc tính";

            var data = await CatalogDataService.GetAttributeAsync(attributeId);
            if (data == null)
                return NotFound();

            return View("CreateAttribute", data);
        }

        /// <summary>
        /// Xóa 1 thuộc tính của mặt hàng
        /// </summary>
        public async Task<IActionResult> DeleteAttribute(long attributeId, int id)
        {
            var data = await CatalogDataService.GetAttributeAsync(attributeId);

            if (data == null)
                return RedirectToAction(nameof(Edit), new { id });

            ViewBag.ProductID = id;
            return View(data);
        }

        [HttpPost]
        [ActionName("DeleteAttribute")]
        public async Task<IActionResult> DeleteAttributePost(long attributeId, int productId)
        {
            await CatalogDataService.DeleteAttributeAsync(attributeId);
            return RedirectToAction(nameof(Edit), new { id = productId });
        }

        [HttpPost]
        public async Task<IActionResult> SaveAttribute(ProductAttribute model)
        {
            if (string.IsNullOrWhiteSpace(model.AttributeName))
                ModelState.AddModelError("AttributeName", "Chưa nhập tên thuộc tính");

            if (string.IsNullOrWhiteSpace(model.AttributeValue))
                ModelState.AddModelError("AttributeValue", "Chưa nhập giá trị");

            if (!ModelState.IsValid)
                return View("CreateAttribute", model);

            if (model.AttributeID == 0)
                await CatalogDataService.AddAttributeAsync(model);
            else
                await CatalogDataService.UpdateAttributeAsync(model);

            return RedirectToAction(nameof(Edit), new { id = model.ProductID });
        }

        /// <summary>
        /// Hiển thị danh sách ảnh của mặt hàng
        /// </summary>
        public IActionResult ListPhotos(int id) => View();

        /// <summary>
        /// Bổ sung ảnh cho mặt hàng
        /// </summary>
        public IActionResult CreatePhoto(int id)
        {
            ViewBag.Title = "Thêm hình ảnh";
            ViewBag.ProductID = id;

            var model = new ProductPhoto
            {
                ProductID = id,
                Description = string.Empty,
                DisplayOrder = 1,
                IsHidden = false,
                Photo = string.Empty
            };

            return View("EditPhoto", model);
        }

        [HttpPost]
        public async Task<IActionResult> CreatePhoto(int id, IFormFile Photo, string Description, int DisplayOrder, bool IsHidden)
        {
            if (Photo == null || Photo.Length == 0)
            {
                ModelState.AddModelError("", "Chưa chọn ảnh");
                return View("EditPhoto");
            }

            string fileName = $"{Guid.NewGuid()}_{Photo.FileName}";
            string path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/products", fileName);

            using var stream = new FileStream(path, FileMode.Create);
            await Photo.CopyToAsync(stream);

            await CatalogDataService.AddPhotoAsync(new ProductPhoto
            {
                ProductID = id,
                Photo = fileName,
                Description = string.IsNullOrWhiteSpace(Description) ? string.Empty : Description,
                DisplayOrder = DisplayOrder,
                IsHidden = IsHidden
            });

            return RedirectToAction(nameof(Edit), new { id });
        }

        public async Task<IActionResult> EditPhoto(int photoId, int id)
        {
            var photo = await CatalogDataService.GetPhotoAsync(photoId);
            if (photo == null)
                return RedirectToAction(nameof(Edit), new { id });

            ViewBag.ProductID = id;
            ViewBag.PhotoID = photoId;

            return View(photo);
        }

        [HttpPost]
        public async Task<IActionResult> EditPhoto(int photoId, int id, IFormFile Photo, string Description, int DisplayOrder, bool IsHidden)
        {
            var oldPhoto = await CatalogDataService.GetPhotoAsync(photoId);
            if (oldPhoto == null)
                return RedirectToAction(nameof(Edit), new { id });

            string fileName = oldPhoto.Photo;

            // nếu có upload ảnh mới thì lưu
            if (Photo != null && Photo.Length > 0)
            {
                fileName = $"{Guid.NewGuid()}_{Photo.FileName}";
                var path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/products", fileName);

                using (var stream = new FileStream(path, FileMode.Create))
                {
                    await Photo.CopyToAsync(stream);
                }
            }

            // đảm bảo luôn có giá trị
            if (!string.IsNullOrEmpty(fileName))
            {
                oldPhoto.Photo = fileName;
            }
            oldPhoto.Description = string.IsNullOrWhiteSpace(Description) ? string.Empty : Description;
            oldPhoto.DisplayOrder = DisplayOrder;
            oldPhoto.IsHidden = IsHidden;

            await CatalogDataService.UpdatePhotoAsync(oldPhoto);

            return RedirectToAction(nameof(Edit), new { id });
        }

        [HttpPost]
        public async Task<IActionResult> EditPhotoConfirmed(int photoId, int id, IFormFile Photo, string Description, int DisplayOrder, bool IsHidden)
        {
            var oldPhoto = await CatalogDataService.GetPhotoAsync(photoId);
            if (oldPhoto == null)
                return RedirectToAction(nameof(Edit), new { id });

            var fileName = oldPhoto.Photo;

            if (Photo != null && Photo.Length > 0)
            {
                fileName = $"{Guid.NewGuid()}_{Photo.FileName}";
                var path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/products", fileName);

                using var stream = new FileStream(path, FileMode.Create);
                await Photo.CopyToAsync(stream);
            }

            oldPhoto.Photo = fileName;
            oldPhoto.Description = Description;
            oldPhoto.DisplayOrder = DisplayOrder;
            oldPhoto.IsHidden = IsHidden;

            await CatalogDataService.UpdatePhotoAsync(oldPhoto);

            return RedirectToAction(nameof(Edit), new { id });
        }

        public async Task<IActionResult> DeletePhoto(int photoId, int id)
        {
            var photo = await CatalogDataService.GetPhotoAsync(photoId);
            if (photo == null)
                return RedirectToAction(nameof(Edit), new { id });

            ViewBag.ProductID = id;
            return View(photo);
        }

        [HttpPost]
        public async Task<IActionResult> DeletePhotoConfirmed(int photoId, int productId)
        {
            await CatalogDataService.DeletePhotoAsync(photoId);
            return RedirectToAction(nameof(Edit), new { id = productId });
        }
    }
}