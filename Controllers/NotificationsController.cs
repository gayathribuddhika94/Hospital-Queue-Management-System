using System.Security.Claims;
using HealthcareApp.Data;
using HealthcareApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthcareApp.Controllers
{
    [Authorize]
    public class NotificationsController : Controller
    {
        private readonly ApplicationDbContext _db;
        public NotificationsController(ApplicationDbContext db) => _db = db;

        private int CurrentUserId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        public async Task<IActionResult> Index()
        {
            var notifications = await _db.Notifications
                .Where(n => n.UserId == CurrentUserId)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();
            return View(notifications);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkRead(int id)
        {
            var n = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == CurrentUserId);
            if (n != null) { n.IsRead = true; await _db.SaveChangesAsync(); }
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllRead()
        {
            var unread = await _db.Notifications.Where(n => n.UserId == CurrentUserId && !n.IsRead).ToListAsync();
            unread.ForEach(n => n.IsRead = true);
            await _db.SaveChangesAsync();
            TempData["Success"] = "All notifications marked as read.";
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var n = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == CurrentUserId);
            if (n != null) { _db.Notifications.Remove(n); await _db.SaveChangesAsync(); }
            return RedirectToAction("Index");
        }

        // AJAX - unread count for navbar badge
        [HttpGet]
        public async Task<IActionResult> UnreadCount()
        {
            var count = await _db.Notifications.CountAsync(n => n.UserId == CurrentUserId && !n.IsRead);
            return Json(new { count });
        }
    }

    // ── Notification Service (static helper used by other controllers) ────────
    public static class NotificationService
    {
        public static async Task SendAsync(ApplicationDbContext db, int userId, string title, string message, string type = "Info")
        {
            db.Notifications.Add(new Notification
            {
                UserId    = userId,
                Title     = title,
                Message   = message,
                Type      = type,
                IsRead    = false,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }
    }
}
