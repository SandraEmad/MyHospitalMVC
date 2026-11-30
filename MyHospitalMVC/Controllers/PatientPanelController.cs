using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Xml;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using Microsoft.Owin.Security;
using MyHospitalMVC.Models;
using PagedList;
using System.Web.Helpers;
using System.Globalization;

namespace MyHospitalMVC.Controllers
{
    [Authorize(Roles =RoleName.Patient)]
    public class PatientPanelController : BaseController
    {
        // GET: PatientPanel
   
        public ActionResult MyAppointments(int? page)
        {
            string userId = User.Identity.GetUserId();

            var list = db.Appointments
                         .Include(a => a.Patient)
                         .Include(a => a.Doctor.Specialization)
                         .Where(a => a.Patient.UserId == userId && !a.Patient.IsDeleted)
                         .OrderByDescending(a => a.AppointmentDate)
                         .ThenBy(a => a.QueueNumber).ToList();
                         //.ToPagedList(page ?? 1, 10);

            return View(list);
        }

        // POST: CancelAppointment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CancelAppointment(int id)
        {
            string userId = User.Identity.GetUserId();

            Appointment appt = db.Appointments
                                 .Include(a => a.Patient)
                                 .FirstOrDefault(a => a.Id == id && a.Patient.UserId == userId);
            if (appt == null)
            {
                TempData["Error"] = "Appointment not found.";
                return RedirectToAction("MyAppointments");
            }

            if (appt.Status != AppointmentStatus.Pending || appt.AppointmentDate < DateTime.Today)
            {
                TempData["Error"] = "Only upcoming pending appointments can be cancelled.";
                return RedirectToAction("MyAppointments");
            }

            appt.Status = AppointmentStatus.Cancelled;
            Patient patient = appt.Patient;
            bool hasOtherPending = db.Appointments.Any(a => a.PatientId == patient.Id
                                                         && a.Id != appt.Id
                                                         && a.Status == AppointmentStatus.Pending);
            if (!hasOtherPending && patient.Status == PatientStatus.WaitingForExam)
                patient.Status = PatientStatus.ExitHospital;

            db.SaveChanges();

            TempData["Success"] = "Appointment cancelled.";
            return RedirectToAction("MyAppointments");
        }


 
        public ActionResult AllPrescriptions()
        {
            var userId = User.Identity.GetUserId();
            var prescriptions = db.Prescriptions
                                  .Include(p => p.Doctor.Specialization)
                                  .Include(p => p.Patient)
                                  .Include(p => p.Appointment)
                                  .Where(p => p.Patient.UserId == userId)
                                  .OrderByDescending(p => p.Date)
                                  .ToList();

            return View(prescriptions);
        }

        public ActionResult Profile()
        {
            string userId = User.Identity.GetUserId();
            Patient patient = db.Patients
                                .Include(p => p.Specialization)
                                .Include(p => p.AspNetUser)
                                .FirstOrDefault(p => p.UserId == userId && !p.IsDeleted);

            if (patient == null)
            {
                TempData["Info"] = "Welcome! Book your first visit to create your patient profile.";
                return RedirectToAction("Book", "PatientPanel");
            }

            return View(patient);
        }

        // POST: PatientPanel/EditProfile?userId=7
      
        [HttpPost]
        [ValidateAntiForgeryToken]
 
        public ActionResult Profile(string name, string phone, int age, int gender, HttpPostedFileBase imageFile)
        {
            string userId = User.Identity.GetUserId();
            Patient patient = db.Patients.FirstOrDefault(p => p.UserId == userId && !p.IsDeleted);
            if (patient == null) return HttpNotFound();

            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "Name is required.";
                return RedirectToAction("Profile");
            }
            if (!string.IsNullOrWhiteSpace(phone) && !Regex.IsMatch(phone, @"^\d{11}$"))
            {
                TempData["Error"] = "Phone must be 11 digits (mobile format).";
                return RedirectToAction("Profile");
            }
            if (gender != 1 && gender != 2)
            {
                TempData["Error"] = "Choose a valid gender.";
                return RedirectToAction("Profile");
            }

            patient.Name = name.Trim();
            patient.Phone = phone;
            patient.Age = age;
            patient.Gender =(Gender)gender;

            if (imageFile != null && imageFile.ContentLength > 0)
            {
                string ext = Path.GetExtension(imageFile.FileName).ToLower();
                string[] allowed = { ".jpg", ".jpeg", ".png" };
                if (!allowed.Contains(ext))
                {
                    TempData["Error"] = "Only JPG or PNG images are allowed.";
                    return RedirectToAction("Profile");
                }
                if (imageFile.ContentLength > 2 * 1024 * 1024)
                {
                    TempData["Error"] = "Photo must be 2 MB or less.";
                    return RedirectToAction("Profile");
                }

                string fileName = Guid.NewGuid().ToString("N") + ext;
                string dir = Server.MapPath("~/Upload/Image");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                imageFile.SaveAs(Path.Combine(dir, fileName));
                patient.ImagePath = fileName;
            }

            db.SaveChanges();
            TempData["Success"] = "Profile updated successfully.";
            return RedirectToAction("Profile");
        }

        // POST: PatientPanel/ChangePassword?userId=7

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ChangePassword(string userId, string currentPassword,
                                                       string newPassword, string confirmNewPassword)
        {

            string aspNetUserId = db.Patients
                                    .Where(p => p.UserId == userId && !p.IsDeleted)
                                    .Select(p => p.AspNetUser.Id)
                                    .FirstOrDefault();
            if (aspNetUserId == null) return HttpNotFound();

            if (string.IsNullOrEmpty(currentPassword) || string.IsNullOrEmpty(newPassword))
            {
                TempData["Error"] = "Please fill in the current and new password.";
                return RedirectToAction("Profile", new { userId });
            }
            if (newPassword != confirmNewPassword)
            {
                TempData["Error"] = "The new password and confirmation do not match.";
                return RedirectToAction("Profile", new { userId });
            }

            var result = await UserManager.ChangePasswordAsync(aspNetUserId, currentPassword, newPassword);
            if (!result.Succeeded)
            {
                TempData["Error"] = result.Errors.FirstOrDefault() ?? "Password could not be changed.";
                return RedirectToAction("Profile", new { userId });
            }

            // إعادة تسجيل الدخول بالباسورد الجديد (زي شاشة الدكتور)
            var user = await UserManager.FindByIdAsync(aspNetUserId);
            await SignInManager.SignInAsync(user, isPersistent: false, rememberBrowser: false);

            TempData["Success"] = "Password updated successfully.";
            return RedirectToAction("Profile", new { userId });
        }
        [ChildActionOnly]
        public ActionResult TopbarInfo()
        {
            string userId = User.Identity.GetUserId();
            var me = db.Patients
                       .Where(p => p.UserId == userId && !p.IsDeleted)
                       .Select(p => new { p.Name, p.ImagePath })
                       .FirstOrDefault();

            ViewBag.PatientName = me != null ? me.Name : "";
            ViewBag.PatientImage = me != null ? me.ImagePath : "";
            return PartialView("~/Views/Shared/_PatientTopbarInfo.cshtml");
        }
        public ActionResult Index()
        {
            string userId = User.Identity.GetUserId();

            var appts = db.Appointments
                          .Include(a => a.Doctor)
                          .Where(a => a.Patient.UserId == userId && !a.Patient.IsDeleted)
                          .ToList();

            DateTime today = DateTime.Today;

            int completed = appts.Count(a => a.Status == AppointmentStatus.Completed);
            int noShow = appts.Count(a => a.Status == AppointmentStatus.NoShow);

            ViewBag.TotalVisits = appts.Count;
            ViewBag.Completed = completed;
            ViewBag.Prescriptions = db.Prescriptions.Count(p => p.Patient.UserId == userId);
            ViewBag.Adherence = (completed + noShow) > 0
                ? (int?)Math.Round(100.0 * completed / (completed + noShow))
                : null;

            ViewBag.Next = appts.Where(a => a.Status == AppointmentStatus.Pending && a.AppointmentDate >= today)
                                .OrderBy(a => a.AppointmentDate)
                                .FirstOrDefault();

            ViewBag.Last = appts.Where(a => a.Status == AppointmentStatus.Completed)
                                .OrderByDescending(a => a.AppointmentDate)
                                .FirstOrDefault();

            return View();
        }

        [OutputCache(NoStore = true, Duration = 0)]
        public ActionResult ChartStatus()
        {
            string userId = User.Identity.GetUserId();

            var data = db.Appointments
                         .Where(a => a.Patient.UserId == userId && !a.Patient.IsDeleted)
                         .GroupBy(a => a.Status)
                         .Select(g => new { Status = g.Key, Count = g.Count() })
                         .ToList();

            if (data.Count == 0) return new HttpStatusCodeResult(204);

            var chart = new Chart(width: 460, height: 320)
                .AddTitle("My appointments by status")
                .AddLegend()
                .AddSeries(
                    chartType: "Pie",
                    xValue: data.Select(x => x.Status.ToString()).ToList(),
                    yValues: data.Select(x => x.Count).ToList());

            return File(chart.GetBytes("png"), "image/png");
        }


        [OutputCache(NoStore = true, Duration = 0)]
        public ActionResult ChartMonthly()
        {
            string userId = User.Identity.GetUserId();

            DateTime thisMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            DateTime from = thisMonth.AddMonths(-5);

            var visits = db.Appointments
                           .Where(a => a.Patient.UserId == userId && !a.Patient.IsDeleted
                                    && a.Status != AppointmentStatus.Cancelled
                                    && a.AppointmentDate >= from)
                           .Select(a => a.AppointmentDate)
                           .ToList();

            var rx = db.Prescriptions
                       .Where(p => p.Patient.UserId == userId && p.Date >= from)
                       .Select(p => p.Date)
                       .ToList();

            var months = Enumerable.Range(0, 6).Select(i => from.AddMonths(i)).ToList();

            var labels = months.Select(m => m.ToString("MMM yyyy", CultureInfo.InvariantCulture)).ToList();
            var visitCounts = months.Select(m => visits.Count(d => d.Year == m.Year && d.Month == m.Month)).ToList();
            var rxCounts = months.Select(m => rx.Count(d => d.Year == m.Year && d.Month == m.Month)).ToList();

            var chart = new Chart(width: 620, height: 320)
                .AddTitle("Visits & prescriptions (last 6 months)")
                .AddLegend()
                .AddSeries(name: "Visits", chartType: "Column", xValue: labels, yValues: visitCounts)
                .AddSeries(name: "Prescriptions", chartType: "Line", xValue: labels, yValues: rxCounts);

            return File(chart.GetBytes("png"), "image/png");
        }


        [OutputCache(NoStore = true, Duration = 0)]
        public ActionResult ChartDoctors()
        {
            string userId = User.Identity.GetUserId();

            var data = db.Appointments
                         .Where(a => a.Patient.UserId == userId && !a.Patient.IsDeleted
                                  && a.Status != AppointmentStatus.Cancelled)
                         .GroupBy(a => a.Doctor.Name)
                         .Select(g => new { Name = g.Key, Count = g.Count() })
                         .OrderByDescending(x => x.Count)
                         .Take(6)
                         .ToList();

            if (data.Count == 0) return new HttpStatusCodeResult(204);

            var chart = new Chart(width: 460, height: 320)
                .AddTitle("Visits per doctor")
                .AddSeries(
                    chartType: "Bar",
                    xValue: data.Select(x => "Dr. " + x.Name).ToList(),
                    yValues: data.Select(x => x.Count).ToList());

            return File(chart.GetBytes("png"), "image/png");
        }
    }
}