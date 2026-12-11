using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryMvcApp.Data;
using InventoryMvcApp.Models;

namespace InventoryMvcApp.Controllers;

public class BorrowersController : Controller
{
    private readonly InventoryDbContext _context;
    public BorrowersController(InventoryDbContext context) => _context = context;

    public async Task<IActionResult> Index() => View(await _context.Borrowers.ToListAsync());

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var borrower = await _context.Borrowers
            .Include(b => b.BorrowRecords).ThenInclude(r => r.Equipment)
            .FirstOrDefaultAsync(b => b.Id == id);
        return borrower == null ? NotFound() : View(borrower);
    }

    public IActionResult Create() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,FullName,IdNumber")] Borrower borrower)
    {
        if (ModelState.IsValid)
        {
            _context.Add(borrower);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(borrower);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var borrower = await _context.Borrowers.FindAsync(id);
        return borrower == null ? NotFound() : View(borrower);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,FullName,IdNumber")] Borrower borrower)
    {
        if (id != borrower.Id) return NotFound();
        if (ModelState.IsValid)
        {
            _context.Update(borrower);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(borrower);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var borrower = await _context.Borrowers
            .Include(b => b.BorrowRecords)
            .FirstOrDefaultAsync(b => b.Id == id);
        return borrower == null ? NotFound() : View(borrower);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var borrower = await _context.Borrowers
            .Include(b => b.BorrowRecords)
            .FirstOrDefaultAsync(b => b.Id == id);
        if (borrower == null) return NotFound();

        if (borrower.BorrowRecords.Any())
        {
            ModelState.AddModelError(string.Empty,
                "Cannot delete this borrower because they have borrowing records. Delete those records first.");
            return View("Delete", borrower);
        }

        _context.Borrowers.Remove(borrower);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}