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
        /// <returns></returns>
        public async Task<IActionResult> Index()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);

            if (input == null)
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };

            ViewBag.Categories = await CatalogDataService.ListCategoriesAsync(
                new PaginationSearchInput() { Page = 1, PageSize = 1000 });

            ViewBag.Suppliers = await PartnerDataService.ListSuppliersAsync(
                new PaginationSearchInput() { Page = 1, PageSize = 1000 });

            return View(input);
        }

        /// <summary>
        /// Tìm kiếm và trả về kết quả
        /// </summary>
        /// <returns></returns>
        /// dòng 41 Search(PaginationSearchInput input) thay bằng Search(ProductSearchInput input)
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData("ProductSearchInput", input);
            return View(result);
        }







        /// <summary>
        /// bổ sung mặt hàng
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Thêm mặt hàng";

            var model = new Product()
            {
                ProductID = 0
            };

            // Load dropdown
            ViewBag.Categories = await CatalogDataService.ListCategoriesAsync(
                new PaginationSearchInput() { Page = 1, PageSize = 1000 });

            ViewBag.Suppliers = await PartnerDataService.ListSuppliersAsync(
                new PaginationSearchInput() { Page = 1, PageSize = 1000 });

            return View("Edit", model);
        }


        /// <summary>
        /// cập nhật mặt hàng và các dữ liệu liên quan(thuộc tính, ảnh)
        /// </summary>
        /// <param name="id">Mã mặt hàng cần cập nhật</param>
        /// <returns></returns>
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin mặt hàng";

            var model = await CatalogDataService.GetProductAsync(id);

            ViewBag.ProductID = id;

            ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);

            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);

            if (model == null)
                return RedirectToAction("Index");

            // Load dropdown
            ViewBag.Categories = await CatalogDataService.ListCategoriesAsync(
                new PaginationSearchInput() { Page = 1, PageSize = 1000 });

            ViewBag.Suppliers = await PartnerDataService.ListSuppliersAsync(
                new PaginationSearchInput() { Page = 1, PageSize = 1000 });

            return View(model);
        }


        // ================== SAVE ==================
        [HttpPost]
        public async Task<IActionResult> SaveData(Product data)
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
                        new PaginationSearchInput() { Page = 1, PageSize = 1000 });

                    ViewBag.Suppliers = await PartnerDataService.ListSuppliersAsync(
                        new PaginationSearchInput() { Page = 1, PageSize = 1000 });

                    return View("Edit", data);
                }

                // ===== SAVE =====
                if (data.ProductID == 0)
                {
                    await CatalogDataService.AddProductAsync(data);
                }
                else
                {
                    await CatalogDataService.UpdateProductAsync(data);
                }

                return RedirectToAction("Index");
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
        /// <param name="id">mã mặt hàng cần xóa</param>
        /// <returns></returns>
        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                bool result = await CatalogDataService.DeleteProductAsync(id);

                if (!result)
                {
                    ModelState.AddModelError("", "Không thể xóa mặt hàng vì đang được sử dụng");

                    var model = await CatalogDataService.GetProductAsync(id);
                    ViewBag.CanDelete = false;
                    return View(model);
                }

                return RedirectToAction("Index");
            }

            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction("Index");

            ViewBag.CanDelete = !await CatalogDataService.IsUsedProductAsync(id);

            return View(product);
        }


        public IActionResult Detail(int id)
        {
            return View();
        }

        /// <summary>
        /// hiển thị danh sách thuộc tính của mặt hàng
        /// </summary>
        /// <param name="id"> mã mặt hàng cần lấy thuộc tính</param>
        /// <returns></returns>
        public IActionResult ListAttributes(int id)
        {
            return View();
        }

        /// <summary>
        /// bổ sung thuộc tính cho mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng cần bổ sung thuộc tính</param>
        /// <returns></returns>
        public IActionResult CreateAttribute(int id)
        {
            //return View("EditAttribute"); // Thường dùng chung View với form Edit
            return View(new ProductAttribute
            {
                ProductID = id,
                AttributeID = 0 // thêm mới
            });
        }

        /// <summary>
        /// cập nhật thuộc tính của mặt hàng
        /// </summary>
        /// <param name="attributeId">mã thuộc tính cần cập nhật</param>
        /// <param name="id">mã mặt hàng có thuộc tính cần cập nhật</param>
        /// <returns></returns>
        public async Task<IActionResult> EditAttribute(long attributeId, int id)
        {
            ViewBag.Title = "Cập nhật thuộc tính";
            //return View();
            var data = await CatalogDataService.GetAttributeAsync(attributeId);

            if (data == null)
                return NotFound();

            return View("CreateAttribute", data);
        }

        /// <summary>
        /// Xóa 1 thuộc tính của mặt hàng
        /// </summary>
        /// <param name="attributeId">Mã thuộc tính cần xóa</param>
        /// <param name="id">Mã mặt hàng có thuộc tính cần xóa</param>
        /// <returns></returns>
        public async Task<IActionResult> DeleteAttribute(long attributeId, int id)
        {
            var data = await CatalogDataService.GetAttributeAsync(attributeId);

            if (data == null)
                return RedirectToAction("Edit", new { id });

            ViewBag.ProductID = id;
            return View(data);
        }

        [HttpPost]
        [ActionName("DeleteAttribute")]
        public async Task<IActionResult> DeleteAttributePost(long attributeId, int productId)
        {
            await CatalogDataService.DeleteAttributeAsync(attributeId);
            return RedirectToAction("Edit", new { id = productId });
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
            {
                // 🔥 THÊM
                await CatalogDataService.AddAttributeAsync(model);
            }
            else
            {
                // 🔥 SỬA
                await CatalogDataService.UpdateAttributeAsync(model);
            }

            return RedirectToAction("Edit", new { id = model.ProductID });
        }





        /// <summary>
        /// Hiển thị danh sách ảnh của mặt hàng
        /// </summary>
        /// <param name="id">mã </param>
        /// <returns></returns>
        public IActionResult ListPhotos(int id)
        {
            return View();
        }


        /// <summary>
        /// Bổ sung ảnh cho mặt hàng
        /// </summary>
        /// <param name="id">mã mặt hàng cần bổ sung ảnh</param>
        /// <returns></returns>
        public IActionResult CreatePhoto(int id)
        {
            ViewBag.Title = "Thêm hình ảnh";
            ViewBag.ProductID = id;

            var model = new ProductPhoto()
            {
                ProductID = id,
                Description = "",
                DisplayOrder = 1,
                IsHidden = false,
                Photo = ""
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

            // tạo tên file
            string fileName = $"{Guid.NewGuid()}_{Photo.FileName}";
            string path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/products", fileName);

            using (var stream = new FileStream(path, FileMode.Create))
            {
                await Photo.CopyToAsync(stream);
            }

            // lưu DB
            await CatalogDataService.AddPhotoAsync(new ProductPhoto()
            {
                ProductID = id,
                Photo = fileName,
                Description = string.IsNullOrWhiteSpace(Description) ? "" : Description,
                DisplayOrder = DisplayOrder,
                IsHidden = IsHidden
            });

            return RedirectToAction("Edit", new { id = id });
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="photoId">Mã ảnh cần cập nhật</param>
        /// <param name="id">Mã mặt hàng có ảnh cần cập nhật</param>
        /// <returns></returns>
        public async Task<IActionResult> EditPhoto(int photoId, int id)
        {
            var photo = await CatalogDataService.GetPhotoAsync(photoId);
            if (photo == null)
                return RedirectToAction("Edit", new { id });

            ViewBag.ProductID = id;
            ViewBag.PhotoID = photoId;
            return View(photo);
        }


        [HttpPost]
        public async Task<IActionResult> EditPhoto(int photoId, int id, IFormFile Photo, string Description, int DisplayOrder, bool IsHidden)
        {
            var oldPhoto = await CatalogDataService.GetPhotoAsync(photoId);
            if (oldPhoto == null)
                return RedirectToAction("Edit", new { id });

            string fileName = oldPhoto.Photo;

            if (Photo != null && Photo.Length > 0)
            {
                fileName = $"{Guid.NewGuid()}_{Photo.FileName}";
                string path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/products", fileName);

                using (var stream = new FileStream(path, FileMode.Create))
                {
                    await Photo.CopyToAsync(stream);
                }
            }

            oldPhoto.Photo = fileName;
            oldPhoto.Description = string.IsNullOrWhiteSpace(Description) ? "" : Description;
            oldPhoto.DisplayOrder = DisplayOrder;
            oldPhoto.IsHidden = IsHidden;

            await CatalogDataService.UpdatePhotoAsync(oldPhoto);

            return RedirectToAction("Edit", new { id });
        }

        [HttpPost]
        public async Task<IActionResult> EditPhotoConfirmed(int photoId, int id, IFormFile Photo, string Description, int DisplayOrder, bool IsHidden)
        {
            var oldPhoto = await CatalogDataService.GetPhotoAsync(photoId);
            if (oldPhoto == null)
                return RedirectToAction("Edit", new { id });

            string fileName = oldPhoto.Photo;

            if (Photo != null && Photo.Length > 0)
            {
                fileName = $"{Guid.NewGuid()}_{Photo.FileName}";
                string path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/products", fileName);

                using (var stream = new FileStream(path, FileMode.Create))
                {
                    await Photo.CopyToAsync(stream);
                }
            }

            oldPhoto.Photo = fileName;
            oldPhoto.Description = Description;
            oldPhoto.DisplayOrder = DisplayOrder;
            oldPhoto.IsHidden = IsHidden;

            await CatalogDataService.UpdatePhotoAsync(oldPhoto);

            return RedirectToAction("Edit", new { id });
        }


        public async Task<IActionResult> DeletePhoto(int photoId, int id)
        {
            var photo = await CatalogDataService.GetPhotoAsync(photoId);
            if (photo == null)
                return RedirectToAction("Edit", new { id });

            ViewBag.ProductID = id;
            return View(photo);
        }


        [HttpPost]
        public async Task<IActionResult> DeletePhotoConfirmed(int photoId, int productId)
        {
            await CatalogDataService.DeletePhotoAsync(photoId);

            return RedirectToAction("Edit", new { id = productId });
        }
    }
}
