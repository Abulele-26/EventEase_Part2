using System;
using System.Linq;
using System.Threading.Tasks;
using EventEase.Data;
using EventEase.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EventEase.Controllers
{
    public class BookingsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BookingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================
        // INDEX
        // =========================
        public async Task<IActionResult> Index()
        {
            var bookings = await _context.Bookings
                .Include(b => b.Event)
                .Include(b => b.Venue)
                .ToListAsync();

            return View(bookings);
        }

        // =========================
        // DETAILS
        // =========================
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var booking = await _context.Bookings
                .Include(b => b.Event)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.BookingID == id);

            if (booking == null) return NotFound();

            return View(booking);
        }

        // =========================
        // CREATE (GET)
        // =========================
        public IActionResult Create()
        {
            LoadDropdowns(null);
            return View();
        }

        // =========================
        // CREATE (POST) - FIXED DOUBLE BOOKING
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Booking booking)
        {
            LoadDropdowns(booking);

            if (!ModelState.IsValid)
                return View(booking);

            // safety check
            if (booking.EndDate <= booking.StartDate)
            {
                ModelState.AddModelError("", "End date must be after start date.");
                return View(booking);
            }

            // ✅ FIXED DOUBLE BOOKING LOGIC
            var existingBookings = await _context.Bookings
                .AsNoTracking()
                .Where(b => b.VenueID == booking.VenueID)
                .ToListAsync();

            bool isOverlapping = existingBookings.Any(b =>
                booking.StartDate < b.EndDate &&
                booking.EndDate > b.StartDate
            );

            if (isOverlapping)
            {
                ModelState.AddModelError("", "❌ This venue is already booked for the selected time.");
                return View(booking);
            }

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Booking created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =========================
        // EDIT (GET)
        // =========================
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var booking = await _context.Bookings.FindAsync(id);

            if (booking == null) return NotFound();

            LoadDropdowns(booking);

            return View(booking);
        }

        // =========================
        // EDIT (POST) 
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Booking booking)
        {
            if (id != booking.BookingID)
                return NotFound();

            LoadDropdowns(booking);

            if (!ModelState.IsValid)
                return View(booking);

            if (booking.EndDate <= booking.StartDate)
            {
                ModelState.AddModelError("", "End date must be after start date.");
                return View(booking);
            }

            var existingBookings = await _context.Bookings
                .AsNoTracking()
                .Where(b => b.VenueID == booking.VenueID && b.BookingID != booking.BookingID)
                .ToListAsync();

            bool isOverlapping = existingBookings.Any(b =>
                booking.StartDate < b.EndDate &&
                booking.EndDate > b.StartDate
            );

            if (isOverlapping)
            {
                ModelState.AddModelError("", "❌ This venue is already booked.");
                return View(booking);
            }

            _context.Update(booking);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // =========================
        // DELETE (GET)
        // =========================
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var booking = await _context.Bookings
                .Include(b => b.Event)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.BookingID == id);

            if (booking == null) return NotFound();

            return View(booking);
        }

        // =========================
        // DELETE (POST)
        // =========================
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);

            if (booking != null)
            {
                _context.Bookings.Remove(booking);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        // =========================
        // DROPDOWNS
        // =========================
        private void LoadDropdowns(Booking? booking)
        {
            ViewData["VenueID"] = new SelectList(
                _context.Venues,
                "VenueID",
                "Name",
                booking?.VenueID
            );

            ViewData["EventID"] = new SelectList(
                _context.Events,
                "EventID",
                "Name",
                booking?.EventID
            );
        }
    }
}