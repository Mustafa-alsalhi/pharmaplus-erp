using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaPlus.Application.Common.Interfaces;
using PharmaPlus.Application.Common.Models;
using PharmaPlus.Domain.Identity;
using PharmaPlus.Domain.Medicines;
using PharmaPlus.Infrastructure.Identity;
using PharmaPlus.Infrastructure.Persistence;

namespace PharmaPlus.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class MedicinesController : ControllerBase
{
    private readonly PharmaPlusDbContext _dbContext;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUserService;

    public MedicinesController(
        PharmaPlusDbContext dbContext,
        ITenantContext tenantContext,
        ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
        _currentUserService = currentUserService;
    }

    public sealed record CreateMedicineRequest(
        string SKU,
        string ArabicName,
        string EnglishName,
        Guid CategoryId,
        Guid BaseUnitId,
        decimal PurchasePrice,
        decimal SellingPrice,
        decimal WholesalePrice = 0,
        Guid? ManufacturerId = null,
        string? GenericName = null,
        string? BrandName = null,
        string? ActiveIngredient = null,
        string? Strength = null,
        string? DosageForm = null,
        string? PackageSize = null,
        string? PrimaryBarcode = null,
        decimal MinimumStock = 0,
        decimal ReorderLevel = 0,
        bool RequiresPrescription = false,
        string? StorageInstructions = null,
        string? Description = null,
        ProductType ProductType = ProductType.Medicine);

    public sealed record AddBarcodeRequest(string Barcode, Guid UnitOfMeasureId, bool IsPrimary = false);
    public sealed record AddUnitConversionRequest(Guid FromUnitId, Guid ToUnitId, decimal ConversionFactor);
    public sealed record UpsertPriceRequest(
        Guid? BranchId,
        Guid UnitOfMeasureId,
        decimal PurchasePrice,
        decimal SellingPrice,
        decimal WholesalePrice,
        string? Reason = null);

    public sealed record MedicineListDto(
        Guid Id,
        string SKU,
        string ArabicName,
        string EnglishName,
        string? GenericName,
        string? PrimaryBarcode,
        decimal SellingPrice,
        decimal PurchasePrice,
        bool RequiresPrescription,
        bool IsActive);

    [HttpGet]
    [HasPermission(Permissions.MedicinesView)]
    public async Task<IActionResult> Search(
        [FromQuery] string? q = null,
        [FromQuery] Guid? categoryId = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _dbContext.Medicines.AsNoTracking().Where(m => m.TenantId == tenantId);

        if (categoryId.HasValue)
            query = query.Where(m => m.CategoryId == categoryId.Value);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(m =>
                m.EnglishName.Contains(term) ||
                m.ArabicName.Contains(term) ||
                m.SKU.Contains(term) ||
                (m.GenericName != null && m.GenericName.Contains(term)) ||
                (m.PrimaryBarcode != null && m.PrimaryBarcode == term));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(m => m.EnglishName)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new MedicineListDto(
                m.Id, m.SKU, m.ArabicName, m.EnglishName, m.GenericName,
                m.PrimaryBarcode, m.SellingPrice, m.PurchasePrice, m.RequiresPrescription, m.IsActive))
            .ToListAsync(ct);

        return Ok(new PagedResult<MedicineListDto>(items, total, pageNumber, pageSize));
    }

    [HttpGet("by-barcode/{barcode}")]
    [HasPermission(Permissions.MedicinesView)]
    public async Task<IActionResult> GetByBarcode(string barcode, [FromQuery] Guid? branchId = null, CancellationToken ct = default)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;
        var cleanBarcode = barcode.Trim();

        var match = await _dbContext.MedicineBarcodes
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.Barcode == cleanBarcode)
            .Select(b => new
            {
                b.MedicineId,
                b.UnitOfMeasureId,
                UnitCode = b.UnitOfMeasure.Code,
                UnitNameEn = b.UnitOfMeasure.NameEn,
                UnitNameAr = b.UnitOfMeasure.NameAr,
                b.Medicine.SKU,
                b.Medicine.ArabicName,
                b.Medicine.EnglishName,
                b.Medicine.RequiresPrescription,
                DefaultSellingPrice = b.Medicine.SellingPrice,
                DefaultPurchasePrice = b.Medicine.PurchasePrice
            })
            .FirstOrDefaultAsync(ct);

        if (match is null)
            return NotFound();

        var effectiveBranchId = branchId ?? _tenantContext.BranchId;
        var branchPrice = effectiveBranchId.HasValue
            ? await _dbContext.ProductPrices
                .AsNoTracking()
                .Where(p => p.TenantId == tenantId &&
                            p.MedicineId == match.MedicineId &&
                            p.UnitOfMeasureId == match.UnitOfMeasureId &&
                            p.BranchId == effectiveBranchId.Value &&
                            p.IsActive)
                .Select(p => new { p.SellingPrice, p.PurchasePrice })
                .FirstOrDefaultAsync(ct)
            : null;

        return Ok(new
        {
            match.MedicineId,
            match.UnitOfMeasureId,
            match.UnitCode,
            match.UnitNameEn,
            match.UnitNameAr,
            match.SKU,
            match.ArabicName,
            match.EnglishName,
            match.RequiresPrescription,
            SellingPrice = branchPrice?.SellingPrice ?? match.DefaultSellingPrice,
            PurchasePrice = branchPrice?.PurchasePrice ?? match.DefaultPurchasePrice
        });
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.MedicinesView)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var med = await _dbContext.Medicines
            .AsNoTracking()
            .Where(m => m.Id == id && m.TenantId == tenantId)
            .Select(m => new
            {
                m.Id,
                m.TenantId,
                m.SKU,
                m.ArabicName,
                m.EnglishName,
                m.GenericName,
                m.BrandName,
                m.ProductType,
                m.CategoryId,
                m.ManufacturerId,
                m.BaseUnitId,
                m.ActiveIngredient,
                m.Strength,
                m.DosageForm,
                m.PackageSize,
                m.PrimaryBarcode,
                m.PurchasePrice,
                m.SellingPrice,
                m.WholesalePrice,
                m.MinimumStock,
                m.ReorderLevel,
                m.RequiresPrescription,
                m.StorageInstructions,
                m.Description,
                m.IsActive,
                Barcodes = m.Barcodes.Select(b => new { b.Id, b.Barcode, b.UnitOfMeasureId, b.IsPrimary }),
                UnitConversions = m.UnitConversions.Select(c => new { c.Id, c.FromUnitId, c.ToUnitId, c.ConversionFactor }),
                Prices = m.Prices.Select(p => new { p.Id, p.BranchId, p.UnitOfMeasureId, p.PurchasePrice, p.SellingPrice, p.WholesalePrice, p.EffectiveFromUtc })
            })
            .FirstOrDefaultAsync(ct);

        return med is null ? NotFound() : Ok(med);
    }

    [HttpPost]
    [HasPermission(Permissions.MedicinesCreate)]
    public async Task<IActionResult> Create([FromBody] CreateMedicineRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;
        var sku = request.SKU.Trim().ToUpperInvariant();

        if (await _dbContext.Medicines.AnyAsync(m => m.TenantId == tenantId && m.SKU == sku, ct))
            return Conflict(new { message = $"SKU '{sku}' already exists." });

        var categoryExists = await _dbContext.MedicineCategories.AnyAsync(c => c.Id == request.CategoryId && c.TenantId == tenantId, ct);
        if (!categoryExists)
            return BadRequest(new { message = "Invalid CategoryId for current tenant." });

        var unitExists = await _dbContext.UnitsOfMeasure.AnyAsync(u => u.Id == request.BaseUnitId && u.TenantId == tenantId, ct);
        if (!unitExists)
            return BadRequest(new { message = "Invalid BaseUnitId for current tenant." });

        var medicine = new Medicine(
            tenantId,
            sku,
            request.ArabicName,
            request.EnglishName,
            request.CategoryId,
            request.BaseUnitId,
            request.PurchasePrice,
            request.SellingPrice,
            request.ProductType);

        medicine.UpdateDetails(
            request.ArabicName,
            request.EnglishName,
            request.GenericName,
            request.BrandName,
            request.CategoryId,
            request.ManufacturerId,
            request.ActiveIngredient,
            request.Strength,
            request.DosageForm,
            request.PackageSize,
            request.MinimumStock,
            request.ReorderLevel,
            request.RequiresPrescription,
            request.StorageInstructions,
            request.Description,
            request.ProductType,
            true);

        medicine.UpdateDefaultPrices(request.PurchasePrice, request.SellingPrice, request.WholesalePrice);

        _dbContext.Medicines.Add(medicine);

        if (!string.IsNullOrWhiteSpace(request.PrimaryBarcode))
        {
            var barcode = request.PrimaryBarcode.Trim();
            if (await _dbContext.MedicineBarcodes.AnyAsync(b => b.TenantId == tenantId && b.Barcode == barcode, ct))
                return Conflict(new { message = $"Barcode '{barcode}' already exists." });

            medicine.SetPrimaryBarcode(barcode);
            _dbContext.MedicineBarcodes.Add(new MedicineBarcode(tenantId, medicine.Id, request.BaseUnitId, barcode, isPrimary: true));
        }

        _dbContext.ProductPrices.Add(new ProductPrice(
            tenantId,
            medicine.Id,
            null,
            request.BaseUnitId,
            request.PurchasePrice,
            request.SellingPrice,
            request.WholesalePrice));

        _dbContext.ProductPriceHistories.Add(new ProductPriceHistory(
            tenantId,
            medicine.Id,
            null,
            request.BaseUnitId,
            0,
            request.SellingPrice,
            0,
            request.PurchasePrice,
            _currentUserService.UserId,
            "Initial catalog price"));

        await _dbContext.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = medicine.Id }, new
        {
            medicine.Id,
            medicine.SKU,
            medicine.ArabicName,
            medicine.EnglishName,
            medicine.PrimaryBarcode,
            medicine.SellingPrice
        });
    }

    [HttpPost("{id:guid}/barcodes")]
    [HasPermission(Permissions.MedicinesUpdate)]
    public async Task<IActionResult> AddBarcode(Guid id, [FromBody] AddBarcodeRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var med = await _dbContext.Medicines.FirstOrDefaultAsync(m => m.Id == id && m.TenantId == tenantId, ct);
        if (med is null) return NotFound();

        var barcode = request.Barcode.Trim();
        if (await _dbContext.MedicineBarcodes.AnyAsync(b => b.TenantId == tenantId && b.Barcode == barcode, ct))
            return Conflict(new { message = $"Barcode '{barcode}' already exists." });

        var entity = new MedicineBarcode(tenantId, med.Id, request.UnitOfMeasureId, barcode, request.IsPrimary);
        if (request.IsPrimary)
            med.SetPrimaryBarcode(barcode);

        _dbContext.MedicineBarcodes.Add(entity);
        await _dbContext.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = med.Id }, new { entity.Id, entity.Barcode, entity.UnitOfMeasureId, entity.IsPrimary });
    }

    [HttpPost("{id:guid}/unit-conversions")]
    [HasPermission(Permissions.MedicinesUpdate)]
    public async Task<IActionResult> AddUnitConversion(Guid id, [FromBody] AddUnitConversionRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var medExists = await _dbContext.Medicines.AnyAsync(m => m.Id == id && m.TenantId == tenantId, ct);
        if (!medExists) return NotFound();

        var conversion = new MedicineUnitConversion(tenantId, id, request.FromUnitId, request.ToUnitId, request.ConversionFactor);
        _dbContext.MedicineUnitConversions.Add(conversion);
        await _dbContext.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id }, new { conversion.Id, conversion.FromUnitId, conversion.ToUnitId, conversion.ConversionFactor });
    }

    [HttpPut("{id:guid}/prices")]
    [HasPermission(Permissions.MedicinesUpdate)]
    public async Task<IActionResult> UpsertPrice(Guid id, [FromBody] UpsertPriceRequest request, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var med = await _dbContext.Medicines.FirstOrDefaultAsync(m => m.Id == id && m.TenantId == tenantId, ct);
        if (med is null) return NotFound();

        if (request.BranchId.HasValue)
        {
            var branchExists = await _dbContext.Branches.AnyAsync(b => b.Id == request.BranchId.Value && b.TenantId == tenantId, ct);
            if (!branchExists) return BadRequest(new { message = "Invalid BranchId for current tenant." });
        }

        var existing = await _dbContext.ProductPrices.FirstOrDefaultAsync(p =>
            p.TenantId == tenantId &&
            p.MedicineId == id &&
            p.BranchId == request.BranchId &&
            p.UnitOfMeasureId == request.UnitOfMeasureId, ct);

        decimal oldSelling = existing?.SellingPrice ?? 0;
        decimal oldPurchase = existing?.PurchasePrice ?? 0;

        if (existing is null)
        {
            existing = new ProductPrice(
                tenantId, id, request.BranchId, request.UnitOfMeasureId,
                request.PurchasePrice, request.SellingPrice, request.WholesalePrice);
            _dbContext.ProductPrices.Add(existing);
        }
        else
        {
            existing.UpdatePrice(request.PurchasePrice, request.SellingPrice, request.WholesalePrice);
        }

        if (!request.BranchId.HasValue && request.UnitOfMeasureId == med.BaseUnitId)
        {
            med.UpdateDefaultPrices(request.PurchasePrice, request.SellingPrice, request.WholesalePrice);
        }

        _dbContext.ProductPriceHistories.Add(new ProductPriceHistory(
            tenantId,
            id,
            request.BranchId,
            request.UnitOfMeasureId,
            oldSelling,
            request.SellingPrice,
            oldPurchase,
            request.PurchasePrice,
            _currentUserService.UserId,
            request.Reason));

        await _dbContext.SaveChangesAsync(ct);

        return Ok(new
        {
            existing.Id,
            existing.BranchId,
            existing.UnitOfMeasureId,
            existing.PurchasePrice,
            existing.SellingPrice,
            existing.WholesalePrice
        });
    }

    [HttpGet("{id:guid}/price-history")]
    [HasPermission(Permissions.MedicinesView)]
    public async Task<IActionResult> GetPriceHistory(Guid id, CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var history = await _dbContext.ProductPriceHistories
            .AsNoTracking()
            .Where(h => h.TenantId == tenantId && h.MedicineId == id)
            .OrderByDescending(h => h.ChangedAtUtc)
            .ToListAsync(ct);

        return Ok(history);
    }

    [HttpGet("export-csv")]
    [HasPermission(Permissions.MedicinesView)]
    public async Task<IActionResult> ExportCsv(CancellationToken ct)
    {
        if (!_tenantContext.HasTenant) return Forbid();
        var tenantId = _tenantContext.TenantId!.Value;

        var items = await _dbContext.Medicines
            .AsNoTracking()
            .Where(m => m.TenantId == tenantId)
            .OrderBy(m => m.SKU)
            .Select(m => new { m.SKU, m.EnglishName, m.ArabicName, m.PrimaryBarcode, m.PurchasePrice, m.SellingPrice })
            .ToListAsync(ct);

        var sb = new StringBuilder();
        sb.AppendLine("SKU,EnglishName,ArabicName,PrimaryBarcode,PurchasePrice,SellingPrice");
        foreach (var item in items)
        {
            sb.AppendLine($"\"{item.SKU}\",\"{item.EnglishName.Replace("\"", "\"\"")}\",\"{item.ArabicName.Replace("\"", "\"\"")}\",\"{item.PrimaryBarcode ?? ""}\",{item.PurchasePrice},{item.SellingPrice}");
        }

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "medicines.csv");
    }
}

