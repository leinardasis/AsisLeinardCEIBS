using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using InventoryMvcApp.Data;
using InventoryMvcApp.Models;

namespace InventoryMvcApp.Controllers;

public class EquipmentsController : Controller
{
    private readonly InventoryDbContext _context;
    public EquipmentsController(InventoryDbContext context) => _context = context;

    // Index with server-side search (ItemName / AssetTag) + Category filter
    public async Task<IActionResult> Index(string? searchString, int? categoryId)
    {
        var query = _context.Equipments
            .Include(e => e.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            query = query.Where(e =>
                e.ItemName.Contains(searchString) ||
                e.AssetTag.Contains(searchString));
        }

        if (categoryId.HasValue)
            query = query.Where(e => e.CategoryId == categoryId.Value);

        ViewBag.Categories = new SelectList(
            await _context.Categories.ToListAsync(), "Id", "Name", categoryId);
        ViewBag.CurrentSearch = searchString;
        ViewBag.CurrentCategory = categoryId;

        return View(await query.ToListAsync());
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var equipment = await _context.Equipments
            .Include(e => e.Category)
            .Include(e => e.BorrowRecords)
            .FirstOrDefaultAsync(e => e.Id == id);
        return equipment == null ? NotFound() : View(equipment);
    }

    public IActionResult Create()
    {
        ViewData["CategoryId"] = new SelectList(_context.Categories, "Id", "Name");
        return View(new Equipment { DateAcquired = DateTime.Today });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Id,AssetTag,ItemName,Brand,CategoryId,UnitCost,TotalQuantity,AvailableStock,DateAcquired,IsOperational")] Equipment equipment)
    {
        if (ModelState.IsValid)
        {
            _context.Add(equipment);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        ViewData["CategoryId"] = new SelectList(_context.Categories, "Id", "Name", equipment.CategoryId);
        return View(equipment);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var equipment = await _context.Equipments.FindAsync(id);
        if (equipment == null) return NotFound();
        ViewData["CategoryId"] = new SelectList(_context.Categories, "Id", "Name", equipment.CategoryId);
        return View(equipment);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,AssetTag,ItemName,Brand,CategoryId,UnitCost,TotalQuantity,AvailableStock,DateAcquired,IsOperational")] Equipment equipment)
    {
        if (id != equipment.Id) return NotFound();
        if (ModelState.IsValid)
        {
            _context.Update(equipment);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        ViewData["CategoryId"] = new SelectList(_context.Categories, "Id", "Name", equipment.CategoryId);
        return View(equipment);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var equipment = await _context.Equipments
            .Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.Id == id);
        return equipment == null ? NotFound() : View(equipment);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var equipment = await _context.Equipments
            .Include(e => e.Category)
            .Include(e => e.BorrowRecords)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (equipment == null) return NotFound();

        if (equipment.BorrowRecords.Any())
        {
            ModelState.AddModelError(string.Empty,
                "Cannot delete this equipment because it has borrowing records. Delete those records first.");
            return View("Delete", equipment);
        }

        _context.Equipments.Remove(equipment);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}