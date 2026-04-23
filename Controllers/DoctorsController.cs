using System.Security.Claims;
using HealthcareApp.Data;
using HealthcareApp.Models;
using HealthcareApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthcareApp.Controllers
{
    [Authorize]
    public class DoctorsController : Controller
    {
        private readonly ApplicationDbContext _db;

        public DoctorsController(ApplicationDbContext db) => _db = db;

        private int CurrentUserId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        // Public listing of doctors
        public async Task<IActionResult> Index()
        {
            var doctors = await _db.Doctors
                .Include(d => d.User)
                .Include(d => d.Schedules)
                .Where(d => d.IsAvailable)
                .ToListAsync();
            return View(doctors);
        }

        public async Task<IActionResult> Profile(int id)
        {
            var doctor = await _db.Doctors
                .Include(d => d.User)
                .Include(d => d.Schedules)
                .FirstOrDefaultAsync(d => d.Id == id);
            if (doctor == null) return NotFound();

            var vm = new DoctorProfileViewModel
            {
                DoctorId = doctor.Id,
                UserId = doctor.UserId,
                FullName = doctor.User.FullName,
                Email = doctor.User.Email,
                PhoneNumber = doctor.User.PhoneNumber,
                Specialization = doctor.Specialization,
                LicenseNumber = doctor.LicenseNumber,
                Biography = doctor.Biography,
                ConsultationDurationMinutes = doctor.ConsultationDurationMinutes,
                ConsultationFee = doctor.ConsultationFee,
                IsAvailable = doctor.IsAvailable,
                Schedules = doctor.Schedules.Select(s => new ScheduleViewModel
                {
                    Id = s.Id, DayOfWeek = s.DayOfWeek,
                    StartTime = s.StartTime, EndTime = s.EndTime,
                    SlotDurationMinutes = s.SlotDurationMinutes, IsActive = s.IsActive
                }).OrderBy(s => s.DayOfWeek).ToList()
            };
            return View(vm);
        }

        [HttpGet, Authorize(Roles = "Doctor")]
        public async Task<IActionResult> MyProfile()
        {
            var doctor = await _db.Doctors
                .Include(d => d.User)
                .Include(d => d.Schedules)
                .FirstOrDefaultAsync(d => d.UserId == CurrentUserId);

            if (doctor == null) return RedirectToAction("Index", "Home");

            var vm = new DoctorProfileViewModel
            {
                DoctorId = doctor.Id,
                UserId = doctor.UserId,
                FullName = doctor.User.FullName,
                Email = doctor.User.Email,
                PhoneNumber = doctor.User.PhoneNumber,
                Specialization = doctor.Specialization,
                LicenseNumber = doctor.LicenseNumber,
                Biography = doctor.Biography,
                ConsultationDurationMinutes = doctor.ConsultationDurationMinutes,
                ConsultationFee = doctor.ConsultationFee,
                IsAvailable = doctor.IsAvailable,
                Schedules = doctor.Schedules.Select(s => new ScheduleViewModel
                {
                    Id = s.Id, DayOfWeek = s.DayOfWeek,
                    StartTime = s.StartTime, EndTime = s.EndTime,
                    SlotDurationMinutes = s.SlotDurationMinutes, IsActive = s.IsActive
                }).OrderBy(s => s.DayOfWeek).ToList()
            };
            return View("Profile", vm);
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Doctor")]
        public async Task<IActionResult> UpdateProfile(DoctorProfileViewModel vm)
        {
            var doctor = await _db.Doctors
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.UserId == CurrentUserId);
            if (doctor == null) return NotFound();

            doctor.Specialization = vm.Specialization;
            doctor.LicenseNumber = vm.LicenseNumber;
            doctor.Biography = vm.Biography;
            doctor.ConsultationDurationMinutes = vm.ConsultationDurationMinutes;
            doctor.ConsultationFee = vm.ConsultationFee;
            doctor.IsAvailable = vm.IsAvailable;
            doctor.User.PhoneNumber = vm.PhoneNumber;
            doctor.User.FullName = vm.FullName;

            await _db.SaveChangesAsync();
            TempData["Success"] = "Profile updated successfully.";
            return RedirectToAction("MyProfile");
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Doctor")]
        public async Task<IActionResult> AddSchedule(AddScheduleViewModel vm)
        {
            var doctor = await _db.Doctors.FirstOrDefaultAsync(d => d.UserId == CurrentUserId);
            if (doctor == null) return NotFound();

            // Check for duplicate
            var dup = await _db.DoctorSchedules.AnyAsync(s => s.DoctorId == doctor.Id
                && s.DayOfWeek == vm.DayOfWeek && s.IsActive);
            if (dup) { TempData["Error"] = "A schedule already exists for that day."; return RedirectToAction("MyProfile"); }

            if (vm.StartTime >= vm.EndTime)
            { TempData["Error"] = "Start time must be before end time."; return RedirectToAction("MyProfile"); }

            _db.DoctorSchedules.Add(new DoctorSchedule
            {
                DoctorId = doctor.Id,
                DayOfWeek = vm.DayOfWeek,
                StartTime = vm.StartTime,
                EndTime = vm.EndTime,
                SlotDurationMinutes = vm.SlotDurationMinutes,
                IsActive = true
            });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Schedule added.";
            return RedirectToAction("MyProfile");
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Doctor,Admin")]
        public async Task<IActionResult> RemoveSchedule(int scheduleId)
        {
            var schedule = await _db.DoctorSchedules.FindAsync(scheduleId);
            if (schedule != null)
            {
                _db.DoctorSchedules.Remove(schedule);
                await _db.SaveChangesAsync();
                TempData["Success"] = "Schedule removed.";
            }
            return RedirectToAction("MyProfile");
        }
    }
}
