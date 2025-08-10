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
    public class JobsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment env
    ) : Controller
    {
        private readonly ApplicationDbContext _context = context;
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly IWebHostEnvironment _env = env;

        private static List<string> GetStaticCategories()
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

            var query = _context.Jobs
                .Include(j => j.Files)
                .AsQueryable();

            if (!string.IsNullOrEmpty(category) && category != "All")
            {
                query = query.Where(j => j.Category == category);
            }

            var pagedJobs = query.OrderByDescending(j => j.CreatedAt)
                .ToPagedList(pageNumber, pageSize);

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
        public async Task<IActionResult> Create(Job job, IFormFile? imageFile, IFormFile? documentFile)
        {
            if (ModelState.IsValid)
            {
                job.CreatedById = _userManager.GetUserId(User);
                job.CreatedAt = DateTime.Now;

                if (imageFile != null && imageFile.Length > 0)
                {
                    using var ms = new MemoryStream();
                    await imageFile.CopyToAsync(ms);
                    job.ImageData = ms.ToArray();
                    job.ImageMimeType = imageFile.ContentType;
                }


                if (documentFile != null && documentFile.Length > 0)
                {
                    using var ms = new MemoryStream();
                    await documentFile.CopyToAsync(ms);
                    job.DocumentData = ms.ToArray();
                    job.DocumentMimeType = documentFile.ContentType;
                }

                _context.Add(job);
                await _context.SaveChangesAsync();

                return RedirectToAction("Dashboard", "HR");
            }

            return View(job);
        }

        [HttpGet]
        public IActionResult Image(int id)
        {
            var job = _context.Jobs.Find(id);
            if (job?.ImageData == null || job.ImageMimeType == null)
                return NotFound();

            return File(job.ImageData, job.ImageMimeType);
        }

        [HttpGet]
        public IActionResult Document(int id)
        {
            var job = _context.Jobs.Find(id);
            if (job?.DocumentData == null || job.DocumentMimeType == null)
                return NotFound();

            return File(job.DocumentData, job.DocumentMimeType);
        }

        // POST: Jobs/Apply
        [Authorize(Roles = "JobSeeker, HR, Admin")]
        [HttpPost]
        public async Task<IActionResult> Apply(int jobId, string description, IFormFile resumeFile)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null || resumeFile == null || resumeFile.Length == 0)
                return BadRequest();

            using var memoryStream = new MemoryStream();
            await resumeFile.CopyToAsync(memoryStream);

            var application = new JobApplication
            {
                JobId = jobId,
                UserId = user.Id,
                Description = description,
                ResumeData = memoryStream.ToArray(),
                ResumeMimeType = resumeFile.ContentType
            };

            _context.JobApplications.Add(application);
            await _context.SaveChangesAsync();

            TempData["ApplySuccess"] = "Your application has been submitted successfully.";
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Resume(int id)
        {
            var application = _context.JobApplications.Find(id);
            if (application == null || application.ResumeData == null || application.ResumeMimeType == null)
                return NotFound();

            return File(application.ResumeData, application.ResumeMimeType, "resume");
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

            if (outdatedApps.Count > 0)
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
            if (string.IsNullOrWhiteSpace(job.JobType))
            {
                ModelState.AddModelError("JobType", "Job Type is required.");
            }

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

            List<int> likedJobIds = new List<int>();

            if (User.Identity?.IsAuthenticated == true)
            {
                var userId = _userManager.GetUserId(User);
                likedJobIds = _context.LikedJobs
                                .Where(l => l.UserId == userId)
                                .Select(l => l.JobId)
                                .ToList();
            }

            ViewBag.Categories = GetStaticCategories();
            ViewBag.LikedJobIds = likedJobIds;

            return View(jobs);
        }

        public IActionResult Details(int id)
        {
            var job = _context.Jobs
                .Include(j => j.Files)
                .Include(j => j.CreatedBy)
                .FirstOrDefault(j => j.Id == id);

            if (job == null) return NotFound();

            return View(job);
        }

        public async Task<IActionResult> PartialDetails(int id)
        {
            var job = await _context.Jobs.FirstOrDefaultAsync(j => j.Id == id);
            if (job == null) return NotFound();

            return PartialView("_JobDetailPartial", job);
        }

        // Like page
        [HttpPost]
        public async Task<IActionResult> ToggleLike(int jobId)
        {
            if (User?.Identity?.IsAuthenticated != true)
            {
                return Json(new { success = false, requireLogin = true });
            }

            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Json(new { success = false, requireLogin = true });
            }

            var liked = _context.LikedJobs
                ?.FirstOrDefault(l => l.UserId == userId && l.JobId == jobId);

            if (liked != null)
            {
                if (_context.LikedJobs != null)
                {
                    _context.LikedJobs.Remove(liked);
                }
                await _context.SaveChangesAsync();
                return Json(new { success = true, liked = false });
            }
            else
            {
                if (_context.LikedJobs != null)
                {
                    _context.LikedJobs.Add(new LikedJob { UserId = userId!, JobId = jobId });
                }
                await _context.SaveChangesAsync();
                return Json(new { success = true, liked = true });
            }
        }

        public IActionResult Liked()
        {
            if (User?.Identity?.IsAuthenticated != true)
            {
                return RedirectToAction("Login", "Account", new { returnUrl = "/Jobs/Liked" });
            }

            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "Account", new { returnUrl = "/Jobs/Liked" });
            }

            var likedJobs = _context.LikedJobs
                .Where(l => l.UserId == userId)
                .Select(l => l.Job!)
                .Where(j => j != null)
                .ToList();

            return View(likedJobs);
        }
    }
}
