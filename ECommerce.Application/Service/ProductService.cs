using AutoMapper;
using ECommerce.Application.DTOs.Lookups;
using ECommerce.Application.DTOs.Products;
using ECommerce.Application.DTOs.ProductVariant.NestedVariant;
using ECommerce.Application.DTOs.ProductVariant.SimpleVariant;
using ECommerce.Application.Interface.Repository;
using ECommerce.Application.Interfaces.services;
using ECommerce.Domain.Entities.Products;

namespace ECommerce.Application.Service
{
    public class ProductService : IProductService
    {
        private readonly IProductRepository _productRepository;
        private readonly IMapper _mapper;
        public ProductService(IProductRepository productRepository, IMapper mapper)
        {
            _productRepository = productRepository;
            _mapper = mapper;
        }
        public async Task<int?> GetTotalProductsAsync()
        {
            return await _productRepository.GetTotalProductsAsync();
        }
        public async Task<IEnumerable<ProductDto>?> GetTopProductsAsync()
        {
            var topProductsDict = await _productRepository.GetTopProductsAsync();

            var productIds = topProductsDict.Keys.ToList();
            var allProducts = await _productRepository.GetAllProductsWithMainImageAsync();
            var products = allProducts
                .Where(p => productIds.Contains(p.Id));

            return products.Select(p => new ProductDto
            {
                Id = p.Id,
                NameAr = p.NameAr,
                NameEn = p.NameEn,
                TotalSold = topProductsDict.ContainsKey(p.Id) ? topProductsDict[p.Id] : 0
            })
            .OrderByDescending(p => p.TotalSold);
        }
        public async Task<IEnumerable<ProductDto>?> GetNewestProductsAsync()
        {
            var topProducts = await _productRepository.GetNewestProductsAsync();

            return _mapper.Map<IEnumerable<ProductDto>>(topProducts);
        }

        public async Task<IEnumerable<ProductDto>> GetAllAsync()
        {
            var products = await _productRepository.GetAllAsync();
            return _mapper.Map<IEnumerable<ProductDto>>(products);
        }

        public async Task<IEnumerable<ProductDto>> GetAllProductsWithMainImageAsync()
        {
            var productsWithImages = await _productRepository.GetAllProductsWithMainImageAsync();
            return _mapper.Map<IEnumerable<ProductDto>>(productsWithImages);
        }
        public async Task<IEnumerable<ProductDto>> GetAllByCategoryIdAsync(int categoryId)
        {
            var products = await _productRepository.GetProductsByCategoryIdAsync(categoryId);
            if (products == null || !products.Any())
            {
                return Enumerable.Empty<ProductDto>();
            }
            return _mapper.Map<IEnumerable<ProductDto>>(products);
        }
        public async Task<UpdateProductDto> GetProductWithAllDetailsAsync(int productId)
        {
            var productEntity = await _productRepository.GetAllProductDetailsAsync(productId);
            if (productEntity == null) return null;

            return MapProductToUpdateDto(productEntity);
        }
        public async Task<IEnumerable<ProductDto>> GetProductsByNameAsync(string name, int? categoryId, decimal? minPrice, decimal? maxPrice, bool inStockOnly = false)
        {
            var products = await _productRepository.GetProductsByNameAsync(name, categoryId, minPrice, maxPrice, inStockOnly);

            return _mapper.Map<IEnumerable<ProductDto>>(products);
        }
        public async Task<ProductDto?> GetByIdAsync(int id)
        {
            var product = await _productRepository.GetAllProductDetailsAsync(id);
            if (product == null) return null;

            return MapProductToProductDto(product);
        }
        public async Task<ProductDto?> GetProductByIdAsync(int id)
        {
            var product = await _productRepository.GetProductDetailsAsync(id);
            if (product == null) return null;

            return MapProductToProductDto(product);
        }

        public async Task<IEnumerable<DiscountTypeDto>> GetDiscountTypesAsync()
        {
            var discountTypes = await _productRepository.GetDiscountTypesAsync();

            return _mapper.Map<IEnumerable<DiscountTypeDto>>(discountTypes);
        }

        public async Task<ProductDto> CreateAsync(CreateProductDto product)
        {
            var productEntity = _mapper.Map<Product>(product);

            var createdProduct = await _productRepository.AddAsync(productEntity);
            return _mapper.Map<ProductDto>(createdProduct);
        }

        public async Task<ProductDto> CreateProductWithVariantsAsync(CreateProductDto dto)
        {
            var productEntity = MapCreateDtoToProductEntity(dto);

            var createdProduct = await _productRepository.AddAsync(productEntity);

            return _mapper.Map<ProductDto>(createdProduct);
        }

        public async Task<ProductDto> UpdateAsync(UpdateProductDto dto)
        {
            var existingProduct = await _productRepository.GetProductWithGraphByIdAsync(dto.Id);

            var updatedProduct = MapUpdateDtoToProduct(dto, existingProduct);

            var product = await _productRepository.UpdateProductAsync(updatedProduct);

            return _mapper.Map<ProductDto>(product);

        }
        public async Task DeleteAsync(int id)
        {
            await _productRepository.DeleteAsync(id);
        }
        private Product MapUpdateDtoToProduct(UpdateProductDto dto, Product existingProduct)
        {
            var mappedProduct = new Product
            {
                Id = existingProduct.Id,
                NameEn = dto.NameEn,
                NameAr = dto.NameAr,
                DescriptionEn = dto.DescriptionEn,
                DescriptionAr = dto.DescriptionAr,
                IsActive = dto.IsActive,
                CategoryId = dto.CategoryId,
                DiscountTypeId = dto.DiscountTypeId,
                DiscountAmount = dto.DiscountAmount,
                HasNestedVariants = dto.HasNestedVariants,
                ProductImages = new List<ProductImage>(),
                ProductVariants = new List<ProductVariant>(),
                Skus = new List<Sku>()
            };

            foreach (var imgDto in dto.ProductImages)
            {
                var originalImg = existingProduct.ProductImages?.FirstOrDefault(i => i.URL == imgDto.URL);

                mappedProduct.ProductImages.Add(new ProductImage
                {
                    Id = originalImg?.Id ?? 0,
                    ProductId = mappedProduct.Id,
                    URL = imgDto.URL,
                    IsMain = imgDto.IsMain,
                    AltText = imgDto.AltText
                });
            }

            string baseCode = (dto.NameEn ?? "PRD").Replace(" ", "").ToUpper();
            if (baseCode.Length > 6) baseCode = baseCode.Substring(0, 6);

            var originalVariants = existingProduct.ProductVariants?.ToList() ?? new List<ProductVariant>();
            var originalSkus = existingProduct.Skus?.ToList() ?? new List<Sku>();

            if (!dto.HasNestedVariants)
            {
                foreach (var variantDto in dto.SimpleProductVariants)
                {
                    var originalVariant = originalVariants.FirstOrDefault(v => v.Id == variantDto.Id && variantDto.Id > 0);

                    var variantEntity = new ProductVariant
                    {
                        Id = originalVariant?.Id ?? 0,
                        ProductId = mappedProduct.Id,
                        NameEn = variantDto.NameEn,
                        NameAr = variantDto.NameAr,
                        IsMainVariant = true,
                        ProductVariantOptions = new List<ProductVariantOptions>()
                    };

                    var originalOptions = originalVariant?.ProductVariantOptions?.ToList() ?? new List<ProductVariantOptions>();

                    foreach (var optionDto in variantDto.Options)
                    {
                        var originalOption = originalOptions.FirstOrDefault(o => o.Id == optionDto.Id && optionDto.Id > 0);

                        var optionEntity = new ProductVariantOptions
                        {
                            Id = originalOption?.Id ?? 0,
                            NameEn = optionDto.NameEn,
                            NameAr = optionDto.NameAr
                        };
                        variantEntity.ProductVariantOptions.Add(optionEntity);

                        var originalSku = originalSkus.FirstOrDefault(s =>
                            s.SKUJoinOptions != null && originalOption != null &&
                            s.SKUJoinOptions.Any(jo => jo.ProductVariantOptionsId == originalOption.Id));

                        string variantCode = optionDto.NameEn.Replace(" ", "").ToUpper();

                        var newSku = new Sku
                        {
                            Id = originalSku?.Id ?? 0,
                            ProductId = mappedProduct.Id,
                            SkuCode = originalSku?.SkuCode ?? $"{baseCode}-{variantCode}",
                            Price = optionDto.Price,
                            Stock = optionDto.Stock,
                            IsActive = true,
                            SKUJoinOptions = new List<SKUProductVariantOptions>()
                        };

                        newSku.SKUJoinOptions.Add(new SKUProductVariantOptions
                        {
                            Id = originalSku?.SKUJoinOptions?.FirstOrDefault()?.Id ?? 0,
                            ProductVariantOptions = optionEntity,
                            Sku = newSku
                        });

                        mappedProduct.Skus.Add(newSku);
                    }

                    mappedProduct.ProductVariants.Add(variantEntity);
                }
            }
            else
            {
                foreach (var nestedDto in dto.NestedProductVariants)
                {
                    var originalMainVariant = originalVariants.FirstOrDefault(v => v.Id == nestedDto.Id && nestedDto.Id > 0);

                    var mainVariant = new ProductVariant
                    {
                        Id = originalMainVariant?.Id ?? 0,
                        ProductId = mappedProduct.Id,
                        NameEn = nestedDto.NameEn,
                        NameAr = nestedDto.NameAr,
                        IsMainVariant = true,
                        ProductVariantOptions = new List<ProductVariantOptions>()
                    };

                    var originalMainOptions = originalMainVariant?.ProductVariantOptions?.ToList() ?? new List<ProductVariantOptions>();

                    foreach (var mainOptDto in nestedDto.Options)
                    {
                        var originalMainOpt = originalMainOptions.FirstOrDefault(o => o.Id == mainOptDto.Id && mainOptDto.Id > 0);

                        var mainOption = new ProductVariantOptions
                        {
                            Id = originalMainOpt?.Id ?? 0,
                            NameEn = mainOptDto.NameEn,
                            NameAr = mainOptDto.NameAr
                        };
                        mainVariant.ProductVariantOptions.Add(mainOption);

                        foreach (var subVarDto in mainOptDto.SubVariants)
                        {
                            var originalSubVariant = originalVariants.FirstOrDefault(v => v.Id == subVarDto.Id && subVarDto.Id > 0);

                            var subVariant = new ProductVariant
                            {
                                Id = originalSubVariant?.Id ?? 0,
                                ProductId = mappedProduct.Id,
                                NameEn = subVarDto.NameEn,
                                NameAr = subVarDto.NameAr,
                                IsMainVariant = false,
                                ProductVariantOptions = new List<ProductVariantOptions>()
                            };

                            var originalSubOptions = originalSubVariant?.ProductVariantOptions?.ToList() ?? new List<ProductVariantOptions>();

                            foreach (var subOptDto in subVarDto.SubOptions)
                            {
                                var originalSubOpt = originalSubOptions.FirstOrDefault(o => o.Id == subOptDto.Id && subOptDto.Id > 0);

                                var subOption = new ProductVariantOptions
                                {
                                    Id = originalSubOpt?.Id ?? 0,
                                    NameEn = subOptDto.NameEn,
                                    NameAr = subOptDto.NameAr
                                };
                                subVariant.ProductVariantOptions.Add(subOption);

                                var originalSku = originalSkus.FirstOrDefault(s =>
                                    s.SKUJoinOptions != null && originalMainOpt != null && originalSubOpt != null &&
                                    s.SKUJoinOptions.Any(jo => jo.ProductVariantOptionsId == originalMainOpt.Id) &&
                                    s.SKUJoinOptions.Any(jo => jo.ProductVariantOptionsId == originalSubOpt.Id));

                                string mainCode = mainOptDto.NameEn.Replace(" ", "").ToUpper();
                                string subCode = subOptDto.NameEn.Replace(" ", "").ToUpper();

                                var newSku = new Sku
                                {
                                    Id = originalSku?.Id ?? 0,
                                    ProductId = mappedProduct.Id,
                                    SkuCode = originalSku?.SkuCode ?? $"{baseCode}-{mainCode}-{subCode}",
                                    Price = subOptDto.Price,
                                    Stock = subOptDto.Stock,
                                    IsActive = true,
                                    SKUJoinOptions = new List<SKUProductVariantOptions>()
                                };

                                newSku.SKUJoinOptions.Add(new SKUProductVariantOptions
                                {
                                    Id = originalSku?.SKUJoinOptions?.FirstOrDefault(jo => jo.ProductVariantOptionsId == originalMainOpt?.Id)?.Id ?? 0,
                                    ProductVariantOptions = mainOption,
                                    Sku = newSku
                                });

                                newSku.SKUJoinOptions.Add(new SKUProductVariantOptions
                                {
                                    Id = originalSku?.SKUJoinOptions?.FirstOrDefault(jo => jo.ProductVariantOptionsId == originalSubOpt?.Id)?.Id ?? 0,
                                    ProductVariantOptions = subOption,
                                    Sku = newSku
                                });

                                mappedProduct.Skus.Add(newSku);
                            }
                            mappedProduct.ProductVariants.Add(subVariant);
                        }
                    }
                    mappedProduct.ProductVariants.Add(mainVariant);
                }
            }
            return mappedProduct;
        }
        private UpdateProductDto MapProductToUpdateDto(Product productEntity)
        {
            var updateDto = _mapper.Map<UpdateProductDto>(productEntity);
            updateDto.HasNestedVariants = productEntity.HasNestedVariants;

            updateDto.SimpleProductVariants = new List<SimpleVariantDto>();
            updateDto.NestedProductVariants = new List<NestedVariantDto>();

            var productVariants = productEntity.ProductVariants ?? new List<ProductVariant>();
            var skus = productEntity.Skus ?? new List<Sku>();

            if (!productEntity.HasNestedVariants)
            {
                foreach (var variantEntity in productVariants)
                {
                    var simpleVariant = new SimpleVariantDto
                    {
                        Id = variantEntity.Id,
                        NameEn = variantEntity.NameEn,
                        NameAr = variantEntity.NameAr,
                        Options = new List<SimpleOptionDto>()
                    };

                    foreach (var optionEntity in variantEntity.ProductVariantOptions)
                    {
                        var matchingSku = skus.FirstOrDefault(s => s.SKUJoinOptions != null &&
                            s.SKUJoinOptions.Any(jo => jo.ProductVariantOptionsId == optionEntity.Id));

                        if (matchingSku != null)
                        {
                            simpleVariant.Options.Add(new SimpleOptionDto
                            {
                                Id = optionEntity.Id,
                                ProductVariantId = variantEntity.Id,
                                NameEn = optionEntity.NameEn,
                                NameAr = optionEntity.NameAr,
                                Price = matchingSku.Price,
                                Stock = matchingSku.Stock
                            });
                        }
                    }
                    updateDto.SimpleProductVariants.Add(simpleVariant);
                }
            }
            else
            {
                if (skus.Any())
                {
                    foreach (var sku in skus)
                    {
                        if (sku.SKUJoinOptions == null || sku.SKUJoinOptions.Count < 2)
                            continue;

                        var joinedVariantOptions = sku.SKUJoinOptions
                            .Select(jo => jo.ProductVariantOptions)
                            .Where(o => o != null && o.ProductVariant != null)
                            .ToList();

                        var mainOptionEntity = joinedVariantOptions.FirstOrDefault(o => o.ProductVariant.IsMainVariant);
                        var subOptionEntity = joinedVariantOptions.FirstOrDefault(o => !o.ProductVariant.IsMainVariant);

                        if (mainOptionEntity == null || subOptionEntity == null)
                            continue;

                        var mainVariantEntity = mainOptionEntity.ProductVariant;
                        var subVariantEntity = subOptionEntity.ProductVariant;

                        var nestedVariantDto = updateDto.NestedProductVariants
                            .FirstOrDefault(v => v.Id == mainVariantEntity.Id);
                        if (nestedVariantDto == null)
                        {
                            nestedVariantDto = new NestedVariantDto
                            {
                                Id = mainVariantEntity.Id,
                                NameEn = mainVariantEntity.NameEn,
                                NameAr = mainVariantEntity.NameAr,
                                Options = new List<NestedMainOptionDto>()
                            };
                            updateDto.NestedProductVariants.Add(nestedVariantDto);
                        }

                        var mainOptionDto = nestedVariantDto.Options
                            .FirstOrDefault(o => o.Id == mainOptionEntity.Id);
                        if (mainOptionDto == null)
                        {
                            mainOptionDto = new NestedMainOptionDto
                            {
                                Id = mainOptionEntity.Id,
                                ProductVariantId = mainVariantEntity.Id,
                                NameEn = mainOptionEntity.NameEn,
                                NameAr = mainOptionEntity.NameAr,
                                SubVariants = new List<NestedSubVariantDto>()
                            };
                            nestedVariantDto.Options.Add(mainOptionDto);
                        }

                        var subVariantDto = mainOptionDto.SubVariants
                            .FirstOrDefault(v => v.Id == subVariantEntity.Id);
                        if (subVariantDto == null)
                        {
                            subVariantDto = new NestedSubVariantDto
                            {
                                Id = subVariantEntity.Id,
                                ParentOptionId = mainOptionEntity.Id,
                                NameEn = subVariantEntity.NameEn,
                                NameAr = subVariantEntity.NameAr,
                                SubOptions = new List<NestedSubOptionDto>()
                            };
                            mainOptionDto.SubVariants.Add(subVariantDto);
                        }

                        if (!subVariantDto.SubOptions.Any(o => o.Id == subOptionEntity.Id))
                        {
                            subVariantDto.SubOptions.Add(new NestedSubOptionDto
                            {
                                Id = subOptionEntity.Id,
                                ProductVariantId = subVariantEntity.Id,
                                NameEn = subOptionEntity.NameEn,
                                NameAr = subOptionEntity.NameAr,
                                Price = sku.Price,
                                Stock = sku.Stock
                            });
                        }
                    }
                }
                else
                {

                    var mainVariants = productVariants.Where(v => v.IsMainVariant).ToList();
                    var subVariants = productVariants.Where(v => !v.IsMainVariant).ToList();

                    foreach (var mainVariant in mainVariants)
                    {
                        var nestedVariantDto = updateDto.NestedProductVariants
                            .FirstOrDefault(v => v.Id == mainVariant.Id);

                        if (nestedVariantDto == null)
                        {
                            nestedVariantDto = new NestedVariantDto
                            {
                                Id = mainVariant.Id,
                                NameEn = mainVariant.NameEn,
                                NameAr = mainVariant.NameAr,
                                Options = new List<NestedMainOptionDto>()
                            };
                            updateDto.NestedProductVariants.Add(nestedVariantDto);
                        }

                        foreach (var mainOption in mainVariant.ProductVariantOptions)
                        {
                            var mainOptionDto = nestedVariantDto.Options
                                .FirstOrDefault(o => o.Id == mainOption.Id);

                            if (mainOptionDto == null)
                            {
                                mainOptionDto = new NestedMainOptionDto
                                {
                                    Id = mainOption.Id,
                                    ProductVariantId = mainVariant.Id,
                                    NameEn = mainOption.NameEn,
                                    NameAr = mainOption.NameAr,
                                    SubVariants = new List<NestedSubVariantDto>()
                                };
                                nestedVariantDto.Options.Add(mainOptionDto);
                            }

                            foreach (var subVariant in subVariants)
                            {
                                var subVariantDto = mainOptionDto.SubVariants
                                    .FirstOrDefault(v => v.Id == subVariant.Id);

                                if (subVariantDto == null)
                                {
                                    subVariantDto = new NestedSubVariantDto
                                    {
                                        Id = subVariant.Id,
                                        ParentOptionId = mainOption.Id,
                                        NameEn = subVariant.NameEn,
                                        NameAr = subVariant.NameAr,
                                        SubOptions = new List<NestedSubOptionDto>()
                                    };
                                    mainOptionDto.SubVariants.Add(subVariantDto);
                                }
                            }
                        }
                    }
                }
            }

            return updateDto;
        }
        private Product MapCreateDtoToProductEntity(CreateProductDto dto)
        {
            var productEntity = _mapper.Map<Product>(dto);
            productEntity.ProductVariants = new List<ProductVariant>();
            productEntity.Skus = new List<Sku>();

            var variantCache = new Dictionary<string, ProductVariant>();
            var optionCache = new Dictionary<string, ProductVariantOptions>();

            string baseProductCode = dto.NameEn.Replace(" ", "").ToUpper();
            if (baseProductCode.Length > 6) baseProductCode = baseProductCode.Substring(0, 6);


            if (!dto.HasNestedVariants && dto.SimpleProductVariants?.Any() == true)
            {
                foreach (var simpleVar in dto.SimpleProductVariants)
                {
                    var variant = new ProductVariant
                    {
                        NameEn = simpleVar.NameEn,
                        NameAr = simpleVar.NameAr,
                        ProductVariantOptions = new List<ProductVariantOptions>()
                    };

                    foreach (var opt in simpleVar.Options)
                    {
                        var option = new ProductVariantOptions { NameEn = opt.NameEn, NameAr = opt.NameAr };
                        variant.ProductVariantOptions.Add(option);

                        string variantCode = opt.NameEn.Replace(" ", "").ToUpper();
                        var sku = new Sku
                        {
                            SkuCode = $"{baseProductCode}-{variantCode}",
                            Price = opt.Price,
                            Stock = opt.Stock,
                            IsActive = true,
                            SKUJoinOptions = new List<SKUProductVariantOptions>()
                        };

                        sku.SKUJoinOptions.Add(new SKUProductVariantOptions { ProductVariantOptions = option, Sku = sku });
                        productEntity.Skus.Add(sku);
                    }
                    productEntity.ProductVariants.Add(variant);
                }
            }

            else if (dto.HasNestedVariants && dto.NestedProductVariants?.Any() == true)
            {
                foreach (var nestedVar in dto.NestedProductVariants)
                {
                    if (!variantCache.TryGetValue(nestedVar.NameEn, out var mainVariant))
                    {
                        mainVariant = new ProductVariant { NameEn = nestedVar.NameEn, NameAr = nestedVar.NameAr, IsMainVariant = true, ProductVariantOptions = new List<ProductVariantOptions>() };
                        variantCache[nestedVar.NameEn] = mainVariant;
                        productEntity.ProductVariants.Add(mainVariant);
                    }

                    foreach (var mainOpt in nestedVar.Options)
                    {
                        string mainOptKey = $"{nestedVar.NameEn}_{mainOpt.NameEn}";
                        if (!optionCache.TryGetValue(mainOptKey, out var mainOptionEntity))
                        {
                            mainOptionEntity = new ProductVariantOptions { NameEn = mainOpt.NameEn, NameAr = mainOpt.NameAr };
                            optionCache[mainOptKey] = mainOptionEntity;
                            mainVariant.ProductVariantOptions.Add(mainOptionEntity);
                        }

                        foreach (var subVar in mainOpt.SubVariants)
                        {
                            if (!variantCache.TryGetValue(subVar.NameEn, out var subVariant))
                            {
                                subVariant = new ProductVariant { NameEn = subVar.NameEn, NameAr = subVar.NameAr, ProductVariantOptions = new List<ProductVariantOptions>() };
                                variantCache[subVar.NameEn] = subVariant;
                                productEntity.ProductVariants.Add(subVariant);
                            }

                            foreach (var subOpt in subVar.SubOptions)
                            {
                                string subOptKey = $"{subVar.NameEn}_{subOpt.NameEn}";
                                if (!optionCache.TryGetValue(subOptKey, out var subOptionEntity))
                                {
                                    subOptionEntity = new ProductVariantOptions { NameEn = subOpt.NameEn, NameAr = subOpt.NameAr };
                                    optionCache[subOptKey] = subOptionEntity;
                                    subVariant.ProductVariantOptions.Add(subOptionEntity);
                                }

                                string mainCode = mainOpt.NameEn.Replace(" ", "").ToUpper();
                                string subCode = subOpt.NameEn.Replace(" ", "").ToUpper();

                                var sku = new Sku
                                {
                                    SkuCode = $"{baseProductCode}-{mainCode}-{subCode}",
                                    Price = subOpt.Price,
                                    Stock = subOpt.Stock,
                                    IsActive = true,
                                    SKUJoinOptions = new List<SKUProductVariantOptions>()
                                };

                                sku.SKUJoinOptions.Add(new SKUProductVariantOptions { ProductVariantOptions = mainOptionEntity, Sku = sku });
                                sku.SKUJoinOptions.Add(new SKUProductVariantOptions { ProductVariantOptions = subOptionEntity, Sku = sku });

                                productEntity.Skus.Add(sku);
                            }
                        }
                    }
                }
            }

            return productEntity;
        }
        private ProductDto MapProductToProductDto(Product productEntity)
        {
            var ProductDto = _mapper.Map<ProductDto>(productEntity);
            ProductDto.HasNestedVariants = productEntity.HasNestedVariants;

            ProductDto.SimpleProductVariants = new List<SimpleVariantDto>();
            ProductDto.NestedProductVariants = new List<NestedVariantDto>();

            var productVariants = productEntity.ProductVariants ?? new List<ProductVariant>();
            var skus = productEntity.Skus ?? new List<Sku>();

            if (!productEntity.HasNestedVariants)
            {
                foreach (var variantEntity in productVariants)
                {
                    var simpleVariant = new SimpleVariantDto
                    {
                        Id = variantEntity.Id,
                        NameEn = variantEntity.NameEn,
                        NameAr = variantEntity.NameAr,
                        Options = new List<SimpleOptionDto>()
                    };

                    foreach (var optionEntity in variantEntity.ProductVariantOptions)
                    {
                        var matchingSku = skus.FirstOrDefault(s => s.SKUJoinOptions != null &&
                            s.SKUJoinOptions.Any(jo => jo.ProductVariantOptionsId == optionEntity.Id));

                        if (matchingSku != null)
                        {
                            simpleVariant.Options.Add(new SimpleOptionDto
                            {
                                Id = optionEntity.Id,
                                NameEn = optionEntity.NameEn,
                                NameAr = optionEntity.NameAr,
                                Price = matchingSku.Price,
                                Stock = matchingSku.Stock
                            });
                        }
                    }
                    ProductDto.SimpleProductVariants.Add(simpleVariant);
                }
            }

            else
            {
                foreach (var sku in skus)
                {
                    if (sku.SKUJoinOptions == null || sku.SKUJoinOptions.Count < 2)
                        continue;

                    var joinedVariantOptions = sku.SKUJoinOptions
                        .Select(jo => jo.ProductVariantOptions)
                        .Where(o => o != null && o.ProductVariant != null)
                        .ToList();

                    var mainOptions = joinedVariantOptions.Where(o => o.ProductVariant.IsMainVariant).ToList();
                    var subOptions = joinedVariantOptions.Where(o => !o.ProductVariant.IsMainVariant).ToList();

                    foreach (var mainOptionEntity in mainOptions)
                    {
                        var mainVariantEntity = mainOptionEntity.ProductVariant;

                        foreach (var subOptionEntity in subOptions)
                        {
                            var subVariantEntity = subOptionEntity.ProductVariant;

                            var nestedVariantDto = ProductDto.NestedProductVariants
                                .FirstOrDefault(v => v.Id == mainVariantEntity.Id);
                            if (nestedVariantDto == null)
                            {
                                nestedVariantDto = new NestedVariantDto
                                {
                                    Id = mainVariantEntity.Id,
                                    NameEn = mainVariantEntity.NameEn,
                                    NameAr = mainVariantEntity.NameAr,
                                    Options = new List<NestedMainOptionDto>()
                                };
                                ProductDto.NestedProductVariants.Add(nestedVariantDto);
                            }

                            var mainOptionDto = nestedVariantDto.Options
                                .FirstOrDefault(o => o.Id == mainOptionEntity.Id);
                            if (mainOptionDto == null)
                            {
                                mainOptionDto = new NestedMainOptionDto
                                {
                                    Id = mainOptionEntity.Id,
                                    NameEn = mainOptionEntity.NameEn,
                                    NameAr = mainOptionEntity.NameAr,
                                    SubVariants = new List<NestedSubVariantDto>()
                                };
                                nestedVariantDto.Options.Add(mainOptionDto);
                            }

                            var subVariantDto = mainOptionDto.SubVariants
                                .FirstOrDefault(v => v.Id == subVariantEntity.Id);
                            if (subVariantDto == null)
                            {
                                subVariantDto = new NestedSubVariantDto
                                {
                                    Id = subVariantEntity.Id,
                                    NameEn = subVariantEntity.NameEn,
                                    NameAr = subVariantEntity.NameAr,
                                    SubOptions = new List<NestedSubOptionDto>()
                                };
                                mainOptionDto.SubVariants.Add(subVariantDto);
                            }

                            if (!subVariantDto.SubOptions.Any(o => o.Id == subOptionEntity.Id))
                            {
                                var SubOption = new NestedSubOptionDto
                                {
                                    Id = subOptionEntity.Id,
                                    NameEn = subOptionEntity.NameEn,
                                    NameAr = subOptionEntity.NameAr,
                                    Price = sku.Price,
                                    Stock = sku.Stock
                                };
                                subVariantDto.SubOptions.Add(SubOption);
                            }
                        }
                    }
                }
            }

            return ProductDto;
        }

    }
}