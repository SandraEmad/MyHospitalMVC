using MyHospitalMVC.Models;
using PagedList;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;   
using PagedList;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;


namespace MyHospitalMVC.Controllers
{
    [Authorize(Roles = RoleName.Admin)]
    public class DoctorsController : BaseController
    {
        private const int PageSize = 5;
     

        // GET: Doctors
        public ActionResult Index(int? page)
        {
           
                var list = db.Doctors.Include(d => d.Specialization)
                                     .Where(d => !d.IsDeleted)
                                     .OrderBy(d => d.Id)
                                     .ToPagedList(page ?? 1, 5);
                return View(list);
           
        }
        public ActionResult Details(int? id)
        {
            Doctor doctor = db.Doctors
                              .Include(d => d.Specialization)
                              .Include(d => d.DoctorSchedules)
                              .Include(d => d.AspNetUser)
                              .FirstOrDefault(d => d.Id == id && !d.IsDeleted);

            if (doctor == null)
                return Content("<div class='alert alert-danger'>Doctor not found.</div>");

            return PartialView("_Details", doctor);
        }

        // GET: Doctors/Create
        public ActionResult Create()
        {
            ViewBag.Specializations = new SelectList(
                            db.Specializations.OrderBy(s => s.Name), "Id", "Name", null);
            return View();
        }

        // POST: Doctors/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create([Bind(Include = "Name,Phone,SpecializationId")] Doctor doctor,
                                  string email, string password, string confirmPassword,
                                       List<DoctorSchedule> schedules,
                                       HttpPostedFileBase imageFile, HttpPostedFileBase resumeFile)
        {
            if (string.IsNullOrWhiteSpace(email))
                ModelState.AddModelError("Email", "Email is required.");
            else if (!new EmailAddressAttribute().IsValid(email))
                ModelState.AddModelError("Email", "Email is not valid.");

            if (string.IsNullOrEmpty(password))
                ModelState.AddModelError("Password", "Password is required.");
            else if (password != confirmPassword)
                ModelState.AddModelError("ConfirmPassword", "The password and confirmation password do not match.");

            if (ModelState.IsValid)
            {
                var user = new ApplicationUser { UserName = email, Email = email };
                IdentityResult result = await UserManager.CreateAsync(user, password);

                if (result.Succeeded)
                {
                    try
                    {
                        await UserManager.AddToRoleAsync(user.Id, RoleName.Doctor);
                        doctor.UserId = user.Id;

                        if (imageFile != null && imageFile.ContentLength > 0)
                        {
                            string imageName = Guid.NewGuid() + Path.GetExtension(imageFile.FileName);
                            imageFile.SaveAs(Path.Combine(Server.MapPath("~/Upload/Image"), imageName));
                            doctor.ImagePath = imageName;
                        }

                        if (resumeFile != null && resumeFile.ContentLength > 0)
                        {
                            string resumeName = Guid.NewGuid() + Path.GetExtension(resumeFile.FileName);
                            resumeFile.SaveAs(Path.Combine(Server.MapPath("~/Upload/Resumes"), resumeName));
                            doctor.ResumePath = resumeName;
                        }

                        foreach (DoctorSchedule row in schedules)
                        {
                            row.IsActive = true;
                            doctor.DoctorSchedules.Add(row);
                        }

                        db.Doctors.Add(doctor);
                        db.SaveChanges();
                    }
                    catch
                    {
                        await UserManager.DeleteAsync(user);
                        throw;
                    }

                    TempData["Success"] = "Doctor added successfully.";
                    return RedirectToAction("Index");
                }

                foreach (string error in result.Errors)
                    ModelState.AddModelError("", error);
            }

            ViewBag.Specializations = new SelectList(
                db.Specializations.OrderBy(s => s.Name), "Id", "Name", doctor.SpecializationId);
            ViewBag.Schedules = schedules;
            return View(doctor);
        }

        // GET: Doctors/Edit/5
        public ActionResult Edit(int? id)
        {
            Doctor doctor = id == null ? null : db.Doctors.FirstOrDefault(d => d.Id == id && !d.IsDeleted);
            if (doctor == null)
            {
                TempData["Error"] = "Doctor not found.";
                return RedirectToAction("Index");
            }

            ViewBag.Specializations = new SelectList(
                         db.Specializations.OrderBy(s => s.Name), "Id", "Name", doctor.SpecializationId);
            ViewBag.Schedules = db.DoctorSchedules
                               .Where(s => s.DoctorId == doctor.Id)
                               .OrderBy(s => s.WeekDay)
                               .ToList();
            ViewBag.AspNetUser = doctor.UserId == null ? null : db.AspNetUsers.Find(doctor.UserId);
            return View(doctor);
        }

        // POST: Doctors/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Id,Name,Phone,SpecializationId")] Doctor model,
                                  List<DoctorSchedule> schedules,
                                 HttpPostedFileBase imageFile, HttpPostedFileBase resumeFile)
        {
            Doctor doctor = db.Doctors.Include(d => d.DoctorSchedules)
                                    .FirstOrDefault(d => d.Id == model.Id && !d.IsDeleted);
          
            if (doctor == null)
            {
                TempData["Error"] = "Doctor not found.";
                return RedirectToAction("Index");
            }

            if (!ModelState.IsValid)
            {
                model.ImagePath = doctor.ImagePath;
                model.ResumePath = doctor.ResumePath;
                ViewBag.Specializations = new SelectList(
                    db.Specializations.OrderBy(s => s.Name), "Id", "Name", model.SpecializationId);
                return View(model);
            }

            doctor.Name = model.Name;
            doctor.Phone = model.Phone;
            doctor.SpecializationId = model.SpecializationId;

            if (imageFile != null && imageFile.ContentLength > 0)
            {
                if (!string.IsNullOrEmpty(doctor.ImagePath))
                {
                    string oldPath = Path.Combine(Server.MapPath("~/Upload/Image"), doctor.ImagePath);
                    if (System.IO.File.Exists(oldPath))
                        System.IO.File.Delete(oldPath);
                }
                string imageName = Guid.NewGuid() + Path.GetExtension(imageFile.FileName);
                imageFile.SaveAs(Path.Combine(Server.MapPath("~/Upload/Image"), imageName));
                doctor.ImagePath = imageName;
            }

            if (resumeFile != null && resumeFile.ContentLength > 0)
            {
                if (!string.IsNullOrEmpty(doctor.ResumePath))
                {
                    string oldPath = Path.Combine(Server.MapPath("~/Upload/Resumes"), doctor.ResumePath);
                    if (System.IO.File.Exists(oldPath))
                        System.IO.File.Delete(oldPath);
                }
                string resumeName = Guid.NewGuid() + Path.GetExtension(resumeFile.FileName);
                resumeFile.SaveAs(Path.Combine(Server.MapPath("~/Upload/Resumes"), resumeName));
                doctor.ResumePath = resumeName;
            }
            List<DoctorSchedule> existing = doctor.DoctorSchedules.ToList();

            foreach (DoctorSchedule old in existing.Where(o => !schedules.Any(n => n.WeekDay == o.WeekDay)))
                db.DoctorSchedules.Remove(old);
            foreach (DoctorSchedule row in schedules)
            {
                DoctorSchedule old = existing.FirstOrDefault(o => o.WeekDay == row.WeekDay);
                if (old == null)
                {
                    row.IsActive = true;
                    doctor.DoctorSchedules.Add(row);
                }
                else
                {
                    old.StartTime = row.StartTime;
                    old.EndTime = row.EndTime;
                    old.MaxPatients = row.MaxPatients;
                    old.IsActive = true;
                }
            }
            db.SaveChanges();

            TempData["Success"] = "Doctor updated successfully.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Delete(int id)
        {
            Doctor doctor = db.Doctors.FirstOrDefault(d => d.Id == id && !d.IsDeleted);
            if (doctor == null)
                return Json(new { success = false, message = "Doctor not found." });

            doctor.MarkAsDeleted();     
            db.SaveChanges();

            return Json(new { success = true, message = "Doctor deleted successfully." });
        }
        public void ExportDoctors()
        {
            var data = db.Doctors
                         .Include(d => d.Specialization)
                         .Where(d => !d.IsDeleted)
                         .OrderBy(d => d.Id)
                         .ToList()
                         .Select(d => new
                         {
                             Code = d.Code,
                             Name = d.Name,
                             Specialization = d.Specialization.Name,
                             Phone = d.Phone
                         })
                         .ToList();

            ExportToExcel(data, "Doctors");
        }
        }
    }