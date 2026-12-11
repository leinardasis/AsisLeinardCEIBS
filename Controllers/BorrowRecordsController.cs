using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using InventoryMvcApp.Data;
using InventoryMvcApp.Models;

namespace InventoryMvcApp.Controllers;

public class BorrowRecordsController : Controller
{
    private readonly InventoryDbContext _context;
    public BorrowRecordsController(InventoryDbContext context) => _context = context;

    public async Task<IActionResult> Index()
    {
        var records = _context.BorrowRecords
            .Include(r => r.Borrower)
            .Include(r => r.Equipment);
        return View(await records.ToListAsync());
    }

    public IActionResult Create()
    {
        ViewData["BorrowerId"] = new SelectList(_context.Borrowers, "Id", "FullName");
        ViewData["EquipmentId"] = new SelectList(_context.Equipments, "Id", "ItemName");
        return View(new BorrowRecord { BorrowDate = DateTime.Today });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Id,BorrowerId,EquipmentId,Quantity,BorrowDate")] BorrowRecord borrowRecord)
    {
        var equipment = await _context.Equipments.FindAsync(borrowRecord.EquipmentId);

        if (equipment == null)
        {
            ModelState.AddModelError("EquipmentId", "Selected equipment was not found.");
        }
        else
        {
            if (!equipment.IsOperational)
                ModelState.AddModelError(string.Empty,
                    $"'{equipment.ItemName}' is currently under repair and cannot be borrowed.");

            if (equipment.AvailableStock < borrowRecord.Quantity)
                ModelState.AddModelError(string.Empty,
                    $"Insufficient stock for '{equipment.ItemName}'. Only {equipment.AvailableStock} unit(s) available.");
        }

        if (ModelState.IsValid && equipment != null)
        {
            equipment.AvailableStock -= borrowRecord.Quantity;
            borrowRecord.IsReturned = false;
            _context.BorrowRecords.Add(borrowRecord);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        ViewData["BorrowerId"] = new SelectList(_context.Borrowers, "Id", "FullName", borrowRecord.BorrowerId);
        ViewData["EquipmentId"] = new SelectList(_context.Equipments, "Id", "ItemName", borrowRecord.EquipmentId);
        return View(borrowRecord);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        var record = await _context.BorrowRecords
            .Include(r => r.Equipment)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (record == null) return NotFound();
        if (record.IsReturned) return RedirectToAction(nameof(Index));

        record.IsReturned = true;
        if (record.Equipment != null)
            record.Equipment.AvailableStock += record.Quantity;

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var record = await _context.BorrowRecords
            .Include(r => r.Borrower)
            .Include(r => r.Equipment)
            .FirstOrDefaultAsync(r => r.Id == id);
        return record == null ? NotFound() : View(record);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var record = await _context.BorrowRecords
            .Include(r => r.Equipment)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (record == null) return NotFound();

        if (!record.IsReturned && record.Equipment != null)
            record.Equipment.AvailableStock += record.Quantity;

        _context.BorrowRecords.Remove(record);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}