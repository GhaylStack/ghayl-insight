using Asp.Versioning;
using GhaylInsight.Framework.Eventing;
using GhaylInsight.Framework.Persistence;
using GhaylInsight.Framework.Shared.Constants;
using GhaylInsight.Framework.Web.Modules;
using GhaylInsight.Modules.Catalog.Authorization;
using GhaylInsight.Modules.Catalog.Contracts.Authorization;
using GhaylInsight.Modules.Catalog.Data;
using GhaylInsight.Modules.Files.Contracts;
using GhaylInsight.Modules.Catalog.Features.v1.Brands.CreateBrand;
using GhaylInsight.Modules.Catalog.Features.v1.Brands.DeleteBrand;
using GhaylInsight.Modules.Catalog.Features.v1.Brands.GetBrandById;
using GhaylInsight.Modules.Catalog.Features.v1.Brands.ListTrashedBrands;
using GhaylInsight.Modules.Catalog.Features.v1.Brands.RestoreBrand;
using GhaylInsight.Modules.Catalog.Features.v1.Brands.SearchBrands;
using GhaylInsight.Modules.Catalog.Features.v1.Brands.UpdateBrand;
using GhaylInsight.Modules.Catalog.Features.v1.Categories.CreateCategory;
using GhaylInsight.Modules.Catalog.Features.v1.Categories.DeleteCategory;
using GhaylInsight.Modules.Catalog.Features.v1.Categories.GetCategoryById;
using GhaylInsight.Modules.Catalog.Features.v1.Categories.GetCategoryTree;
using GhaylInsight.Modules.Catalog.Features.v1.Categories.ListTrashedCategories;
using GhaylInsight.Modules.Catalog.Features.v1.Categories.RestoreCategory;
using GhaylInsight.Modules.Catalog.Features.v1.Categories.SearchCategories;
using GhaylInsight.Modules.Catalog.Features.v1.Categories.UpdateCategory;
using GhaylInsight.Modules.Catalog.Features.v1.Products.AddProductImage;
using GhaylInsight.Modules.Catalog.Features.v1.Products.AdjustProductStock;
using GhaylInsight.Modules.Catalog.Features.v1.Products.ChangeProductPrice;
using GhaylInsight.Modules.Catalog.Features.v1.Products.CreateProduct;
using GhaylInsight.Modules.Catalog.Features.v1.Products.DeleteProduct;
using GhaylInsight.Modules.Catalog.Features.v1.Products.GetProductById;
using GhaylInsight.Modules.Catalog.Features.v1.Products.ListTrashedProducts;
using GhaylInsight.Modules.Catalog.Features.v1.Products.RemoveProductImage;
using GhaylInsight.Modules.Catalog.Features.v1.Products.ReorderProductImages;
using GhaylInsight.Modules.Catalog.Features.v1.Products.RestoreProduct;
using GhaylInsight.Modules.Catalog.Features.v1.Products.SearchProducts;
using GhaylInsight.Modules.Catalog.Features.v1.Products.SetProductThumbnail;
using GhaylInsight.Modules.Catalog.Features.v1.Products.UpdateProduct;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

[assembly: GhaylModule(typeof(GhaylInsight.Modules.Catalog.CatalogModule), 600)]

namespace GhaylInsight.Modules.Catalog;

public sealed class CatalogModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        PermissionConstants.Register(CatalogPermissions.All);

        builder.Services.AddHeroDbContext<CatalogDbContext>();
        builder.Services.AddScoped<IDbInitializer, CatalogDbInitializer>();

        // OwnerType=Product policy for Files module attachments (product images).
        builder.Services.AddScoped<IFileAccessPolicy, ProductFileAccessPolicy>();

        // Keeps persisted product-image URLs pointing at their FileAsset when Files moves its object.
        builder.Services.AddIntegrationEventHandlers(typeof(CatalogModule).Assembly);

        builder.Services.AddHealthChecks()
            .AddDbContextCheck<CatalogDbContext>(
                name: "db:catalog",
                failureStatus: HealthStatus.Unhealthy);
    }

    public void ConfigureMiddleware(IApplicationBuilder app)
    {
        // No custom middleware needed
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var versionSet = endpoints.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1))
            .ReportApiVersions()
            .Build();

        var group = endpoints
            .MapGroup("api/v{version:apiVersion}/catalog")
            .WithTags("Catalog")
            .WithApiVersionSet(versionSet)
            .RequireAuthorization();

        // Trash routes registered first so the literal `/trash` segment wins
        // over the catch-all `/{id:guid}`.
        group.MapListTrashedBrandsEndpoint();
        group.MapRestoreBrandEndpoint();
        group.MapCreateBrandEndpoint();
        group.MapUpdateBrandEndpoint();
        group.MapDeleteBrandEndpoint();
        group.MapGetBrandByIdEndpoint();
        group.MapSearchBrandsEndpoint();

        // Category /tree and /trash must be registered before /{categoryId:guid}
        // so the literal routes win.
        group.MapGetCategoryTreeEndpoint();
        group.MapListTrashedCategoriesEndpoint();
        group.MapRestoreCategoryEndpoint();
        group.MapCreateCategoryEndpoint();
        group.MapUpdateCategoryEndpoint();
        group.MapDeleteCategoryEndpoint();
        group.MapGetCategoryByIdEndpoint();
        group.MapSearchCategoriesEndpoint();

        group.MapListTrashedProductsEndpoint();
        group.MapRestoreProductEndpoint();
        group.MapCreateProductEndpoint();
        group.MapUpdateProductEndpoint();
        group.MapDeleteProductEndpoint();
        group.MapChangeProductPriceEndpoint();
        group.MapAdjustProductStockEndpoint();

        // Product images — collection sub-resource under /products/{id}/images.
        group.MapAddProductImageEndpoint();
        group.MapRemoveProductImageEndpoint();
        group.MapSetProductThumbnailEndpoint();
        group.MapReorderProductImagesEndpoint();

        group.MapGetProductByIdEndpoint();
        group.MapSearchProductsEndpoint();
    }
}
