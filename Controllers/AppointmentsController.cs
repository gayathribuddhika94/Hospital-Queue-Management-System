using System.Security.Claims;
using HealthcareApp.Data;
using HealthcareApp.Services;
using HealthcareApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthcareApp.Controllers
{
    [Authorize]
    public class AppointmentsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IAppointmentService _apptService;

        public AppointmentsController(ApplicationDbContext db, IAppointmentService apptService)
        {
            _db = db;
            _apptService = apptService;
        }

        private int CurrentUserId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        private string CurrentRole => User.FindFirst(ClaimTypes.Role)!.Value;

        public async Task<IActionResult> Index()
        {
            var appointments = await _apptService.GetAppointmentsForUserAsync(CurrentUserId, CurrentRole);
            return View(appointments);
        }

        [HttpGet, Authorize(Roles = "Patient")]
        public async Task<IActionResult> Book()
        {
            var doctors = await _db.Doctors.Include(d => d.User).Where(d => d.IsAvailable)
                .Select(d => new DoctorSelectItem { Id = d.Id, FullName = "Dr. " + d.User.FullName,
                    Specialization = d.Specialization, ConsultationFee = d.ConsultationFee }).ToListAsync();

            return View(new BookAppointmentViewModel { AvailableDoctors = doctors, AppointmentDate = DateTime.Today.AddDays(1) });
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Patient")]
        public async Task<IActionResult> Book(BookAppointmentViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                vm.AvailableDoctors = await _db.Doctors.Include(d => d.User).Where(d => d.IsAvailable)
                    .Select(d => new DoctorSelectItem { Id = d.Id, FullName = "Dr. " + d.User.FullName,
                        Specialization = d.Specialization, ConsultationFee = d.ConsultationFee }).ToListAsync();
                return View(vm);
            }
            if (vm.AppointmentDate.Date < DateTime.Today)
            {
                ModelState.AddModelError("AppointmentDate", "Appointment date cannot be in the past.");
                vm.AvailableDoctors = await _db.Doctors.Include(d => d.User).Where(d => d.IsAvailable)
                    .Select(d => new DoctorSelectItem { Id = d.Id, FullName = "Dr. " + d.User.FullName,
                        Specialization = d.Specialization, ConsultationFee = d.ConsultationFee }).ToListAsync();
                return View(vm);
            }
            var booked = await _apptService.BookAppointmentAsync(CurrentUserId, vm);
            // Send booking confirmation notification
            var doctor = await _db.Doctors.Include(d => d.User).FirstOrDefaultAsync(d => d.Id == vm.DoctorId);
            if (doctor != null)
            {
                await HealthcareApp.Controllers.NotificationService.SendAsync(_db, CurrentUserId,
                    "Appointment Confirmed",
                    $"Your appointment with Dr. {doctor.User.FullName} on {vm.AppointmentDate:MMM dd, yyyy} at {vm.TimeSlot} has been booked. Queue number: {booked.QueueNumber}.",
                    "Appointment");
            }
            TempData["Success"] = "Appointment booked successfully!";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var appt = await _db.Appointments
                .Include(a => a.Patient).Include(a => a.Doctor).ThenInclude(d => d.User)
                .Include(a => a.QueueEntry).FirstOrDefaultAsync(a => a.Id == id);

            if (appt == null) return NotFound();
            if (CurrentRole == "Patient" && appt.PatientId != CurrentUserId) return Forbid();

            return View(new AppointmentDetailViewModel
            {
                Id = appt.Id, PatientName = appt.Patient.FullName,
                DoctorName = "Dr. " + appt.Doctor.User.FullName,
                Specialization = appt.Doctor.Specialization,
                AppointmentDateTime = appt.AppointmentDateTime,
                Status = appt.Status, QueueNumber = appt.QueueNumber,
                Reason = appt.Reason, Notes = appt.Notes,
                Prescription = appt.Prescription, CheckInTime = appt.CheckInTime,
                CompletedTime = appt.CompletedTime,
                QueueStatus = appt.QueueEntry?.Status,
                EstimatedWaitMinutes = appt.QueueEntry?.EstimatedWaitMinutes
            });
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Patient")]
        public async Task<IActionResult> Cancel(int id)
        {
            var result = await _apptService.CancelAppointmentAsync(id, CurrentUserId, CurrentRole);
            if (result)
            {
                await HealthcareApp.Controllers.NotificationService.SendAsync(_db, CurrentUserId,
                    "Appointment Cancelled",
                    "Your appointment has been successfully cancelled. You can book a new appointment anytime.",
                    "Cancelled");
            }
            TempData[result ? "Success" : "Error"] = result ? "Appointment cancelled." : "Unable to cancel appointment.";
            return RedirectToAction("Index");
        }

        // ── Reschedule ────────────────────────────────────────────────────
        [HttpGet, Authorize(Roles = "Patient,Admin")]
        public async Task<IActionResult> Reschedule(int id)
        {
            var appt = await _db.Appointments
                .Include(a => a.Patient).Include(a => a.Doctor).ThenInclude(d => d.User)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (appt == null) return NotFound();
            if (CurrentRole == "Patient" && appt.PatientId != CurrentUserId) return Forbid();

            if (appt.Status != "Scheduled" && appt.Status != "Confirmed")
            {
                TempData["Error"] = "Only scheduled or confirmed appointments can be rescheduled.";
                return RedirectToAction("Details", new { id });
            }

            return View(new RescheduleViewModel
            {
                AppointmentId   = appt.Id,
                PatientName     = appt.Patient.FullName,
                DoctorName      = "Dr. " + appt.Doctor.User.FullName,
                Specialization  = appt.Doctor.Specialization,
                CurrentDateTime = appt.AppointmentDateTime,
                CurrentReason   = appt.Reason,
                DoctorId        = appt.DoctorId,
                NewDate         = DateTime.Today.AddDays(1)
            });
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Patient,Admin")]
        public async Task<IActionResult> Reschedule(RescheduleViewModel vm)
        {
            var appt = await _db.Appointments.Include(a => a.QueueEntry)
                .FirstOrDefaultAsync(a => a.Id == vm.AppointmentId);

            if (appt == null) return NotFound();
            if (CurrentRole == "Patient" && appt.PatientId != CurrentUserId) return Forbid();

            if (!ModelState.IsValid)
            {
                vm.AvailableTimeSlots = await _apptService.GetAvailableTimeSlotsAsync(vm.DoctorId, vm.NewDate, vm.AppointmentId);
                return View(vm);
            }
            if (vm.NewDate.Date < DateTime.Today)
            {
                ModelState.AddModelError("NewDate", "New date cannot be in the past.");
                vm.AvailableTimeSlots = await _apptService.GetAvailableTimeSlotsAsync(vm.DoctorId, vm.NewDate, vm.AppointmentId);
                return View(vm);
            }

            var parts  = vm.NewTimeSlot.Split(':');
            var newDt  = vm.NewDate.Date.AddHours(int.Parse(parts[0])).AddMinutes(int.Parse(parts[1]));

            appt.AppointmentDateTime = newDt;
            appt.Status              = "Scheduled";
            appt.CheckInTime         = null;
            appt.CompletedTime       = null;

            var note = $"[Rescheduled on {DateTime.Now:MMM dd, yyyy}] {vm.RescheduleReason}";
            appt.Notes = string.IsNullOrEmpty(appt.Notes) ? note : appt.Notes + "\n" + note;

            if (appt.QueueEntry != null) _db.QueueEntries.Remove(appt.QueueEntry);

            var count = await _db.Appointments.CountAsync(a =>
                a.DoctorId == appt.DoctorId && a.AppointmentDateTime.Date == vm.NewDate.Date
                && a.Status != "Cancelled" && a.Id != appt.Id);
            appt.QueueNumber = count + 1;

            await _db.SaveChangesAsync();
            await HealthcareApp.Controllers.NotificationService.SendAsync(_db, appt.PatientId,
                "Appointment Rescheduled",
                $"Your appointment has been rescheduled to {newDt:MMM dd, yyyy} at {newDt:hh:mm tt}. New queue number: {appt.QueueNumber}.",
                "Appointment");
            TempData["Success"] = $"Rescheduled to {newDt:MMM dd, yyyy} at {newDt:hh:mm tt}.";
            return RedirectToAction("Details", new { id = appt.Id });
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Doctor,Admin")]
        public async Task<IActionResult> CheckIn(int id)
        {
            await _apptService.CheckInPatientAsync(id);
            TempData["Success"] = "Patient checked in and added to queue.";
            return RedirectToAction("Details", new { id });
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Doctor,Admin")]
        public async Task<IActionResult> UpdateAppointment(UpdateAppointmentViewModel vm)
        {
            var appt = await _db.Appointments.FindAsync(vm.Id);
            if (appt == null) return NotFound();
            appt.Status = vm.Status; appt.Notes = vm.Notes; appt.Prescription = vm.Prescription;
            if (vm.Status == "Completed") appt.CompletedTime = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Appointment updated.";
            return RedirectToAction("Details", new { id = vm.Id });
        }

        // AJAX time slots — excludeAppointmentId allows rescheduling to keep same slot
        [HttpGet]
        public async Task<IActionResult> GetTimeSlots(int doctorId, DateTime date, int excludeAppointmentId = 0)
        {
            var slots = await _apptService.GetAvailableTimeSlotsAsync(doctorId, date, excludeAppointmentId);
            return Json(slots);
        }
    }
}
