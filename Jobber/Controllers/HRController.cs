using Jobber.Data;
using Jobber.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Jobber.Controllers
{

    [Authorize(Roles = "HR")]
    public class HRController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public HRController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        
        public async Task<IActionResult> Dashboard()
        {
            var userId = _userManager.GetUserId(User);

            var jobs = await _context.Jobs
                .Where(j => j.CreatedById == userId)
                .Include(j => j.Files)
                .Include(j => j.Applications)
                .ThenInclude(a => a.User)
                .ToListAsync();

            var newApplicants = jobs.SelectMany(j => j.Applications)
                .Where(a => !a.IsViewed).ToList();

            var outdatedApplicants = jobs.SelectMany(j => j.Applications)
                .Where(a => a.SubmittedAt < DateTime.Now.AddDays(-1)).ToList();

            TempData["NewApplicantReminder"] = newApplicants.Count > 0
                ? $"You have {newApplicants.Count} new applicant(s) not yet viewed."
                : null;

            TempData["OldApplicantReminder"] = outdatedApplicants.Count > 0
                ? $"There are {outdatedApplicants.Count} applicant(s) over 1 day old."
                : null;

            return View(jobs);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var job = await _context.Jobs.FindAsync(id);
            if (job == null)
                return NotFound();

            _context.Jobs.Remove(job);
            await _context.SaveChangesAsync();
            return RedirectToAction("Dashboard", "HR");
        }
    }
}
