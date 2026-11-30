using MyHospitalMVC.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;
using PagedList;
using System.Web.UI;


namespace MyHospitalMVC.Controllers
{
    [Authorize(Roles = RoleName.Admin)]
    public class PrescriptionController : BaseController
    {
        // GET: Prescription
        private const int PageSize = 5;
        public ActionResult Index(int? page)
        {
            var list = db.Prescriptions
                       .Include(p => p.Doctor)
                       .Include(p => p.Patient)
                       .OrderByDescending(p => p.Date)
                       .ToPagedList(page ?? 1, PageSize);
            return View(list);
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
        public ActionResult Details(int id)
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
        public void ExportPrescriptions(int? doctorId)
        {
            var query = db.Prescriptions
                          .Include(p => p.Doctor)
                          .Include(p => p.Patient)
                          .AsQueryable();

            if (doctorId.HasValue)
                query = query.Where(p => p.DoctorId == doctorId.Value);

            var data = query.OrderByDescending(p => p.Date)
                            .ToList()
                            .Select(p => new
                            {
                                Code = p.Code,
                                Date = p.Date.ToString("yyyy-MM-dd"),
                                Doctor = p.Doctor.Name,
                                Patient = p.Patient.Name,
                                Diagnosis = p.Diagnosis,
                                Medicines = p.Medicines,
                                Notes = p.Notes
                            })
                            .ToList();

            ExportToExcel(data, "Prescriptions");
        }
    }
}