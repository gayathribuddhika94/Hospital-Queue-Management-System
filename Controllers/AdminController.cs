using HealthcareApp.Data;
using HealthcareApp.Models;
using HealthcareApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthcareApp.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _db;

        public AdminController(ApplicationDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;

            var vm = new AdminDashboardViewModel
            {
                TotalPatients = await _db.Users.CountAsync(u => u.Role == "Patient" && u.IsActive),
                TotalDoctors = await _db.Users.CountAsync(u => u.Role == "Doctor" && u.IsActive),
                TodayAppointments = await _db.Appointments.CountAsync(a => a.AppointmentDateTime.Date == today),
                PendingAppointments = await _db.Appointments.CountAsync(a => a.Status == "Scheduled" || a.Status == "Confirmed"),
                CompletedToday = await _db.Appointments.CountAsync(a => a.AppointmentDateTime.Date == today && a.Status == "Completed"),
                TotalAppointmentsAllTime = await _db.Appointments.CountAsync(),

                RecentAppointments = await _db.Appointments
                    .Include(a => a.Patient)
                    .Include(a => a.Doctor).ThenInclude(d => d.User)
                    .OrderByDescending(a => a.CreatedAt)
                    .Take(10)
                    .Select(a => new AppointmentListViewModel
                    {
                        Id = a.Id, PatientName = a.Patient.FullName,
                        DoctorName = "Dr. " + a.Doctor.User.FullName,
                        Specialization = a.Doctor.Specialization,
                        AppointmentDateTime = a.AppointmentDateTime,
                        Status = a.Status, QueueNumber = a.QueueNumber
                    }).ToListAsync(),

                DoctorStats = await _db.Doctors
                    .Include(d => d.User)
                    .Include(d => d.Appointments)
                    .Select(d => new DoctorStatViewModel
                    {
                        DoctorName = "Dr. " + d.User.FullName,
                        Specialization = d.Specialization,
                        TodayAppointments = d.Appointments.Count(a => a.AppointmentDateTime.Date == today),
                        TotalAppointments = d.Appointments.Count(),
                        IsAvailable = d.IsAvailable
                    }).ToListAsync()
            };

            return View(vm);
        }

        public async Task<IActionResult> Users(string? role, string? search)
        {
            var query = _db.Users.AsQueryable();
            if (!string.IsNullOrWhiteSpace(role)) query = query.Where(u => u.Role == role);
            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(u => u.FullName.Contains(search) || u.Email.Contains(search));

            var users = await query
                .Select(u => new UserManagementViewModel
                {
                    Id = u.Id, FullName = u.FullName, Email = u.Email,
                    Role = u.Role, PhoneNumber = u.PhoneNumber,
                    IsActive = u.IsActive, CreatedAt = u.CreatedAt,
                    AppointmentCount = u.PatientAppointments.Count()
                }).OrderByDescending(u => u.CreatedAt).ToListAsync();

            ViewBag.RoleFilter = role;
            ViewBag.SearchFilter = search;
            return View(users);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUserStatus(int id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user != null)
            {
                user.IsActive = !user.IsActive;
                await _db.SaveChangesAsync();
                TempData["Success"] = $"User {(user.IsActive ? "activated" : "deactivated")}.";
            }
            return RedirectToAction("Users");
        }

        [HttpGet]
        public IActionResult CreateDoctor() => View(new CreateDoctorViewModel());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDoctor(CreateDoctorViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var exists = await _db.Users.AnyAsync(u => u.Email == vm.Email);
            if (exists) { ModelState.AddModelError("Email", "Email already registered."); return View(vm); }

            var user = new ApplicationUser
            {
                FullName = vm.FullName, Email = vm.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(vm.Password),
                PhoneNumber = vm.PhoneNumber, DateOfBirth = vm.DateOfBirth,
                Gender = vm.Gender, Role = "Doctor", CreatedAt = DateTime.UtcNow
            };
            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            _db.Doctors.Add(new Doctor
            {
                UserId = user.Id, Specialization = vm.Specialization,
                LicenseNumber = vm.LicenseNumber, Biography = vm.Biography,
                ConsultationDurationMinutes = vm.ConsultationDurationMinutes,
                ConsultationFee = vm.ConsultationFee, IsAvailable = true
            });
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Doctor {vm.FullName} created successfully.";
            return RedirectToAction("Users");
        }

        public async Task<IActionResult> Appointments(string? status, DateTime? date)
        {
            var query = _db.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor).ThenInclude(d => d.User)
                .Include(a => a.QueueEntry)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status)) query = query.Where(a => a.Status == status);
            if (date.HasValue) query = query.Where(a => a.AppointmentDateTime.Date == date.Value.Date);

            var list = await query.OrderByDescending(a => a.AppointmentDateTime)
                .Select(a => new AppointmentListViewModel
                {
                    Id = a.Id, PatientName = a.Patient.FullName,
                    DoctorName = "Dr. " + a.Doctor.User.FullName,
                    Specialization = a.Doctor.Specialization,
                    AppointmentDateTime = a.AppointmentDateTime,
                    Status = a.Status, QueueNumber = a.QueueNumber,
                    Reason = a.Reason,
                    QueueStatus = a.QueueEntry != null ? a.QueueEntry.Status : null
                }).ToListAsync();

            ViewBag.StatusFilter = status;
            ViewBag.DateFilter = date?.ToString("yyyy-MM-dd");
            return View(list);
        }
    }
}
