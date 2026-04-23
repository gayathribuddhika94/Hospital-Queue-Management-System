using HealthcareApp.Data;
using HealthcareApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthcareApp.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AnalyticsController : Controller
    {
        private readonly ApplicationDbContext _db;
        public AnalyticsController(ApplicationDbContext db) => _db = db;

        public async Task<IActionResult> Index(DateTime? from, DateTime? to)
        {
            var fromDate = from ?? DateTime.Today.AddDays(-30);
            var toDate   = (to ?? DateTime.Today).AddDays(1).AddSeconds(-1);

            var appointments = await _db.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor).ThenInclude(d => d.User)
                .Include(a => a.QueueEntry)
                .Where(a => a.AppointmentDateTime >= fromDate && a.AppointmentDateTime <= toDate)
                .ToListAsync();

            var avgWait = appointments
                .Where(a => a.QueueEntry?.StartedAt != null && a.CheckInTime != null)
                .Select(a => (a.QueueEntry!.StartedAt!.Value - a.CheckInTime!.Value).TotalMinutes)
                .DefaultIfEmpty(0).Average();

            var newPatients = await _db.Users.CountAsync(u =>
                u.Role == "Patient" && u.CreatedAt >= fromDate && u.CreatedAt <= toDate);

            var dailyStats = appointments
                .GroupBy(a => a.AppointmentDateTime.Date).OrderBy(g => g.Key)
                .Select(g => new DailyAppointmentStat
                {
                    Date = g.Key.ToString("MMM dd"), Total = g.Count(),
                    Completed = g.Count(a => a.Status == "Completed"),
                    Cancelled = g.Count(a => a.Status == "Cancelled")
                }).ToList();

            var doctorStats = appointments.GroupBy(a => a.DoctorId)
                .Select(g =>
                {
                    var first = g.First();
                    var dAvg  = g.Where(a => a.QueueEntry?.StartedAt != null && a.CheckInTime != null)
                        .Select(a => (a.QueueEntry!.StartedAt!.Value - a.CheckInTime!.Value).TotalMinutes)
                        .DefaultIfEmpty(0).Average();
                    return new DoctorPerformanceStat
                    {
                        DoctorName     = "Dr. " + first.Doctor.User.FullName,
                        Specialization = first.Doctor.Specialization,
                        Total          = g.Count(),
                        Completed      = g.Count(a => a.Status == "Completed"),
                        Cancelled      = g.Count(a => a.Status == "Cancelled"),
                        AvgWaitMinutes = Math.Round(dAvg, 1)
                    };
                }).OrderByDescending(d => d.Total).ToList();

            var statusBreakdown = appointments.GroupBy(a => a.Status)
                .Select(g => new StatusBreakdownStat
                {
                    Status = g.Key, Count = g.Count(),
                    Color = g.Key switch
                    {
                        "Completed"  => "#16a34a", "Cancelled" => "#6b7280",
                        "NoShow"     => "#dc2626",  "Scheduled" => "#2563eb",
                        "Confirmed"  => "#0891b2", "InProgress" => "#d97706",
                        _            => "#9ca3af"
                    }
                }).ToList();

            var hourlyDist = appointments.GroupBy(a => a.AppointmentDateTime.Hour)
                .OrderBy(g => g.Key)
                .Select(g => new HourlyDistributionStat { Hour = $"{g.Key:00}:00", Count = g.Count() }).ToList();

            var specStats = appointments.GroupBy(a => a.Doctor.Specialization)
                .Select(g => new SpecializationStat { Specialization = g.Key, Count = g.Count() })
                .OrderByDescending(s => s.Count).ToList();

            return View(new AnalyticsDashboardViewModel
            {
                FromDate              = fromDate,
                ToDate                = toDate.Date,
                TotalAppointments     = appointments.Count,
                CompletedAppointments = appointments.Count(a => a.Status == "Completed"),
                CancelledAppointments = appointments.Count(a => a.Status == "Cancelled"),
                NoShowAppointments    = appointments.Count(a => a.Status == "NoShow"),
                AverageWaitMinutes    = Math.Round(avgWait, 1),
                NewPatients           = newPatients,
                TotalPatients         = await _db.Users.CountAsync(u => u.Role == "Patient"),
                DailyStats            = dailyStats,
                DoctorStats           = doctorStats,
                StatusBreakdown       = statusBreakdown,
                HourlyDist            = hourlyDist,
                SpecStats             = specStats
            });
        }

        [HttpGet]
        public async Task<IActionResult> ExportCsv(DateTime? from, DateTime? to)
        {
            var fromDate = from ?? DateTime.Today.AddDays(-30);
            var toDate   = (to ?? DateTime.Today).AddDays(1).AddSeconds(-1);

            var data = await _db.Appointments
                .Include(a => a.Patient).Include(a => a.Doctor).ThenInclude(d => d.User)
                .Include(a => a.QueueEntry)
                .Where(a => a.AppointmentDateTime >= fromDate && a.AppointmentDateTime <= toDate)
                .OrderBy(a => a.AppointmentDateTime).ToListAsync();

            var csv = new System.Text.StringBuilder();
            csv.AppendLine("ID,Patient,Doctor,Specialization,Date,Time,Status,QueueNo,WaitMinutes,Reason");
            foreach (var a in data)
            {
                var wait = (a.QueueEntry?.StartedAt != null && a.CheckInTime != null)
                    ? (a.QueueEntry.StartedAt.Value - a.CheckInTime.Value).TotalMinutes.ToString("F0") : "";
                csv.AppendLine($"{a.Id},\"{a.Patient.FullName}\",\"Dr. {a.Doctor.User.FullName}\"," +
                    $"\"{a.Doctor.Specialization}\",{a.AppointmentDateTime:yyyy-MM-dd},{a.AppointmentDateTime:HH:mm}," +
                    $"{a.Status},{a.QueueNumber},{wait},\"{a.Reason?.Replace("\"", "'")}\"");
            }
            return File(System.Text.Encoding.UTF8.GetBytes(csv.ToString()), "text/csv",
                $"appointments_{fromDate:yyyyMMdd}_{toDate:yyyyMMdd}.csv");
        }
        // Doctor Utilization Report
        [HttpGet]
        public async Task<IActionResult> DoctorUtilization(DateTime? from, DateTime? to)
        {
            var fromDate = from ?? DateTime.Today.AddDays(-30);
            var toDate   = (to ?? DateTime.Today).AddDays(1).AddSeconds(-1);

            var doctors = await _db.Doctors
                .Include(d => d.User)
                .Include(d => d.Schedules)
                .Include(d => d.Appointments)
                .ToListAsync();

            var report = doctors.Select(d =>
            {
                var appts = d.Appointments.Where(a =>
                    a.AppointmentDateTime >= fromDate && a.AppointmentDateTime <= toDate).ToList();
                var scheduledDays = d.Schedules.Count(s => s.IsActive);
                var workingDaysPeriod = (toDate - fromDate).Days;

                return new
                {
                    DoctorName       = "Dr. " + d.User.FullName,
                    Specialization   = d.Specialization,
                    IsAvailable      = d.IsAvailable,
                    ScheduledDays    = scheduledDays,
                    TotalAppointments= appts.Count,
                    Completed        = appts.Count(a => a.Status == "Completed"),
                    Cancelled        = appts.Count(a => a.Status == "Cancelled"),
                    NoShow           = appts.Count(a => a.Status == "NoShow"),
                    ConsultationFee  = d.ConsultationFee,
                    UtilizationRate  = workingDaysPeriod > 0
                        ? Math.Round((double)appts.Count / (scheduledDays * workingDaysPeriod / 7) * 100, 1) : 0
                };
            }).OrderByDescending(d => d.TotalAppointments).ToList();

            ViewBag.FromDate = fromDate;
            ViewBag.ToDate   = toDate.Date;
            ViewBag.Report   = report;
            return View();
        }

        // Average Wait Time Report
        [HttpGet]
        public async Task<IActionResult> WaitTimeReport(DateTime? from, DateTime? to)
        {
            var fromDate = from ?? DateTime.Today.AddDays(-30);
            var toDate   = (to ?? DateTime.Today).AddDays(1).AddSeconds(-1);

            var queueData = await _db.QueueEntries
                .Include(q => q.Appointment).ThenInclude(a => a.Doctor).ThenInclude(d => d.User)
                .Where(q => q.QueueDate >= fromDate && q.QueueDate <= toDate
                    && q.StartedAt.HasValue && q.Appointment.CheckInTime.HasValue)
                .ToListAsync();

            var byDoctor = queueData
                .GroupBy(q => q.Appointment.DoctorId)
                .Select(g =>
                {
                    var first   = g.First();
                    var waits   = g.Select(q => (q.StartedAt!.Value - q.Appointment.CheckInTime!.Value).TotalMinutes).ToList();
                    var consults = g.Where(q => q.EndedAt.HasValue)
                        .Select(q => (q.EndedAt!.Value - q.StartedAt!.Value).TotalMinutes).ToList();
                    return new
                    {
                        DoctorName       = "Dr. " + first.Appointment.Doctor.User.FullName,
                        Specialization   = first.Appointment.Doctor.Specialization,
                        TotalSessions    = g.Count(),
                        AvgWaitMinutes   = Math.Round(waits.Any() ? waits.Average() : 0, 1),
                        MinWaitMinutes   = Math.Round(waits.Any() ? waits.Min() : 0, 1),
                        MaxWaitMinutes   = Math.Round(waits.Any() ? waits.Max() : 0, 1),
                        AvgConsultMinutes= Math.Round(consults.Any() ? consults.Average() : 0, 1)
                    };
                }).OrderBy(d => d.AvgWaitMinutes).ToList();

            var overall = queueData.Any(q => q.StartedAt.HasValue && q.Appointment.CheckInTime.HasValue)
                ? Math.Round(queueData.Select(q => (q.StartedAt!.Value - q.Appointment.CheckInTime!.Value).TotalMinutes).Average(), 1)
                : 0;

            ViewBag.FromDate = fromDate;
            ViewBag.ToDate   = toDate.Date;
            ViewBag.ByDoctor = byDoctor;
            ViewBag.OverallAvg = overall;
            return View();
        }
    }
}