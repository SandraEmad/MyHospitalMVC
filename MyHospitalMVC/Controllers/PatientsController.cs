using MyHospitalMVC.Models;
using PagedList;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;
using PagedList;
using Microsoft.AspNet.Identity;
using System.Data.Entity.Infrastructure;
using System.Globalization;

namespace MyHospitalMVC.Controllers
{
    [Authorize(Roles = RoleName.Patient)]
    public class PatientsController : BaseController
    {


        private const int MaxDaysAhead = 30;
        public ActionResult Index()
        {
            string userId = User.Identity.GetUserId();
            var patient = db.Patients
                            .Include(p => p.Specialization)
                            .FirstOrDefault(p => p.UserId == userId && !p.IsDeleted);

            if (patient == null)
                return RedirectToAction("Create");

            return View(patient);
        }
        public ActionResult Details(int? id)
        {
            Patient patient = db.Patients
                                .Include(p => p.Specialization)
                                .FirstOrDefault(p => p.Id == id && !p.IsDeleted);

            if (patient == null)
                return Content("<div class='alert alert-danger'>Patient not found.</div>");

            return PartialView("_Details", patient);
        }

    
        [HttpGet]
        public ActionResult Create()
        {
            string userId = User.Identity.GetUserId();
            if (db.Patients.Any(p => p.UserId == userId && !p.IsDeleted))
                return RedirectToAction("Index");

            FillSpecializations(null); 
            return View(new Patient());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Name,Phone,Age,Gender,SpecializationId")] Patient patient)
        {
            string userId = User.Identity.GetUserId();
            if (db.Patients.Any(p => p.UserId == userId && !p.IsDeleted))
                return RedirectToAction("Index");
            if (ModelState.IsValid)
            {
               
                patient.UserId = userId;
                patient.Status = PatientStatus.ExitHospital;

                db.Patients.Add(patient);
                db.SaveChanges();

                TempData["Success"] = "Patient added successfully.";
                return RedirectToAction("Index");
            }

            FillSpecializations(patient.SpecializationId);
            return View(patient);
        }

        public ActionResult Edit(int? id)
        {
            Patient patient = db.Patients.FirstOrDefault(p => p.Id == id && !p.IsDeleted);
            if (patient == null)
            {
                TempData["Error"] = "Patient not found.";
                return RedirectToAction("Index");
            }

            FillSpecializations(patient.SpecializationId);
            return View(patient);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Id,Name,Phone,Age,Gender,SpecializationId")] Patient model)
        {
            Patient patient = db.Patients.FirstOrDefault(p => p.Id == model.Id && !p.IsDeleted);
            if (patient == null)
            {
                TempData["Error"] = "Patient not found.";
                return RedirectToAction("Index");
            }

            if (!ModelState.IsValid)
            {
                model.Status = patient.Status;
                FillSpecializations(model.SpecializationId);
                return View(model);
            }

            patient.Name = model.Name;
            patient.Phone = model.Phone;
            patient.Age = model.Age;
            patient.Gender = model.Gender;
            patient.SpecializationId = model.SpecializationId;
            db.SaveChanges();

            TempData["Success"] = "Patient updated successfully.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            Patient patient = db.Patients.FirstOrDefault(p => p.Id == id && !p.IsDeleted);

            if (patient == null)
                return Json(new { success = false, message = "Patient not found." });
            if (db.Appointments.Any(a => a.PatientId == id && a.Status == AppointmentStatus.Pending))
                return Json(new { success = false, message = "Cancel the pending appointments first." }); 
            patient.MarkAsDeleted();
            db.SaveChanges();

            return Json(new { success = true, message = "Patient deleted successfully." });
        }

        private void FillSpecializations(int? selected)
        {
            ViewBag.Specializations = new SelectList(
                db.Specializations.OrderBy(s => s.Name), "Id", "Name", selected);
        }

      



        private Patient GetOwnPatient(int patientId)
        {
            string userId = User.Identity.GetUserId();
            return db.Patients
                     .Include(p => p.Specialization)
                     .FirstOrDefault(p => p.Id == patientId && p.UserId == userId && !p.IsDeleted);
        }
        private static DateTime? ParseDay(string value)
        {
            DateTime d;
            if (DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                return d.Date;
            return null;
        }
        private int CountTaken(int doctorId, DateTime day)
        {
            return db.Appointments.Count(a => a.DoctorId == doctorId
                                           && a.AppointmentDate == day
                                           && a.Status != AppointmentStatus.Cancelled);
        }
        private static bool InBookingWindow(DateTime day)
        {
            return day >= DateTime.Today && day <= DateTime.Today.AddDays(MaxDaysAhead);
        }
        private int NextQueueNumber(int doctorId, DateTime day)
        {
            int? max = db.Appointments.Where(a => a.DoctorId == doctorId && a.AppointmentDate == day)
                                      .Max(a => (int?)a.QueueNumber);
            return (max ?? 0) + 1;
        }
        private DoctorSchedule GetSchedule(int doctorId, DateTime day, int specializationId)
        {
            WeekDay weekDay = (WeekDay)(int)day.DayOfWeek;

            return db.DoctorSchedules
                     .Include(s => s.Doctor.Specialization)
                     .FirstOrDefault(s => s.DoctorId == doctorId && s.IsActive
                                       && s.WeekDay == weekDay
                                       && !s.Doctor.IsDeleted
                                       && s.Doctor.SpecializationId == specializationId);
        }
        public ActionResult Book(int patientId, string date, string month)
        {
            Patient me = GetOwnPatient(patientId);
            if (me == null)
            {
                TempData["Error"] = "Patient not found.";
                return RedirectToAction("Index");
            }

            DateTime selected = ParseDay(date) ?? DateTime.Today;
            if (!InBookingWindow(selected)) selected = DateTime.Today;

            DateTime shown = ParseDay(month) ?? selected;
            shown = new DateTime(shown.Year, shown.Month, 1);

            int specId = me.SpecializationId;
            WeekDay weekDay = (WeekDay)(int)selected.DayOfWeek;

            List<DoctorSchedule> schedules = db.DoctorSchedules
                .Include(s => s.Doctor.Specialization)
                .Where(s => s.IsActive && s.WeekDay == weekDay
                         && !s.Doctor.IsDeleted && s.Doctor.SpecializationId == specId)
                .OrderBy(s => s.Doctor.Name)
                .ToList();

            var taken = new Dictionary<int, int>();
            foreach (DoctorSchedule s in schedules)
                taken[s.DoctorId] = CountTaken(s.DoctorId, selected);

            ViewBag.Patient = me;
            ViewBag.SelectedDate = selected;
            ViewBag.Month = shown;
            ViewBag.Taken = taken;
            ViewBag.MaxDaysAhead = MaxDaysAhead;

            return View(schedules);
        }
        public ActionResult BookDoctor(int patientId, int doctorId, string date)
        {
            Patient me = GetOwnPatient(patientId);
            if (me == null)
            {
                TempData["Error"] = "Patient not found.";
                return RedirectToAction("Index");
            }

            DateTime? parsed = ParseDay(date);
            if (parsed == null || !InBookingWindow(parsed.Value))
            {
                TempData["Error"] = "Choose a valid date.";
                return RedirectToAction("Book", new { patientId });
            }
            DateTime day = parsed.Value;

            DoctorSchedule schedule = GetSchedule(doctorId, day, me.SpecializationId);
            if (schedule == null)
            {
                TempData["Error"] = "This doctor does not work on the chosen day.";
                return RedirectToAction("Book", new { patientId, date });
            }

            ViewBag.Patient = me;
            ViewBag.Date = day;
            ViewBag.Taken = CountTaken(doctorId, day);
            ViewBag.NextQueue = NextQueueNumber(doctorId, day);
            ViewBag.AlreadyBooked = db.Appointments.Any(a => a.PatientId == patientId
                                                          && a.DoctorId == doctorId
                                                          && a.AppointmentDate == day
                                                          && a.Status != AppointmentStatus.Cancelled);
            return View(schedule);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult BookDoctor(int patientId, int doctorId, string date, string complaint)
        {
            Patient me = GetOwnPatient(patientId);
            if (me == null)
            {
                TempData["Error"] = "Patient not found.";
                return RedirectToAction("Index");
            }

            DateTime? parsed = ParseDay(date);
            if (parsed == null || !InBookingWindow(parsed.Value))
            {
                TempData["Error"] = "Choose a valid date.";
                return RedirectToAction("Book", new { patientId });
            }
            DateTime day = parsed.Value;

            DoctorSchedule schedule = GetSchedule(doctorId, day, me.SpecializationId);
            if (schedule == null)
            {
                TempData["Error"] = "This doctor does not work on the chosen day.";
                return RedirectToAction("Book", new { patientId, date });
            }

            bool already = db.Appointments.Any(a => a.PatientId == patientId
                                                 && a.DoctorId == doctorId
                                                 && a.AppointmentDate == day
                                                 && a.Status != AppointmentStatus.Cancelled);
            if (already)
            {
                TempData["Error"] = me.Name + " already has a booking with this doctor on this day.";
                return RedirectToAction("Book", new { patientId, date });
            }

            complaint = (complaint ?? "").Trim();
            if (complaint.Length > 500) complaint = complaint.Substring(0, 500);

            Appointment appointment = null;

            for (int attempt = 0; attempt < 3 && appointment == null; attempt++)
            {
                if (CountTaken(doctorId, day) >= schedule.MaxPatients)
                {
                    TempData["Error"] = "Sorry, this day is fully booked.";
                    return RedirectToAction("Book", new { patientId, date });
                }

                var candidate = new Appointment
                {
                    PatientId = me.Id,
                    DoctorId = doctorId,
                    AppointmentDate = day,
                    QueueNumber = NextQueueNumber(doctorId, day),
                    Status = AppointmentStatus.Pending,
                    Complaint = complaint == "" ? null : complaint,
                    CreatedAt = DateTime.Now
                };

                db.Appointments.Add(candidate);

                if (me.Status == PatientStatus.ExitHospital)
                    me.Status = PatientStatus.WaitingForExam;
                else if (me.Status == PatientStatus.WaitingForExam)
                    me.Status = PatientStatus.WaitingForConsult;


                try
                {
                    db.SaveChanges();
                    appointment = candidate;
                }
                catch (DbUpdateException ex)
                {
                    if (!ex.GetBaseException().Message.Contains("UX_Appointments_Doctor_Date_Queue"))
                        throw;

                    db.Entry(candidate).State = EntityState.Detached;
                }
            }

            if (appointment == null)
            {
                TempData["Error"] = "Could not complete the booking. Please try again.";
                return RedirectToAction("BookDoctor", new { patientId, doctorId, date });
            }

            TempData["Success"] = "Booked " + me.Name + " with Dr. " + schedule.Doctor.Name + " on "
                                  + day.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)
                                  + ". Queue number #" + appointment.QueueNumber + ".";
            return RedirectToAction("Index");
        }

    }
}