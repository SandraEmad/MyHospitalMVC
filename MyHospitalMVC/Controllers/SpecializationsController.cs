using MyHospitalMVC.Models;
using PagedList;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace MyHospitalMVC.Controllers
{
    [Authorize(Roles = RoleName.Admin)]
    public class SpecializationsController : BaseController
    {
        private const int PageSize = 5;

        // GET: Specializations
        public ActionResult Index(int? page)
        {
            var list = db.Specializations.OrderBy(s => s.Id);   
            return View(list.ToPagedList(page ?? 1, PageSize));
        }

        // GET: Specializations/Create
        public ActionResult Create()
        {
            return View();
        }

        // POST: Specializations/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Name")] Specialization specialization)
        {
            if (db.Specializations.Any(s => s.Name == specialization.Name))
                ModelState.AddModelError("Name", "This specialization already exists.");

            if (!ModelState.IsValid)
                return View(specialization);

            db.Specializations.Add(specialization);
            db.SaveChanges();

            TempData["Success"] = "Specialization added successfully.";
            return RedirectToAction("Index");
        }

        // GET: Specializations/Edit/5
        public ActionResult Edit(int? id)
        {
            Specialization specialization = id == null ? null : db.Specializations.Find(id);
            if (specialization == null)
            {
                TempData["Error"] = "Specialization not found.";
                return RedirectToAction("Index");
            }

            return View(specialization);
        }

        // POST: Specializations/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Id,Name")] Specialization specialization)
        {
            if (db.Specializations.Any(s => s.Name == specialization.Name && s.Id != specialization.Id))
                ModelState.AddModelError("Name", "This specialization already exists.");

            if (!ModelState.IsValid)
                return View(specialization);

            db.Entry(specialization).State = EntityState.Modified;
            db.SaveChanges();

            TempData["Success"] = "Specialization updated successfully.";
            return RedirectToAction("Index");
        }

        // POST: Specializations/Delete (AJAX)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Delete(int id)
        {
            Specialization specialization = db.Specializations.Find(id);
            if (specialization == null)
                return Json(new { success = false, message = "Specialization not found." });

            bool inUse = db.Doctors.Any(d => d.SpecializationId == id)
                      || db.Patients.Any(p => p.SpecializationId == id);
            if (inUse)
                return Json(new { success = false, message = "Cannot delete: doctors or patients use this specialization." });

            db.Specializations.Remove(specialization);
            db.SaveChanges();

            return Json(new { success = true, message = "Specialization deleted successfully." });
        }
    }
}
