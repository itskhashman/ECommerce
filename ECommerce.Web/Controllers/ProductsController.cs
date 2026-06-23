using AutoMapper;
using ECommerce.Application.DTOs.Category;
using ECommerce.Application.DTOs.ProductImage;
using ECommerce.Application.DTOs.Products;
using ECommerce.Application.Interfaces;
using ECommerce.Application.Interfaces.services;
using ECommerce.Web.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ECommerce.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ProductsController : Controller
    {
        private readonly IProductService _productService;
        private readonly IUserService _userService;
        private readonly ICategoryService _categoryService;
        private readonly IMapper _mapper;
        private readonly IFileStorageService _fileStorageService;

        public ProductsController(
            IProductService productService,
            ICategoryService categoryService,
            IUserService userService,
            IMapper mapper,
            IFileStorageService fileStorageService)
        {
            _productService = productService;
            _categoryService = categoryService;
            _userService = userService;
            _mapper = mapper;
            _fileStorageService = fileStorageService;
        }
        [HttpGet("Manage/Products")]
        public async Task<IActionResult> Index()
        {
            var products = await _productService.GetAllProductsWithMainImageAsync();
            return View(products);
        }
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var product = await _productService.GetByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            product.User = await _userService.GetUserByIdAsync(product.CreatedBy);
            return PartialView(product);
        }
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateDropdownsAsync();
            ViewBag.SubCategories = new SelectList(Enumerable.Empty<SelectListItem>());
            return PartialView();
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateProductDto dto)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync();
                return PartialView(dto);
            }

            try
            {

                dto.ProductImages = new List<ProductImageDto>();
                if (dto.ImageFiles != null && dto.ImageFiles.Any())
                {
                    string safeName = string.IsNullOrWhiteSpace(dto.NameEn) ? "Product" : dto.NameEn;
                    for (int i = 0; i < dto.ImageFiles.Count; i++)
                    {
                        var file = dto.ImageFiles[i];
                        if (file.Length > 0)
                        {
                            string customName = $"{safeName}-{Guid.NewGuid():N}";
                            string fileUrl = await _fileStorageService.UploadFileAsync(file, "products", customName);

                            if (!string.IsNullOrEmpty(fileUrl))
                            {
                                dto.ProductImages.Add(new ProductImageDto
                                {
                                    URL = fileUrl,
                                    IsMain = (i == 0)
                                });
                            }
                        }
                    }
                }

                await _productService.CreateProductWithVariantsAsync(dto);

                TempData["AlertTitle"] = "Added!";
                TempData["AlertMessage"] = "Product created successfully.";
                TempData["AlertType"] = "success";

                return Json(new { success = true, message = "Product created successfully!" });
            }
            catch (ApplicationException ex)
            {
                ViewBag.AlertTitle = "Create Error";
                ViewBag.AlertMessage = ex.Message;
                ViewBag.AlertType = "error";

                await PopulateDropdownsAsync();
                return PartialView(dto);
            }
            catch (Exception)
            {
                ViewBag.AlertTitle = "Server Error";
                ViewBag.AlertMessage = "Something went wrong on our end. Please try again later.";
                ViewBag.AlertType = "error";

                await PopulateDropdownsAsync();
                return PartialView(dto);
            }

        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _productService.GetProductWithAllDetailsAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            await PopulateEditDropdownsAsync(product);
            return PartialView(product); 
        }

        [HttpPost]
        public async Task<IActionResult> Edit(UpdateProductDto product)
        {
            if (!ModelState.IsValid)
            {
                await PopulateEditDropdownsAsync(product);
                return PartialView(product);
            }

           
            try
            {
                if (product.ImageFiles != null && product.ImageFiles.Any())
                {
                    string safeProductName = string.IsNullOrWhiteSpace(product.NameEn) ? "Product" : product.NameEn;

                    for (int i = 0; i < product.ImageFiles.Count; i++)
                    {
                        var file = product.ImageFiles[i];
                        if (file.Length > 0)
                        {
                            string customName = $"{safeProductName}-{product.Id}-{Guid.NewGuid():N}";
                            string fileUrl = await _fileStorageService.UploadFileAsync(file, "products", customName);

                            if (!string.IsNullOrEmpty(fileUrl))
                            {
                                product.ProductImages.Add(new ProductImageDto
                                {
                                    URL = fileUrl,
                                    IsMain = false
                                });
                            }
                        }
                    }
                }

                await _productService.UpdateAsync(product);

                TempData["AlertTitle"] = "Updated!";
                TempData["AlertMessage"] = "Product updates applied successfully.";
                TempData["AlertType"] = "success";

                return Json(new { success = true, message = "Product updated successfully!" });
            }
            catch (ApplicationException ex)
            {
                ViewBag.AlertTitle = "Update Error";
                ViewBag.AlertMessage = ex.Message;
                ViewBag.AlertType = "error";

                await PopulateEditDropdownsAsync(product);
                return PartialView(product);
            }
            catch (Exception)
            {
                ViewBag.AlertTitle = "Server Error";
                ViewBag.AlertMessage = "Something went wrong on our end. Please try again later.";
                ViewBag.AlertType = "error";

                await PopulateEditDropdownsAsync(product);
                return PartialView(product);
            }

        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            await _productService.DeleteAsync(id);
            return RedirectToAction("Index");
        }

        [HttpGet]
        private async Task PopulateDropdownsAsync()
        {
            var mainCategories = await _categoryService.GetAllMainCategoriesAsync();
            var discountTypes = await _productService.GetDiscountTypesAsync();
            ViewBag.DiscountTypes = new SelectList(discountTypes, "Id", "NameEn");
            ViewBag.MainCategories = new SelectList(mainCategories, "Id", "NameEn");
        }
        [HttpGet]
        private async Task PopulateEditDropdownsAsync(UpdateProductDto model)
        {
            var mainCategories = await _categoryService.GetAllMainCategoriesAsync();
            var subCategories = await _categoryService.GetAllSubCategoriesAsync();

            CategoryDto mainCategory = subCategories.FirstOrDefault(cat => cat.Id == model.CategoryId);
            if (mainCategory != null)
            {
                model.MainCategoryId = (int)mainCategory.ParentCategoryId;
            }

            var discountTypes = await _productService.GetDiscountTypesAsync();
            ViewBag.MainCategories = new SelectList(mainCategories, "Id", "NameEn");
            ViewBag.SubCategories = new SelectList(subCategories.Where(cat => cat.ParentCategoryId == model.MainCategoryId).ToList(), "Id", "NameEn");
            ViewBag.DiscountTypes = new SelectList(discountTypes, "Id", "NameEn");
        }
    }
}