
using BeanScene.Data;
using BeanScene.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

public class ReservationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReservationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: RESERVATIONS
    public async Task<IActionResult> Index()
    {
        return View(await _context.Reservations.ToListAsync());
    }

    // GET: RESERVATIONS/MemberIndex

    [Authorize(Roles = "Member")]
    public async Task<IActionResult> MemberIndex()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier); // needs using System.Security.Claims;
        var reservations = await _context.Reservations
            .Include(r => r.Sitting).ThenInclude(s => s.SittingType)
            .Where(r => r.Member != null && r.Member.AspNetUserId == userId)
            .OrderByDescending(r => r.Sitting.SittingDate)
            .ThenByDescending(r => r.StartTime)
            .ToListAsync();
        return View(reservations);
    }

    // GET: RESERVATIONS/Details/5
    public async Task<IActionResult> Details(int? reservationid)
    {
        if (reservationid == null)
        {
            return NotFound();
        }

        var reservation = await _context.Reservations
            .FirstOrDefaultAsync(m => m.ReservationId == reservationid);
        if (reservation == null)
        {
            return NotFound();
        }

        return View(reservation);
    }

    // GET: RESERVATIONS/Create
    public IActionResult Create()
    {
        PopulateViewData();
        return View(new Reservation { Status = Reservation.ReservationStatus.Pending });
    }

    // POST: RESERVATIONS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("ReservationId,MemberNo,CapturedBy,SittingId,ClientFirstName,ClientLastName,ClientEmail,ClientPhoneNumber,StartTime,EndTime,Duration,GuestCount,Source,Notes")] Reservation reservation)
    {
        if (reservation.EndTime <= reservation.StartTime)
        {
            ModelState.AddModelError("EndTime", "End time must be after start time.");
        }
        else
        {
            reservation.Duration = (int)(reservation.EndTime - reservation.StartTime).TotalMinutes;
            reservation.Status = Reservation.ReservationStatus.Pending;

            ModelState.Clear();
            TryValidateModel(reservation);   // re-runs the data annotations
        }

        reservation.Status = Reservation.ReservationStatus.Pending;
            
        if (ModelState.IsValid)
        {
            _context.Add(reservation);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        PopulateViewData(reservation);
        return View(reservation);
    }

    // GET: RESERVATIONS/Edit/5
    public async Task<IActionResult> Edit(int? reservationid)
    {
        if (reservationid == null)
        {
            return NotFound();
        }

        var reservation = await _context.Reservations.FindAsync(reservationid);
        if (reservation == null)
        {
            return NotFound();
        }

        reservation.EndTime = reservation.StartTime.AddMinutes(reservation.Duration);
        PopulateViewData(reservation);
        return View(reservation);
    }

    // POST: RESERVATIONS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? reservationid, [Bind("ReservationId,MemberNo,CapturedBy,SittingId,ClientFirstName,ClientLastName,ClientEmail,ClientPhoneNumber,StartTime,EndTime,Duration,GuestCount,Source,Status,Notes")] Reservation reservation)
    {
        if (reservationid != reservation.ReservationId) return NotFound();

        if (reservation.EndTime <= reservation.StartTime)
            ModelState.AddModelError("EndTime", "End time must be after start time.");
        else
            reservation.Duration = (int)(reservation.EndTime - reservation.StartTime).TotalMinutes;

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(reservation);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ReservationExists(reservation.ReservationId)) return NotFound();
                else throw;
            }
            return RedirectToAction(nameof(Index));
        }
        PopulateViewData(reservation);
        return View(reservation);
    }

    // GET: RESERVATIONS/Delete/5
    public async Task<IActionResult> Delete(int? reservationid)
    {
        if (reservationid == null)
        {
            return NotFound();
        }

        var reservation = await _context.Reservations
            .FirstOrDefaultAsync(m => m.ReservationId == reservationid);
        if (reservation == null)
        {
            return NotFound();
        }

        return View(reservation);
    }

    // POST: RESERVATIONS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? reservationid)
    {
        var reservation = await _context.Reservations.FindAsync(reservationid);
        if (reservation != null)
        {
            _context.Reservations.Remove(reservation);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool ReservationExists(int? reservationid)
    {
        return _context.Reservations.Any(e => e.ReservationId == reservationid);
    }

private void PopulateViewData(TimeOnly? startTime, TimeOnly? endTime, int? sittingId)
{
    var sittings = _context.Sittings
        .Include(s => s.SittingType)
        .Where(s => !s.IsClosed || s.SittingId == sittingId) // hide closed sittings
        .OrderBy(s => s.SittingDate)
        .ThenBy(s => s.StartTime)
        .AsEnumerable()
        .Select(s => new
        {
            s.SittingId,
            Display = $"{s.SittingType.Name} - {s.SittingDate:dd/MM/yyyy} {s.StartTime:h:mm tt}-{s.EndTime:h:mm tt}"
        });

    ViewData["StartTimeList"] = new SelectList(BuildTimeList(), "Value", "Text", startTime?.ToString("HH:mm"));
    ViewData["EndTimeList"] = new SelectList(BuildTimeList(), "Value", "Text", endTime?.ToString("HH:mm"));
    ViewData["SittingList"] = new SelectList(sittings, "SittingId", "Display", sittingId);
}

    private void PopulateViewData(Reservation reservation)
    {
        PopulateViewData(reservation.StartTime, reservation.EndTime, reservation.SittingId);
    }

    private void PopulateViewData()
    {
        PopulateViewData(null, null, null);
    }

    // 30 minute slots
    private static List<SelectListItem> BuildTimeList()
    {
        var list = new List<SelectListItem>();
        for (var t = new TimeOnly(7, 0); t <= new TimeOnly(23, 0); t = t.AddMinutes(30))
            list.Add(new SelectListItem { Value = t.ToString("HH:mm"), Text = t.ToString("h:mm tt") });
        return list;
    }

}
