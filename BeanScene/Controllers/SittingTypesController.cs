using BeanScene.Data;
using BeanScene.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Authorize(Roles = "Manager")]
public class SittingTypesController : Controller
{
    private readonly ApplicationDbContext _context;

    public SittingTypesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: SITTINGTYPES
    public async Task<IActionResult> Index()    
    {
        return View(await _context.SittingTypes.ToListAsync());
    }

    // GET: SITTINGTYPES/Details/5
    public async Task<IActionResult> Details(int? sittingtypeid)
    {
        if (sittingtypeid == null)
        {
            return NotFound();
        }

        var sittingtype = await _context.SittingTypes
            .FirstOrDefaultAsync(m => m.SittingTypeId == sittingtypeid);
        if (sittingtype == null)
        {
            return NotFound();
        }

        return View(sittingtype);
    }

    // GET: SITTINGTYPES/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: SITTINGTYPES/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("SittingTypeId,Name,Sittings")] SittingType sittingtype)
    {
        if (ModelState.IsValid)
        {
            _context.Add(sittingtype);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(sittingtype);
    }

    // GET: SITTINGTYPES/Edit/5
    public async Task<IActionResult> Edit(int? sittingtypeid)
    {
        if (sittingtypeid == null)
        {
            return NotFound();
        }

        var sittingtype = await _context.SittingTypes.FindAsync(sittingtypeid);
        if (sittingtype == null)
        {
            return NotFound();
        }
        return View(sittingtype);
    }

    // POST: SITTINGTYPES/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? sittingtypeid, [Bind("SittingTypeId,Name,Sittings")] SittingType sittingtype)
    {
        if (sittingtypeid != sittingtype.SittingTypeId)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(sittingtype);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!SittingTypeExists(sittingtype.SittingTypeId))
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
        return View(sittingtype);
    }

    // GET: SITTINGTYPES/Delete/5
    public async Task<IActionResult> Delete(int? sittingtypeid)
    {
        if (sittingtypeid == null)
        {
            return NotFound();
        }

        var sittingtype = await _context.SittingTypes
            .FirstOrDefaultAsync(m => m.SittingTypeId == sittingtypeid);
        if (sittingtype == null)
        {
            return NotFound();
        }

        return View(sittingtype);
    }

    // POST: SITTINGTYPES/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? sittingtypeid)
    {
        var sittingtype = await _context.SittingTypes.FindAsync(sittingtypeid);
        if (sittingtype != null)
        {
            _context.SittingTypes.Remove(sittingtype);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool SittingTypeExists(int? sittingtypeid)
    {
        return _context.SittingTypes.Any(e => e.SittingTypeId == sittingtypeid);
    }
}
