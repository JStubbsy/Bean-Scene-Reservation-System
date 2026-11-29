using BeanScene.Data;
using BeanScene.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Resources;
using System.Security.Claims;

public class ReservationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReservationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: RESERVATIONS
    public async Task<IActionResult> Index(string? search)
    {
        IQueryable<Reservation> reservations = _context.Reservations
            .Include(r => r.Sitting)
            .ThenInclude(r => r.SittingType);


        // Search by client surname, email, phone no. and reservation status
        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchItem = search.Trim();

            // Find every status enum that contains the status text (Pending, Confirmed, Seated, Completed, or Cancelled).
            var statuses = Enum.GetValues<Reservation.ReservationStatus>()
                .Where(s => s.ToString().Contains(searchItem, StringComparison.OrdinalIgnoreCase))
                .ToList();

            reservations = reservations.Where(r =>
                r.ClientLastName.Contains(searchItem) ||
                r.ClientEmail.Contains(searchItem) ||
                r.ClientPhoneNumber.Contains(searchItem) ||
                statuses.Contains(r.Status));
        }

        // Keep search so the view can show it  
        ViewData["Search"] = search;

        return View(await reservations.ToListAsync());
    }

    // GET: RESERVATIONS/Pending14Days
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> Pending14Days()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var lastDay = today.AddDays(13); // Today + another 13 days
        var now = TimeOnly.FromDateTime(DateTime.Now);

        var data = _context.Reservations
                   .Include(r => r.Sitting)
                   .ThenInclude(s => s.SittingType)
                   .Where(r =>
                       // Status must be Pending
                       r.Status == Reservation.ReservationStatus.Pending
                       && (
                           // Tomorrow up to 13 days after today
                           (r.Sitting.SittingDate > today && r.Sitting.SittingDate <= lastDay)
                           ||
                           // Today, but only reservations that haven't started yet
                           (r.Sitting.SittingDate == today && r.StartTime >= now)
                       )
                   )
                   .OrderBy(r => r.Sitting.SittingDate)
                   .ThenBy(r => r.StartTime);

        var reservations = await data.ToListAsync();

        // EndTime isn't stored in the databse [NotMapped], so work it out from Duration
        foreach (var reservation in reservations)
        {
            reservation.EndTime = reservation.StartTime.AddMinutes(reservation.Duration);
        }

        // Load Pending14Days "report" view
        return View(await data.ToListAsync());
    }

    // GET: RESERVATIONS/SourceReport
    [Authorize(Roles = "Manager")]
    public async Task<IActionResult> SourceReport(DateOnly? from, DateOnly? to)
    {
        IQueryable<Reservation> query = _context.Reservations
            .Where(r => r.Status != Reservation.ReservationStatus.Cancelled); // Leave out cancelled ones

        // Date filter, based on the sitting's date
        if (from.HasValue) query = query.Where(r => r.Sitting.SittingDate >= from.Value);
        if (to.HasValue) query = query.Where(r => r.Sitting.SittingDate <= to.Value);

        // GroupBy runs in SQL: one result per Source, with a count and a guest total
        var grouped = await query
            .GroupBy(r => r.Source)
            .Select(g => new
            {
                Source = g.Key,
                ReservationCount = g.Count(),
                GuestCount = g.Sum(r => r.GuestCount)
            })
            .ToListAsync();

        var total = grouped.Sum(g => g.ReservationCount);

        // Start from every enum value
        var rows = Enum.GetValues<Reservation.ReservationSource>()
            .Select(source =>
            {
                var match = grouped.FirstOrDefault(g => g.Source == source);
                var count = match?.ReservationCount ?? 0;
                return new SourceReport
                {
                    Source = source,
                    ReservationCount = count,
                    GuestCount = match?.GuestCount ?? 0,
                    Percentage = total == 0 ? 0 : Math.Round(count * 100.0 / total, 1)
                };
            })
            .OrderByDescending(r => r.ReservationCount)
            .ToList();

        // Keep the filter values so the view can show them again
        ViewData["From"] = from?.ToString("yyyy-MM-dd");
        ViewData["To"] = to?.ToString("yyyy-MM-dd");

        return View(rows);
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
    public async Task<IActionResult> Create()
    {

        var reservation = new Reservation { Status = Reservation.ReservationStatus.Pending };

        if (User.IsInRole("Staff") || User.IsInRole("Manager"))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            reservation.CapturedBy = await _context.Staff
                .Where(s => s.AspNetUserId == userId)
                .Select(s => (int?)s.StaffId)
                .FirstOrDefaultAsync();
        }

        PopulateViewData(reservation);
        return View(reservation);
    }

    // POST: RESERVATIONS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("ReservationId,MemberNo,CapturedBy,SittingId,ClientFirstName,ClientLastName,ClientEmail,ClientPhoneNumber,StartTime,EndTime,Duration,GuestCount,Source,Notes")] Reservation reservation)
    {
        var isStaff = User.IsInRole("Staff") || User.IsInRole("Manager");
        var isMember = !isStaff && User.IsInRole("Member");

        // Members book for themselves: link the reservation to their own member record
        if (isMember)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            reservation.MemberNo = await _context.Members
                .Where(m => m.AspNetUserId == userId)
                .Select(m => (int?)m.MemberNo)
                .FirstOrDefaultAsync();
            reservation.CapturedBy = null;
        }

        if (reservation.EndTime <= reservation.StartTime)
        {
            ModelState.AddModelError("EndTime", "A reservation's end time must be after its start time.");
        }
        else
        {
            reservation.Duration = (int)(reservation.EndTime - reservation.StartTime).TotalMinutes;
            reservation.Status = Reservation.ReservationStatus.Pending;

            ModelState.Clear();
            TryValidateModel(reservation);   // re-runs the data annotations
        }

        reservation.Status = Reservation.ReservationStatus.Pending;

        await ValidateSittingIsOpenAsync(reservation);

        if (ModelState.IsValid)
        {
            _context.Add(reservation);
            await _context.SaveChangesAsync();

            if (isStaff) return RedirectToAction(nameof(Index));
            if (isMember) return RedirectToAction(nameof(MemberIndex));
            return RedirectToAction("Index", "Home");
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
        if (reservationid != reservation.ReservationId)
        {
            return NotFound();
        }

        if (reservation.EndTime <= reservation.StartTime)
        {
            ModelState.AddModelError("EndTime", "A reservation's end time must be after its start time.");
        }

        else
        {
            reservation.Duration = (int)(reservation.EndTime - reservation.StartTime).TotalMinutes;
        }

        var originalSittingId = await _context.Reservations
          .AsNoTracking()
          .Where(r => r.ReservationId == reservation.ReservationId)
          .Select(r => (int?)r.SittingId)
          .FirstOrDefaultAsync();

        await ValidateSittingIsOpenAsync(reservation, originalSittingId);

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

    // POST: RESERVATIONS/AssignTable
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignTable(int reservationId, string[] tableIds)
    {
        var reservation = await _context.Reservations
            .Include(r => r.DiningTables)
            .FirstOrDefaultAsync(r => r.ReservationId == reservationId);
        if (reservation == null) return NotFound();

        var tables = await _context.DiningTables
            .Where(t => tableIds.Contains(t.TableId))
            .ToListAsync();

        foreach (var table in tables)
        {
            if (!reservation.DiningTables.Any(t => t.TableId == table.TableId))
                reservation.DiningTables.Add(table);
        }

        await _context.SaveChangesAsync(); // Save changes
        return RedirectToAction(nameof(Edit), new { reservationid = reservationId }); // Refresh edit page
    }

    // POST: RESERVATIONS/UnassignTable
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UnassignTable(int reservationId, string[] tableIds)
    {
        var reservation = await _context.Reservations
            .Include(r => r.DiningTables)
            .FirstOrDefaultAsync(r => r.ReservationId == reservationId);
        if (reservation == null) return NotFound();

        foreach (var table in reservation.DiningTables.Where(t => tableIds.Contains(t.TableId)).ToList())
            reservation.DiningTables.Remove(table);

        await _context.SaveChangesAsync(); // Save changes
        return RedirectToAction(nameof(Edit), new { reservationid = reservationId }); // Refresh edit page
    }

    // POST: RESERVATIONS/UpdateStatus
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int reservationid, string status, string? returnUrl)
    {
        var reservation = await _context.Reservations.FindAsync(reservationid);
        if (reservation == null)
        {
            return NotFound("Reservation not found.");
        }

        if (!Enum.TryParse(status, out Reservation.ReservationStatus statusEnum))
        { 
            return BadRequest("Invalid status."); 
        }

        reservation.Status = statusEnum;
        await _context.SaveChangesAsync();

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction(nameof(Details), new { reservationid });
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

    // TODO: Add sitting open/closed reservation validation
    private async Task ValidateSittingIsOpenAsync(Reservation reservation, int? originalSittingId = null)
    {
        if (originalSittingId != null && reservation.SittingId == originalSittingId)
            return;

        var sitting = await _context.Sittings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SittingId == reservation.SittingId);

        if (sitting == null)
        { 
            ModelState.AddModelError("SittingId", "Please select a valid sitting."); 
        }
        else if (sitting.IsClosed)
        { 
            ModelState.AddModelError("SittingId", "This sitting is closed for reservations. Please choose another.");
        }
    }

    private void PopulateViewData(TimeOnly? startTime, TimeOnly? endTime, int? sittingId, int? memberNo, int? capturedBy)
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

        // Get list of members
        var members = _context.Members
            .AsNoTracking()  // read-only, skip change tracking
            .OrderBy(m => m.AspNetUser!.LastName)
            .ThenBy(m => m.AspNetUser!.FirstName)
            .Select(m => new
            {
                m.MemberNo,
                Display = m.AspNetUser!.FirstName + " " + m.AspNetUser.LastName + " (" + m.AspNetUser.Email + ")"
            })
            .ToList();

        // Get list of staff + manager
        var staff = _context.Staff
            .AsNoTracking()
            .OrderBy(s => s.AspNetUser!.LastName)
            .ThenBy(s => s.AspNetUser!.FirstName)
            .Select(s => new
            {
                s.StaffId,
                IsManager = _context.UserRoles.Any(ur => ur.UserId == s.AspNetUserId
                    && _context.Roles.Any(r => r.Id == ur.RoleId && r.NormalizedName == "MANAGER")),
                Name = s.AspNetUser!.FirstName + " " + s.AspNetUser.LastName
            })
            .AsEnumerable()
            .Select(s => new
            {
                s.StaffId,
                Display = s.IsManager ? $"{s.Name} (Manager)" : s.Name
            })
            .ToList();


        ViewData["StartTimeList"] = new SelectList(BuildTimeList(), "Value", "Text", startTime?.ToString("HH:mm"));
        ViewData["EndTimeList"] = new SelectList(BuildTimeList(), "Value", "Text", endTime?.ToString("HH:mm"));
        ViewData["SittingList"] = new SelectList(sittings, "SittingId", "Display", sittingId);

        ViewData["MemberList"] = new SelectList(members, "MemberNo", "Display", memberNo);
        ViewData["StaffList"] = new SelectList(staff, "StaffId", "Display", capturedBy);
    }

    // Fills the "Available" and "Assigned" table lists on the Edit page
    private void PopulateTableLists(Reservation reservation)
    {
        // Every table with its area name, sorted
        var allTables = _context.DiningTables
            .AsNoTracking()
            .OrderBy(t => t.AreaId)
            .ThenBy(t => t.TableId.Length)
            .ThenBy(t => t.TableId)
            .Select(t => new { t.TableId, AreaName = t.Area.Name })
            .ToList();

        // Tables already assigned to this reservation
        var assignedIds = _context.Reservations
            .Where(r => r.ReservationId == reservation.ReservationId)
            .SelectMany(r => r.DiningTables.Select(t => t.TableId))
            .ToHashSet();

        // Tables taken by other active reservations in the same sitting whose times overlap
        var startTime = reservation.StartTime;
        var endTime = startTime.AddMinutes(reservation.Duration);

        var reservedTableIds = _context.Reservations
            .AsNoTracking()
            .Where(r => r.SittingId == reservation.SittingId
                     && r.ReservationId != reservation.ReservationId
                     && r.Status != Reservation.ReservationStatus.Cancelled
                     && r.Status != Reservation.ReservationStatus.Completed)
            .Select(r => new { r.StartTime, r.Duration, TableIds = r.DiningTables.Select(t => t.TableId).ToList() })
            .AsEnumerable()
            .Where(r => r.StartTime < endTime && startTime < r.StartTime.AddMinutes(r.Duration))
            .SelectMany(r => r.TableIds)
            .ToHashSet();

        var assigned = allTables.Where(t => assignedIds.Contains(t.TableId));
        var available = allTables.Where(t => !assignedIds.Contains(t.TableId) && !reservedTableIds.Contains(t.TableId));


        ViewData["AssignedTablesList"] = new SelectList(assigned, "TableId", "TableId", null, "AreaName");
        ViewData["UnassignedTablesList"] = new SelectList(available, "TableId", "TableId", null, "AreaName");
    }

    private void PopulateViewData(Reservation reservation)
    {
        PopulateViewData(reservation.StartTime, reservation.EndTime, reservation.SittingId, reservation.MemberNo, reservation.CapturedBy);
        PopulateTableLists(reservation);
    }

    private void PopulateViewData()
    {
        PopulateViewData(null, null, null,null, null);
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
