using System.Security.Claims;
using HealthcareApp.Data;
using HealthcareApp.Services;
using HealthcareApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthcareApp.Controllers
{
    [Authorize(Roles = "Doctor,Admin")]
    public class QueueController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IQueueService _queueService;

        public QueueController(ApplicationDbContext db, IQueueService queueService)
        {
            _db = db;
            _queueService = queueService;
        }

        private int CurrentUserId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        private string CurrentRole => User.FindFirst(ClaimTypes.Role)!.Value;

        public async Task<IActionResult> Index(int? doctorId, DateTime? date)
        {
            int resolvedDoctorId;
            if (CurrentRole == "Doctor")
            {
                var doctor = await _db.Doctors.FirstOrDefaultAsync(d => d.UserId == CurrentUserId);
                if (doctor == null) return RedirectToAction("Index", "Home");
                resolvedDoctorId = doctor.Id;
            }
            else
            {
                if (doctorId == null)
                {
                    var doctors = await _db.Doctors.Include(d => d.User).Where(d => d.IsAvailable).ToListAsync();
                    ViewBag.Doctors = doctors;
                    return View("SelectDoctor");
                }
                resolvedDoctorId = doctorId.Value;
            }

            var vm = await _queueService.GetQueueForDoctorAsync(resolvedDoctorId, date ?? DateTime.Today);
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Advance(int doctorId)
        {
            await _queueService.AdvanceQueueAsync(doctorId);
            TempData["Success"] = "Queue advanced to next patient.";
            return RedirectToAction("Index", new { doctorId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int queueEntryId, string status, int doctorId)
        {
            await _queueService.UpdateQueueEntryStatusAsync(queueEntryId, status);
            TempData["Success"] = $"Queue entry marked as {status}.";
            return RedirectToAction("Index", new { doctorId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToQueue(int appointmentId, int doctorId)
        {
            var pos = await _queueService.AddToQueueAsync(appointmentId);
            TempData["Success"] = pos > 0 ? $"Patient added to queue at position {pos}." : "Patient already in queue.";
            return RedirectToAction("Index", new { doctorId });
        }

        // Real-time AJAX polling endpoint
        [HttpGet]
        public async Task<IActionResult> LiveData(int doctorId)
        {
            var today = DateTime.Today;
            var entries = await _db.QueueEntries
                .Include(q => q.Appointment).ThenInclude(a => a.Patient)
                .Where(q => q.QueueDate.Date == today && q.Appointment.DoctorId == doctorId)
                .OrderBy(q => q.QueuePosition)
                .ToListAsync();

            // Smart wait time: use actual avg from today's completed sessions
            var completedDurations = entries
                .Where(q => q.Status == "Done" && q.StartedAt.HasValue && q.EndedAt.HasValue)
                .Select(q => (q.EndedAt!.Value - q.StartedAt!.Value).TotalMinutes)
                .ToList();

            double avgConsultMin = completedDurations.Any() ? completedDurations.Average() : 30;

            var inConsult = entries.FirstOrDefault(q => q.Status == "InConsultation");
            double elapsedMin    = inConsult?.StartedAt != null ? (DateTime.UtcNow - inConsult.StartedAt.Value).TotalMinutes : 0;
            double remainingMin  = Math.Max(0, avgConsultMin - elapsedMin);

            var waiting = entries.Where(q => q.Status == "Waiting").OrderBy(q => q.QueuePosition).ToList();
            for (int i = 0; i < waiting.Count; i++)
                waiting[i].EstimatedWaitMinutes = (int)Math.Round(remainingMin + (i * avgConsultMin));

            await _db.SaveChangesAsync();

            return Json(new
            {
                avgConsultMinutes = Math.Round(avgConsultMin, 1),
                waiting           = entries.Count(q => q.Status == "Waiting"),
                inConsultation    = entries.Count(q => q.Status == "InConsultation"),
                completed         = entries.Count(q => q.Status == "Done"),
                lastUpdated       = DateTime.Now.ToString("hh:mm:ss tt"),
                entries = entries.Select(q => new
                {
                    id              = q.Id,
                    q.QueuePosition,
                    patientName     = q.Appointment.Patient.FullName,
                    q.Status,
                    q.EstimatedWaitMinutes,
                    appointmentTime = q.Appointment.AppointmentDateTime.ToString("hh:mm tt"),
                    elapsedMinutes  = q.StartedAt.HasValue ? (int)(DateTime.UtcNow - q.StartedAt.Value).TotalMinutes : 0
                })
            });
        }
        // Patient-facing queue position view
        [HttpGet]
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> MyPosition(int appointmentId)
        {
            var appt = await _db.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor).ThenInclude(d => d.User)
                .Include(a => a.QueueEntry)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);

            if (appt == null) return NotFound();

            var entries = await _db.QueueEntries
                .Include(q => q.Appointment).ThenInclude(a => a.Patient)
                .Where(q => q.QueueDate.Date == DateTime.Today && q.Appointment.DoctorId == appt.DoctorId)
                .OrderBy(q => q.QueuePosition)
                .ToListAsync();

            var myEntry = entries.FirstOrDefault(q => q.AppointmentId == appointmentId);
            var waitingAhead = myEntry != null ? entries.Count(q => q.Status == "Waiting" && q.QueuePosition < myEntry.QueuePosition) : 0;

            var vm = new QueueViewModel
            {
                DoctorId       = appt.DoctorId,
                DoctorName     = "Dr. " + appt.Doctor.User.FullName,
                Specialization = appt.Doctor.Specialization,
                QueueDate      = DateTime.Today,
                Entries        = myEntry != null ? new List<QueueEntryViewModel>
                {
                    new QueueEntryViewModel
                    {
                        QueueEntryId         = myEntry.Id,
                        AppointmentId        = myEntry.AppointmentId,
                        QueuePosition        = myEntry.QueuePosition,
                        PatientName          = appt.Patient?.FullName ?? "",
                        Status               = myEntry.Status,
                        AppointmentTime      = appt.AppointmentDateTime.TimeOfDay,
                        EstimatedWaitMinutes = myEntry.EstimatedWaitMinutes,
                        Reason               = appt.Reason
                    }
                } : new List<QueueEntryViewModel>()
            };

            // Override TotalWaiting to show patients ahead
            ViewBag.PatientsAhead = waitingAhead;
            return View(vm);
        }
    }
}