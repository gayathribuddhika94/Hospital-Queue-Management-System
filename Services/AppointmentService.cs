using HealthcareApp.Data;
using HealthcareApp.Models;
using HealthcareApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HealthcareApp.Services
{
    public interface IAppointmentService
    {
        Task<List<string>> GetAvailableTimeSlotsAsync(int doctorId, DateTime date, int excludeAppointmentId = 0);
        Task<Appointment> BookAppointmentAsync(int patientId, BookAppointmentViewModel vm);
        Task<bool> CancelAppointmentAsync(int appointmentId, int userId, string role);
        Task CheckInPatientAsync(int appointmentId);
        Task<List<AppointmentListViewModel>> GetAppointmentsForUserAsync(int userId, string role);
    }

    public interface IQueueService
    {
        Task<QueueViewModel> GetQueueForDoctorAsync(int doctorId, DateTime date);
        Task AdvanceQueueAsync(int doctorId);
        Task UpdateQueueEntryStatusAsync(int queueEntryId, string status);
        Task<int> AddToQueueAsync(int appointmentId);
    }

    public class AppointmentService : IAppointmentService
    {
        private readonly ApplicationDbContext _db;
        public AppointmentService(ApplicationDbContext db) => _db = db;

        public async Task<List<string>> GetAvailableTimeSlotsAsync(int doctorId, DateTime date, int excludeAppointmentId = 0)
        {
            var dayOfWeek = date.DayOfWeek;
            var schedule = await _db.DoctorSchedules
                .FirstOrDefaultAsync(s => s.DoctorId == doctorId && s.DayOfWeek == dayOfWeek && s.IsActive);

            if (schedule == null) return new List<string>();

            var slots = new List<string>();
            var current = schedule.StartTime;
            while (current < schedule.EndTime)
            {
                slots.Add(current.ToString(@"hh\:mm"));
                current = current.Add(TimeSpan.FromMinutes(schedule.SlotDurationMinutes));
            }

            var booked = await _db.Appointments
                .Where(a => a.DoctorId == doctorId
                    && a.AppointmentDateTime.Date == date.Date
                    && a.Status != "Cancelled"
                    && a.Id != excludeAppointmentId)
                .Select(a => a.AppointmentDateTime.TimeOfDay.ToString(@"hh\:mm"))
                .ToListAsync();

            return slots.Where(s => !booked.Contains(s)).ToList();
        }

        public async Task<Appointment> BookAppointmentAsync(int patientId, BookAppointmentViewModel vm)
        {
            var timeParts = vm.TimeSlot.Split(':');
            var appointmentDt = vm.AppointmentDate.Date
                .AddHours(int.Parse(timeParts[0]))
                .AddMinutes(int.Parse(timeParts[1]));

            var queueCount = await _db.Appointments
                .CountAsync(a => a.DoctorId == vm.DoctorId
                    && a.AppointmentDateTime.Date == vm.AppointmentDate.Date
                    && a.Status != "Cancelled");

            var appointment = new Appointment
            {
                PatientId           = patientId,
                DoctorId            = vm.DoctorId,
                AppointmentDateTime = appointmentDt,
                Reason              = vm.Reason,
                Status              = "Scheduled",
                QueueNumber         = queueCount + 1,
                CreatedAt           = DateTime.UtcNow
            };

            _db.Appointments.Add(appointment);
            await _db.SaveChangesAsync();

            if (vm.AppointmentDate.Date == DateTime.Today)
                await AddToQueueInternalAsync(appointment);

            return appointment;
        }

        private async Task AddToQueueInternalAsync(Appointment appointment)
        {
            var positionCount = await _db.QueueEntries
                .CountAsync(q => q.QueueDate.Date == DateTime.Today
                    && q.Appointment.DoctorId == appointment.DoctorId
                    && q.Status != "Done" && q.Status != "Skipped");

            _db.QueueEntries.Add(new QueueEntry
            {
                AppointmentId        = appointment.Id,
                QueuePosition        = positionCount + 1,
                QueueDate            = DateTime.Today,
                Status               = "Waiting",
                EstimatedWaitMinutes = positionCount * 30,
                CreatedAt            = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }

        public async Task<bool> CancelAppointmentAsync(int appointmentId, int userId, string role)
        {
            var appt = await _db.Appointments
                .Include(a => a.QueueEntry)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);
            if (appt == null) return false;
            if (role == "Patient" && appt.PatientId != userId) return false;

            appt.Status = "Cancelled";
            if (appt.QueueEntry != null) appt.QueueEntry.Status = "Skipped";
            await _db.SaveChangesAsync();
            return true;
        }

        public async Task CheckInPatientAsync(int appointmentId)
        {
            var appt = await _db.Appointments
                .Include(a => a.QueueEntry)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);
            if (appt == null) return;

            appt.CheckInTime = DateTime.UtcNow;
            appt.Status      = "Confirmed";

            if (appt.QueueEntry == null)
                await AddToQueueInternalAsync(appt);

            await _db.SaveChangesAsync();
        }

        public async Task<List<AppointmentListViewModel>> GetAppointmentsForUserAsync(int userId, string role)
        {
            IQueryable<Appointment> query = _db.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor).ThenInclude(d => d.User)
                .Include(a => a.QueueEntry);

            if (role == "Patient")
                query = query.Where(a => a.PatientId == userId);
            else if (role == "Doctor")
            {
                var doctor = await _db.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);
                if (doctor != null) query = query.Where(a => a.DoctorId == doctor.Id);
            }

            return await query.OrderByDescending(a => a.AppointmentDateTime)
                .Select(a => new AppointmentListViewModel
                {
                    Id                  = a.Id,
                    PatientName         = a.Patient.FullName,
                    DoctorName          = "Dr. " + a.Doctor.User.FullName,
                    Specialization      = a.Doctor.Specialization,
                    AppointmentDateTime = a.AppointmentDateTime,
                    Status              = a.Status,
                    QueueNumber         = a.QueueNumber,
                    Reason              = a.Reason,
                    QueueStatus         = a.QueueEntry != null ? a.QueueEntry.Status : null,
                    EstimatedWaitMinutes= a.QueueEntry != null ? a.QueueEntry.EstimatedWaitMinutes : (int?)null
                }).ToListAsync();
        }
    }

    public class QueueService : IQueueService
    {
        private readonly ApplicationDbContext _db;
        public QueueService(ApplicationDbContext db) => _db = db;

        public async Task<QueueViewModel> GetQueueForDoctorAsync(int doctorId, DateTime date)
        {
            var doctor = await _db.Doctors.Include(d => d.User)
                .FirstOrDefaultAsync(d => d.Id == doctorId);

            var entries = await _db.QueueEntries
                .Include(q => q.Appointment).ThenInclude(a => a.Patient)
                .Where(q => q.QueueDate.Date == date.Date && q.Appointment.DoctorId == doctorId)
                .OrderBy(q => q.QueuePosition)
                .ToListAsync();

            return new QueueViewModel
            {
                DoctorId       = doctorId,
                DoctorName     = doctor != null ? "Dr. " + doctor.User.FullName : "Unknown",
                Specialization = doctor?.Specialization ?? "",
                QueueDate      = date,
                Entries        = entries.Select(q => new QueueEntryViewModel
                {
                    QueueEntryId         = q.Id,
                    AppointmentId        = q.AppointmentId,
                    QueuePosition        = q.QueuePosition,
                    PatientName          = q.Appointment.Patient.FullName,
                    Status               = q.Status,
                    AppointmentTime      = q.Appointment.AppointmentDateTime.TimeOfDay,
                    EstimatedWaitMinutes = q.EstimatedWaitMinutes,
                    CalledAt             = q.CalledAt,
                    StartedAt            = q.StartedAt,
                    Reason               = q.Appointment.Reason
                }).ToList()
            };
        }

        public async Task AdvanceQueueAsync(int doctorId)
        {
            var current = await _db.QueueEntries
                .Include(q => q.Appointment)
                .FirstOrDefaultAsync(q => q.Status == "InConsultation"
                    && q.Appointment.DoctorId == doctorId
                    && q.QueueDate.Date == DateTime.Today);

            if (current != null)
            {
                current.Status                   = "Done";
                current.EndedAt                  = DateTime.UtcNow;
                current.Appointment.Status       = "Completed";
                current.Appointment.CompletedTime = DateTime.UtcNow;
            }

            var next = await _db.QueueEntries
                .Include(q => q.Appointment)
                .Where(q => q.Status == "Waiting"
                    && q.Appointment.DoctorId == doctorId
                    && q.QueueDate.Date == DateTime.Today)
                .OrderBy(q => q.QueuePosition)
                .FirstOrDefaultAsync();

            if (next != null)
            {
                next.Status              = "InConsultation";
                next.CalledAt            = DateTime.UtcNow;
                next.StartedAt           = DateTime.UtcNow;
                next.Appointment.Status  = "InProgress";
            }

            var waiting = await _db.QueueEntries
                .Include(q => q.Appointment)
                .Where(q => q.Status == "Waiting"
                    && q.Appointment.DoctorId == doctorId
                    && q.QueueDate.Date == DateTime.Today)
                .OrderBy(q => q.QueuePosition)
                .ToListAsync();

            for (int i = 0; i < waiting.Count; i++)
                waiting[i].EstimatedWaitMinutes = (i + 1) * 30;

            await _db.SaveChangesAsync();
        }

        public async Task UpdateQueueEntryStatusAsync(int queueEntryId, string status)
        {
            var entry = await _db.QueueEntries
                .Include(q => q.Appointment)
                .FirstOrDefaultAsync(q => q.Id == queueEntryId);
            if (entry == null) return;

            entry.Status = status;
            if (status == "Done")           { entry.EndedAt  = DateTime.UtcNow; entry.Appointment.Status = "Completed"; }
            if (status == "InConsultation")   entry.StartedAt = DateTime.UtcNow;
            if (status == "Skipped")          entry.Appointment.Status = "NoShow";

            await _db.SaveChangesAsync();
        }

        public async Task<int> AddToQueueAsync(int appointmentId)
        {
            var appt = await _db.Appointments.Include(a => a.Doctor)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);
            if (appt == null) return 0;

            var exists = await _db.QueueEntries.AnyAsync(q => q.AppointmentId == appointmentId);
            if (exists) return 0;

            var positionCount = await _db.QueueEntries
                .CountAsync(q => q.QueueDate.Date == DateTime.Today
                    && q.Appointment.DoctorId == appt.DoctorId
                    && q.Status != "Done" && q.Status != "Skipped");

            var entry = new QueueEntry
            {
                AppointmentId        = appointmentId,
                QueuePosition        = positionCount + 1,
                QueueDate            = DateTime.Today,
                Status               = "Waiting",
                EstimatedWaitMinutes = positionCount * 30,
                CreatedAt            = DateTime.UtcNow
            };
            _db.QueueEntries.Add(entry);
            await _db.SaveChangesAsync();
            return entry.QueuePosition;
        }
    }
}
