using Jobber.Data;
using Jobber.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using X.PagedList;
using X.PagedList.Extensions;

namespace Jobber.Controllers
{
    public class JobsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public JobsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        private List<string> GetStaticCategories()
        {
            return new List<string>
            {
                "All", "Healthcare", "Engineering", "IT", "Education", "Legal", "Management", "Finance",
                "Human Resources", "Marketing", "Sales", "Construction", "Manufacturing", "Transportation",
                "Design", "Media", "Entertainment", "Advertising", "Administration", "Customer Service",
                "Facilities Maintenance", "Food & Beverage", "Tourism Travel", "Retail", "Government",
                "Nonprofit", "Military Defense"
            };
        }

        // GET: Jobs
        public IActionResult Search(string category, int? page)
        {
            int pageSize = 5;
            int pageNumber = page ?? 1;

            var query = _context.Jobs.Include(j => j.Files).AsQueryable();

            if (!string.IsNullOrEmpty(category) && category != "All")
            {
                query = query.Where(j => j.Category == category);
            }

            var pagedJobs = query.OrderByDescending(j => j.Id).ToPagedList(pageNumber, pageSize);

            ViewBag.Categories = GetStaticCategories();
            ViewBag.SelectedCategory = category;

            return View("Search", pagedJobs);
        }

        [Authorize(Roles = "Admin,HR")]
        [HttpGet]
        public IActionResult Create()
        {
            ViewBag.Categories = new SelectList(GetStaticCategories());
            return View();
        }

        // POST: Jobs/Delete
        [Authorize(Roles = "Admin,HR")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var job = await _context.Jobs.FindAsync(id);
            if (job == null)
                return NotFound();

            _context.Jobs.Remove(job);
            await _context.SaveChangesAsync();
            return RedirectToAction("Search");
        }

        // GET: Jobs/Edit
        [Authorize(Roles = "HR")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var job = await _context.Jobs.Include(j => j.Files).FirstOrDefaultAsync(j => j.Id == id);
            if (job == null || job.CreatedById != _userManager.GetUserId(User))
                return NotFound();

            ViewBag.Categories = new SelectList(GetStaticCategories(), job.Category);
            return View("~/Views/Jobs/Edit.cshtml", job);
        }

        // POST: Jobs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Job job, List<IFormFile> UploadedFiles)
        {
            if (ModelState.IsValid)
            {
                job.CreatedById = _userManager.GetUserId(User);
                _context.Jobs.Add(job);
                await _context.SaveChangesAsync();

                if (UploadedFiles != null && UploadedFiles.Count > 0)
                {
                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");
                    if (!Directory.Exists(uploadsFolder))
                        Directory.CreateDirectory(uploadsFolder);

                    foreach (var file in UploadedFiles)
                    {
                        var ext = Path.GetExtension(file.FileName).ToLower();
                        string type = (ext == ".jpg" || ext == ".png" || ext == ".jpeg") ? "image" : "document";

                        var fileName = $"{Guid.NewGuid()}{ext}";
                        var path = Path.Combine(uploadsFolder, fileName);

                        using (var stream = new FileStream(path, FileMode.Create))
                        {
                            await file.CopyToAsync(stream);
                        }

                        var jobFile = new JobFile
                        {
                            FilePath = "/uploads/" + fileName,
                            FileType = type,
                            JobId = job.Id
                        };
                        _context.Add(jobFile);
                    }

                    await _context.SaveChangesAsync();
                }

                return RedirectToAction("Dashboard", "HR");
            }

            ViewBag.Categories = new SelectList(GetStaticCategories(), job.Category);
            return View(job);
        }

        // POST: Jobs/Apply
        [Authorize(Roles = "JobSeeker, HR, Admin")]
        [HttpPost]
        public async Task<IActionResult> Apply(int jobId, string description, IFormFile resumeFile)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null || resumeFile == null || resumeFile.Length == 0)
                return BadRequest();

            var uploads = Path.Combine(_env.WebRootPath, "resumes");
            if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);
            var fileName = Guid.NewGuid() + Path.GetExtension(resumeFile.FileName);
            var filePath = Path.Combine(uploads, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await resumeFile.CopyToAsync(stream);
            }

            var application = new JobApplication
            {
                JobId = jobId,
                UserId = user.Id,
                ResumePath = "/resumes/" + fileName,
                Description = description
            };

            _context.JobApplications.Add(application);
            await _context.SaveChangesAsync();

            TempData["ApplySuccess"] = "Your application has been submitted successfully.";
            return RedirectToAction("Index", "Home");
        }

        // GET: Jobs/Applicants/
        [Authorize(Roles = "HR")]
        public IActionResult Applicants(int id, int? page)
        {
            int pageSize = 5;
            int pageNumber = page ?? 1;

            var allApplications = _context.JobApplications
                .Where(a => a.JobId == id)
                .Include(a => a.User)
                .OrderByDescending(a => a.SubmittedAt);

            var pagedApps = allApplications.ToPagedList(pageNumber, pageSize);

            var newCount = allApplications.Count(a => !a.IsViewed);
            var staleCount = allApplications.Count(a => a.SubmittedAt < DateTime.Now.AddDays(-7));

            ViewBag.NewApplicants = newCount;
            ViewBag.StaleApplicants = staleCount;
            ViewBag.JobId = id;

            return View(pagedApps);
        }

        [Authorize(Roles = "HR")]
        [HttpPost]
        public async Task<IActionResult> MarkAsViewed(int id)
        {
            var application = await _context.JobApplications.FindAsync(id);
            if (application != null)
            {
                application.IsViewed = true;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Applicants", new { id = application?.JobId });
        }

        [Authorize(Roles = "HR")]
        [HttpPost]
        public async Task<IActionResult> DeleteApplication(int id)
        {
            var application = await _context.JobApplications.FindAsync(id);
            if (application != null)
            {
                int jobId = application.JobId;
                _context.JobApplications.Remove(application);
                await _context.SaveChangesAsync();
                return RedirectToAction("Applicants", new { id = jobId });
            }
            return NotFound();
        }

        [Authorize(Roles = "HR,Admin")]
        [HttpPost]
        public async Task<IActionResult> CleanOldApplications()
        {
            var threshold = DateTime.Now.AddDays(-7);
            var outdatedApps = _context.JobApplications
                .Where(a => a.SubmittedAt < threshold)
                .ToList();

            if (outdatedApps.Any())
            {
                _context.JobApplications.RemoveRange(outdatedApps);
                await _context.SaveChangesAsync();
                TempData["Message"] = $"{outdatedApps.Count} outdated application(s) deleted.";
            }
            else
            {
                TempData["Message"] = "No outdated applications to delete.";
            }

            return RedirectToAction("Dashboard", "HR");
        }

        // POST: Jobs/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Job job, List<IFormFile> UploadedFiles)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = new SelectList(GetStaticCategories(), job.Category);
                return View("~/Views/Jobs/Edit.cshtml", job);
            }

            var existingJob = await _context.Jobs.Include(j => j.Files).FirstOrDefaultAsync(j => j.Id == job.Id);
            if (existingJob == null || existingJob.CreatedById != _userManager.GetUserId(User))
                return NotFound();

            existingJob.Title = job.Title;
            existingJob.Category = job.Category;
            existingJob.Description = job.Description;
            existingJob.CareerAspects = job.CareerAspects;
            existingJob.Salary = job.Salary;

            if (UploadedFiles != null && UploadedFiles.Count > 0)
            {
                var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                foreach (var file in UploadedFiles)
                {
                    var ext = Path.GetExtension(file.FileName).ToLower();
                    string type = (ext == ".jpg" || ext == ".png" || ext == ".jpeg") ? "image" : "document";

                    var fileName = $"{Guid.NewGuid()}{ext}";
                    var path = Path.Combine(uploadsFolder, fileName);

                    using (var stream = new FileStream(path, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }

                    var jobFile = new JobFile
                    {
                        FilePath = "/uploads/" + fileName,
                        FileType = type,
                        JobId = job.Id
                    };
                    _context.JobFiles.Add(jobFile);
                }
            }

            await _context.SaveChangesAsync();
            TempData["Message"] = "Job updated successfully!";
            return RedirectToAction("Dashboard", "HR");
        }

        [Authorize(Roles = "HR")]
        [HttpPost]
        public async Task<IActionResult> DeleteFile(int fileId, int jobId)
        {
            var file = await _context.JobFiles.FindAsync(fileId);
            if (file != null)
            {
                _context.JobFiles.Remove(file);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Edit", new { id = jobId });
        }

        public IActionResult Index(int? page)
        {
            int pageSize = 6;
            int pageNumber = page ?? 1;

            var jobs = _context.Jobs
                .Include(j => j.Files)
                .OrderByDescending(j => j.Id)
                .ToPagedList(pageNumber, pageSize);

            ViewBag.Categories = GetStaticCategories();
            return View(jobs);
        }
    }
}
