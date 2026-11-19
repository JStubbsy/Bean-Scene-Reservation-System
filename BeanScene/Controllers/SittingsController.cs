
using BeanScene.Data;
using BeanScene.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

[Authorize(Roles = "Manager")]
public class SittingsController : Controller
{
    private readonly ApplicationDbContext _context;

    public SittingsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: SITTINGS
    public async Task<IActionResult> Index(string? search, DateOnly? date, string? order)    
    {
        IQueryable<Sitting> sittings = _context.Sittings.Include(s => s.SittingType);
        
        // Search by siting type name
        if (!string.IsNullOrEmpty(search))
        {
            sittings = sittings.Where(s => s.SittingType!.Name.Contains(search));
        }

        // Only show sittings on or after the chosen date
        if (date != null)
        {
            sittings = sittings.Where(s => s.SittingDate >= date);
        }

        // Sort by date, then start time
        sittings = order == "date_desc" 
            ? sittings.OrderByDescending(s => s.SittingDate).ThenByDescending(s => s.StartTime)
            : sittings.OrderBy(s => s.SittingDate).ThenBy(s => s.StartTime);

        // Remember sort choice
        ViewData["SortOrder"] = order;
        
        return View(await sittings.ToListAsync());
    }

    // GET: SITTINGS/Details/5
    public async Task<IActionResult> Details(int? sittingid)
    {
        if (sittingid == null)
        {
            return NotFound();
        }

        // Finds sitting via sittingid
        var sitting = await _context.Sittings
            .Include(s => s.SittingType) // Load sitting type
            .Include(s => s.ScheduledByStaff) // Load staff member
                .ThenInclude(st => st.AspNetUser) // Loads staff member account to get their name
            .FirstOrDefaultAsync(m => m.SittingId == sittingid);

        if (sitting == null)
        {
            return NotFound();
        }

        return View(sitting);
    }

    // GET: SITTINGS/Create
    public async Task<IActionResult> Create()
    {
        await LoadDropdownsAsync();
        return View();
    }

    // POST: SITTINGS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("ScheduledBy,SittingTypeId,SittingDate,StartTime,EndTime,Capacity,IsClosed")] Sitting sitting)
    {
        // Validation: Check if the sitting type exists in the database
        if (!await _context.SittingTypes.AnyAsync(t => t.SittingTypeId == sitting.SittingTypeId))
            ModelState.AddModelError("SittingTypeId", "Sitting type doesn't exist.");

        // Validation: Checks if staff member who scheduled the sitting is in the database
        if (!await _context.Staff.AnyAsync(s => s.StaffId == sitting.ScheduledBy))
            ModelState.AddModelError("ScheduledBy", "Staff member doesn't exist.");

        // The form only sends IDs, not the full related objects, so ignore these
        // to stop them causing "required" validation errors
        ModelState.Remove("SittingType");
        ModelState.Remove("ScheduledByStaff");   

        if (ModelState.IsValid)
        {
            _context.Add(sitting);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        await LoadDropdownsAsync();
        return View(sitting);
    }

    // GET: SITTINGS/Edit/5
    public async Task<IActionResult> Edit(int? sittingid)
    {
        if (sittingid == null)
        {
            return NotFound();
        }

        var sitting = await _context.Sittings.FindAsync(sittingid);

        if (sitting == null)
        {
            return NotFound();
        }
        await LoadDropdownsAsync();
        return View(sitting);
    }

    // POST: SITTINGS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? sittingid, [Bind("SittingId,ScheduledBy,SittingTypeId,SittingDate,StartTime,EndTime,Capacity,IsClosed,SittingType,ScheduledByStaff")] Sitting sitting)
    {
        if (sittingid != sitting.SittingId)
        {
            return NotFound();
        }

        ModelState.Remove("SittingType");
        ModelState.Remove("ScheduledByStaff");

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(sitting);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!SittingExists(sitting.SittingId))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }
        await LoadDropdownsAsync();
        return View(sitting);
    }

    // GET: SITTINGS/Delete/5
    public async Task<IActionResult> Delete(int? sittingid)
    {
        if (sittingid == null)
        {
            return NotFound();
        }

        // Finds sitting via sittingid
        // Example of eager loading
        var sitting = await _context.Sittings
            .Include(s => s.SittingType) // Load sitting type
            .Include(s => s.ScheduledByStaff) // Load staff member
                .ThenInclude(st => st.AspNetUser) // Loads staff member account to get their name
            .FirstOrDefaultAsync(m => m.SittingId == sittingid);

        if (sitting == null)
        {
            return NotFound();
        }

        return View(sitting);
    }

    // POST: SITTINGS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int sittingid)
    {
        var sitting = await _context.Sittings.FindAsync(sittingid);
        if (sitting == null) return RedirectToAction(nameof(Index));

        try
        {
            _context.Sittings.Remove(sitting);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "This sitting was already changed or deleted.";
        }
        return RedirectToAction(nameof(Index));
    }

    private bool SittingExists(int? sittingid)
    {
        return _context.Sittings.Any(e => e.SittingId == sittingid);
    }

    private async Task LoadDropdownsAsync()
    {
        // Dropdown of sitting types (e.g. breakfast, lunch, dinner)
        ViewData["SittingTypeList"] = new SelectList(_context.SittingTypes, "SittingTypeId", "Name");

        // Get each staff member's ID and their full name from their account
        var managers = await _context.Staff
            .Include(s => s.AspNetUser)
            .Select(s => new { s.StaffId, FullName = s.AspNetUser.FirstName + " " + s.AspNetUser.LastName })
            .ToListAsync();

        // Dropdown of staff names the user can pick from. Mainly focusing on manager
        ViewData["StaffList"] = new SelectList(managers, "StaffId", "FullName");
    }
}
