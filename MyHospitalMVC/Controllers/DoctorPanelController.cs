using MyHospitalMVC.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using System.Data.Entity;
using System.Web.UI.WebControls;
using System.IO;
using Microsoft.AspNet.Identity.Owin;
using System.Threading.Tasks;

namespace MyHospitalMVC.Controllers
{
    public class DoctorPanelController : BaseController
    {
        // GET: DoctorPanel

        public ActionResult Index()
        {
           
            string userId = User.Identity.GetUserId();   

            Doctor doctor = db.Doctors
                              .Include(d => d.Specialization)
                              .FirstOrDefault(d => d.UserId == userId && !d.IsDeleted);
            if (doctor == null)
            {
                TempData["Error"] = "Doctor not found.";
                return RedirectToAction("Index");
            }
            DateTime today = DateTime.Today;

            var todayAppointments = db.Appointments
                                      .Include(a => a.Patient)
                                      .Where(a => a.DoctorId == doctor.Id
                                               && DbFunctions.TruncateTime(a.AppointmentDate) == today)
                                      .OrderBy(a => a.AppointmentDate)
                                      .ThenBy(a => a.QueueNumber)
                                      .ToList();

            var DoctorPanel = new DoctorPanelViewModel
            {
                Doctor = doctor,

              ActiveBookings = todayAppointments
                    .Where(a => a.Status == AppointmentStatus.Pending)
                    .ToList(),

                ActiveCount = todayAppointments
                    .Count(a => a.Status == AppointmentStatus.Pending),

                TodayAppointments = todayAppointments,

                InConsultCount = todayAppointments
                    .Count(a => a.Status == AppointmentStatus.Pending
                             && a.Patient.StatusValue == PatientStatus.WaitingForConsult),

                CompletedToday = todayAppointments
                    .Count(a => a.Status == AppointmentStatus.Completed),
                PrescriptionsToday = db.Prescriptions
                    .Count(p => p.DoctorId == doctor.Id
                             && DbFunctions.TruncateTime(p.Date) == today),

                Schedule = db.DoctorSchedules
                             .FirstOrDefault(ds => ds.DoctorId == doctor.Id)
            };
            var activeBook=db.Appointments
                 .Where(x => x.DoctorId == doctor.Id && x.Status== AppointmentStatus.Pending)
                 .Count();

            var appointmentCompleted = db.Appointments
                 .Where(x => x.DoctorId == doctor.Id && x.AppointmentDate==DateTime.Today && x.Status == AppointmentStatus.Completed)
                 .Count();

            var PrescriptionToday = db.Prescriptions
                 .Where(x => x.DoctorId == doctor.Id && DbFunctions.TruncateTime(x.Date) == DbFunctions.TruncateTime(DateTime.Now))
                 .Count();

            ViewBag.DoctorName = doctor.Name;
            ViewBag.DoctorSpec = doctor.Specialization != null ? doctor.Specialization.Name : "";
            var nameParts = (doctor.Name ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            ViewBag.DoctorInitials = (
                (nameParts.Length > 0 ? nameParts[0].Substring(0, 1) : "") +
                (nameParts.Length > 1 ? nameParts[1].Substring(0, 1) : "")
            ).ToUpper();

            ViewBag.Prescriptions = GetPrescriptionMap(doctor.Id, todayAppointments);
            return View(DoctorPanel);
        }
        [HttpGet]
  
        public ActionResult ChangAppointmentDate(DateTime date)
        {
            string userId = User.Identity.GetUserId();
            var doctor = db.Doctors.FirstOrDefault(d => d.UserId == userId && !d.IsDeleted);
            if (doctor == null)
                return new HttpStatusCodeResult(404);

            var day = date.Date;

            var list = db.Appointments
                         .Include(a => a.Patient)
                         .Include(a => a.Doctor)
                         .Where(a => a.DoctorId == doctor.Id
                                  && DbFunctions.TruncateTime(a.AppointmentDate) == day
                                 )
                         .OrderBy(a => a.AppointmentDate)
                         .ThenBy(a => a.QueueNumber)
                         .ToList();
            ViewBag.Prescriptions = GetPrescriptionMap(doctor.Id, list);
            return PartialView("_AppointmentRows", list);
        }

        [HttpGet]
        public ActionResult Create(int? doctorId, int? patientId)
        {
            Doctor doctor = db.Doctors.Include(d => d.Specialization)
                                      .FirstOrDefault(d => d.Id == doctorId && !d.IsDeleted);
            Patient patient = db.Patients.FirstOrDefault(p => p.Id == patientId && !p.IsDeleted);

            if (doctor == null || patient == null)
            {
                TempData["Error"] = "Doctor or patient not found.";
                return RedirectToAction("Index");
            }

            ViewBag.Doctor = doctor;
            ViewBag.Patient = patient;

            return View(new Prescription { DoctorId = doctor.Id, PatientId = patient.Id });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(int doctorId, int patientId, [Bind(Include = "Diagnosis,Medicines,Notes")] Prescription prescription)
        {
            prescription.DoctorId = doctorId;
            prescription.PatientId = patientId;

            Doctor doctor = db.Doctors.FirstOrDefault(d => d.Id == prescription.DoctorId && !d.IsDeleted);
            Patient patient = db.Patients.FirstOrDefault(p => p.Id == prescription.PatientId && !p.IsDeleted);

            if (doctor == null || patient == null)
            {
                TempData["Error"] = "Doctor or patient not found.";
                return RedirectToAction("Index");
            }

            if (string.IsNullOrWhiteSpace(prescription.Diagnosis))
                ModelState.AddModelError("Diagnosis", "Diagnosis is required.");
            if (string.IsNullOrWhiteSpace(prescription.Medicines))
                ModelState.AddModelError("Medicines", "Medicines are required.");

            if (!ModelState.IsValid)
            {
                ViewBag.Doctor = db.Doctors.Include(d => d.Specialization).First(d => d.Id == doctor.Id);
                ViewBag.Patient = patient;
                return View(prescription);
            }

            prescription.Date = DateTime.Now;
            prescription.DoctorId = doctorId;
            prescription.PatientId = patientId;
            db.Prescriptions.Add(prescription);

            try
            {
                PatientStatus next = patient.StatusValue == PatientStatus.WaitingForExam
                    ? PatientStatus.WaitingForConsult
                    : PatientStatus.ExitHospital;

                patient.ChangeStatus(next);
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("Index", new { doctorId = doctor.Id });
            }

            db.SaveChanges();

            TempData["Success"] = "Prescription saved.";
            return RedirectToAction("Print", new { id = prescription.Id });
        }
        public ActionResult Print(int? id)
        {
            Prescription prescription = db.Prescriptions
                                          .Include(p => p.Doctor.Specialization)
                                          .Include(p => p.Patient)
                                          .FirstOrDefault(p => p.Id == id);
            if (prescription == null)
            {
                TempData["Error"] = "Prescription not found.";
                return RedirectToAction("Index");
            }
            return View(prescription);
        }
        [ChildActionOnly]
        public ActionResult List(int doctorId)
        {
            var list = db.Prescriptions
                         .Include(p => p.Doctor)
                         .Include(p => p.Patient)
                         .Where(p => p.DoctorId == doctorId)
                         .OrderByDescending(p => p.Date)
                         .ToList();

            return PartialView("_List", list);
        }
        public ActionResult Edit(int? id)
        {
            Prescription prescription = db.Prescriptions
                                          .Include(p => p.Doctor)
                                          .Include(p => p.Patient)
                                          .FirstOrDefault(p => p.Id == id);

            if (prescription == null)
            {
                TempData["Error"] = "Prescription not found.";
                return RedirectToAction("Index", new { doctorId = prescription.DoctorId });
            }
            return View(prescription);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Id,Diagnosis,Medicines,Notes")] Prescription model)
        {
            Prescription prescription = db.Prescriptions
                                          .Include(p => p.Doctor)
                                          .Include(p => p.Patient)
                                          .FirstOrDefault(p => p.Id == model.Id);
            if (prescription == null)
            {
                TempData["Error"] = "Prescription not found.";
                return RedirectToAction("List");
            }

            if (string.IsNullOrWhiteSpace(model.Diagnosis))
                ModelState.AddModelError("Diagnosis", "Diagnosis is required.");
            if (string.IsNullOrWhiteSpace(model.Medicines))
                ModelState.AddModelError("Medicines", "Medicines are required.");

            if (!ModelState.IsValid)
            {
                model.Doctor = prescription.Doctor;
                model.Patient = prescription.Patient;
                model.Date = prescription.Date;
                return View(model);
            }

            prescription.Diagnosis = model.Diagnosis;
            prescription.Medicines = model.Medicines;
            prescription.Notes = model.Notes;
            db.SaveChanges();

            TempData["Success"] = "Prescription updated.";
            return RedirectToAction("Index", new { doctorId = prescription.DoctorId });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            Prescription prescription = db.Prescriptions.Find(id);
            if (prescription == null)
                return Json(new { success = false, message = "Prescription not found." });

            db.Prescriptions.Remove(prescription);
            db.SaveChanges();

            return Json(new { success = true, message = "Prescription deleted." });
        }
        [HttpGet]
        public ActionResult EditProfile()
        {
            string userId = User.Identity.GetUserId();
            var doctor = 
             db.Doctors
                     .Include(d => d.Specialization)
                     .Include(d => d.AspNetUser)
                     .FirstOrDefault(d => d.UserId == userId && !d.IsDeleted);

            if (doctor == null) return HttpNotFound();
            return View(doctor);
        }
   
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditProfile([Bind(Include = "Name,Phone")] Doctor model, HttpPostedFileBase imageFile)
        {
            string userId = User.Identity.GetUserId();

            var me = db.Doctors
                       .Include(d => d.Specialization)
                       .Include(d => d.AspNetUser)
                       .FirstOrDefault(d => d.UserId == userId && !d.IsDeleted);
            if (me == null) return HttpNotFound();

            ModelState.Remove("SpecializationId");
            if (!ModelState.IsValid)
                return View(me);

            me.Name = model.Name;
            me.Phone = model.Phone;

            if (imageFile != null && imageFile.ContentLength > 0)
            {
                string folder = Server.MapPath("~/Upload/Image");
                Directory.CreateDirectory(folder);
                string name = Guid.NewGuid() + Path.GetExtension(imageFile.FileName);
                imageFile.SaveAs(Path.Combine(folder, name));
                me.ImagePath = name;
            }

            db.SaveChanges();

            TempData["Success"] = "Profile updated.";
            return RedirectToAction("EditProfile");
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ChangePassword(string currentPassword, string newPassword, string confirmNewPassword)
        {
            if (string.IsNullOrEmpty(currentPassword) || string.IsNullOrEmpty(newPassword))
            {
                TempData["Error"] = "Enter the current and the new password.";
                return RedirectToAction("EditProfile");
            }

            if (newPassword != confirmNewPassword)
            {
                TempData["Error"] = "The new password and its confirmation do not match.";
                return RedirectToAction("EditProfile");
            }

            string userId = User.Identity.GetUserId();
            IdentityResult result = await UserManager.ChangePasswordAsync(userId, currentPassword, newPassword);

            if (!result.Succeeded)
            {
                TempData["Error"] = string.Join(" ", result.Errors);
                return RedirectToAction("EditProfile");
            }

            ApplicationUser user = await UserManager.FindByIdAsync(userId);
            await SignInManager.SignInAsync(user, isPersistent: false, rememberBrowser: false);

            TempData["Success"] = "Password changed.";
            return RedirectToAction("EditProfile");
        }
        [ChildActionOnly]
        public ActionResult TopbarInfo()
        {
            string userId = User.Identity.GetUserId();

            var me = db.Doctors
                       .Where(d => d.UserId == userId && !d.IsDeleted)
                       .Select(d => new { d.Name, Spec = d.Specialization.Name, d.ImagePath })
                       .FirstOrDefault();

            ViewBag.DoctorName = me != null ? me.Name : "";
            ViewBag.DoctorSpec = me != null ? me.Spec : "";
            ViewBag.DoctorImage = me != null ? me.ImagePath : "";

            return PartialView("~/Views/Shared/_DoctorTopbarInfo.cshtml");
        }
      
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Complete(int id)
        {
            string userId = User.Identity.GetUserId();
            var doctor = db.Doctors.FirstOrDefault(d => d.UserId == userId && !d.IsDeleted);
            if (doctor == null)
                return Json(new { success = false, message = "Doctor not found." });

            var appointment = db.Appointments
                                .Include(a => a.Patient)
                                .FirstOrDefault(a => a.Id == id && a.DoctorId == doctor.Id);
            if (appointment == null)
                return Json(new { success = false, message = "Appointment not found." });

            if (appointment.Status != AppointmentStatus.Pending)
                return Json(new { success = false, message = "This appointment is not active." });

            var apptDay = appointment.AppointmentDate.Date;  
            var nextDay = apptDay.AddDays(1);

            var rx = db.Prescriptions
           .Where(p => p.DoctorId == doctor.Id
                    && p.PatientId == appointment.PatientId
                    && p.Date >= appointment.CreatedAt)
           .OrderByDescending(p => p.Date)
           .FirstOrDefault();

            if (rx == null)
                return Json(new { success = false, message = "Write a prescription first." });

            appointment.Status = AppointmentStatus.Completed;
            db.SaveChanges();

            return Json(new { success = true, message = "Appointment completed.", prescriptionId = rx.Id });
        }
        private Dictionary<int, int> GetPrescriptionMap(int doctorId, List<Appointment> appts)
        {
            var patientIds = appts.Select(a => a.PatientId).Distinct().ToList();

            var all = db.Prescriptions
                        .Where(p => p.DoctorId == doctorId && patientIds.Contains(p.PatientId))
                        .ToList();

            var map = new Dictionary<int, int>();
            foreach (var a in appts)
            {
                var rx = all.Where(p => p.PatientId == a.PatientId && p.Date >= a.CreatedAt)
                            .OrderByDescending(p => p.Date)
                            .FirstOrDefault();
                if (rx != null) map[a.PatientId] = rx.Id;
            }
            return map;
        }
    }
}