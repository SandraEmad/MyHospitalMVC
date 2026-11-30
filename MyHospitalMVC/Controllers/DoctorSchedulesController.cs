using Microsoft.AspNet.Identity;
using MyHospitalMVC.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace MyHospitalMVC.Controllers
{
    [Authorize(Roles =RoleName.Doctor)]
    public class DoctorSchedulesController : BaseController
    {
        // GET: DoctorSchedules
   
        public ActionResult Index()
        {
            string userId = User.Identity.GetUserId();

            Doctor doctor = db.Doctors
                              .Include(d => d.Specialization)
                              .FirstOrDefault(d => d.UserId == userId && !d.IsDeleted);
           
            if (doctor == null)
            {
                TempData["Error"] = "Doctor not found.";
                return RedirectToAction("Index", "Doctors");
            }

            ViewBag.Doctor = doctor;

            var list = db.DoctorSchedules
                         .Where(x => x.DoctorId == doctor.Id)
                         .OrderBy(x => x.WeekDay)
                         .ThenBy(x => x.StartTime)
                         .ToList();

            return View(list);
        }
      
        public ActionResult Create()
        {
            string userId = User.Identity.GetUserId();

            Doctor doctor = db.Doctors
                              .FirstOrDefault(d => d.UserId == userId && !d.IsDeleted);
            if (doctor == null)
                return HttpNotFound("No doctor profile is linked to this account.");

            return View(new DoctorSchedule { DoctorId = doctor.Id, Doctor = doctor });
        }
        //Create 
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "WeekDay,StartTime,EndTime,MaxPatients,IsActive")] DoctorSchedule doctorSchedule)
        {
            string userId = User.Identity.GetUserId();

            Doctor doctor = db.Doctors
                              .FirstOrDefault(d => d.UserId == userId && !d.IsDeleted);
            if (doctor == null)
                return HttpNotFound("No doctor profile is linked to this account.");

            doctorSchedule.DoctorId = doctor.Id;
            doctorSchedule.Doctor = doctor;         

            bool duplicate = db.DoctorSchedules.Any(s => s.DoctorId == doctor.Id
                                                      && s.WeekDay == doctorSchedule.WeekDay);
            if (duplicate)
                ModelState.AddModelError("WeekDay", "You already have a shift on this day. Edit it instead.");

            if (doctorSchedule.StartTime >= doctorSchedule.EndTime)
                ModelState.AddModelError("EndTime", "End time must be after start time.");

            if (!ModelState.IsValid)
                return View(doctorSchedule);

            db.DoctorSchedules.Add(doctorSchedule);
            db.SaveChanges();

            TempData["Success"] = "Schedule slot added successfully.";
            return RedirectToAction("Index");
        }
        // GET: DoctorSchedules/Edit/5
        public ActionResult Edit(int? id)
        {
            DoctorSchedule doctorSchedule = id == null ? null : db.DoctorSchedules.Find(id);
            if (doctorSchedule == null)
            {
                TempData["Error"] = "Doctor schedule not found.";
                return RedirectToAction("Index", "Doctors");
            }

            Doctor doctor = db.Doctors.Include(d => d.Specialization)
                                      .FirstOrDefault(d => d.Id == doctorSchedule.DoctorId);
            ViewBag.Doctor = doctor;

            return View(doctorSchedule);
        }

        // POST: DoctorSchedules/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Id,WeekDay,StartTime,EndTime,MaxPatients,IsActive")] DoctorSchedule doctorSchedule)
        {
         
            DoctorSchedule existing = db.DoctorSchedules.Find(doctorSchedule.Id);
            if (existing == null)
            {
                TempData["Error"] = "Doctor schedule not found.";
                return RedirectToAction("Index", "Doctors");
            }

            if (doctorSchedule.StartTime >= doctorSchedule.EndTime)
                ModelState.AddModelError("EndTime", "End time must be after start time.");

            if (!ModelState.IsValid)
            {
                doctorSchedule.DoctorId = existing.DoctorId;
                Doctor doctor = db.Doctors.Include(d => d.Specialization)
                                          .FirstOrDefault(d => d.Id == existing.DoctorId);
                ViewBag.Doctor = doctor;
                return View(doctorSchedule);
            }

            existing.WeekDay = doctorSchedule.WeekDay;
            existing.StartTime = doctorSchedule.StartTime;
            existing.EndTime = doctorSchedule.EndTime;
            existing.MaxPatients = doctorSchedule.MaxPatients;
            existing.IsActive = doctorSchedule.IsActive;

            db.SaveChanges();

            TempData["Success"] = "Doctor schedule updated successfully.";
            return RedirectToAction("Index", new { doctorId = existing.DoctorId });
        }

        // POST: DoctorSchedules/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Delete(int id)
        {
            DoctorSchedule doctorSchedule = db.DoctorSchedules.Find(id);
            if (doctorSchedule == null)
                return Json(new { success = false, message = "Doctor schedule not found." });

            bool hasUpcoming = db.Appointments.Any(a => a.DoctorId == doctorSchedule.DoctorId
                                                     && a.Status == AppointmentStatus.Pending
                                                     && DbFunctions.TruncateTime(a.AppointmentDate) >= DateTime.Today);
            if (hasUpcoming)
                return Json(new { success = false, message = "Cannot delete: this doctor has upcoming bookings. Disable the slot instead." });

            db.DoctorSchedules.Remove(doctorSchedule);
            db.SaveChanges();

            return Json(new { success = true, message = "Doctor schedule deleted successfully." });
        }
    }
}