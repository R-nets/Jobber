using Jobber.Data;
using Jobber.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using X.PagedList;
using X.PagedList.Extensions;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public int CreatedAt { get; private set; }

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    // category list
    private static List<string> GetStaticCategories()
    {
        return new List<string>
        {
            "All", //"All Categories"
            "Healthcare", "Engineering", "IT", "Education", "Legal", "Management", "Finance",
            "Human Resources", "Marketing", "Sales", "Construction", "Manufacturing", "Transportation",
            "Design", "Media", "Entertainment", "Advertising", "Administration", "Customer Service",
            "Facilities Maintenance", "Food & Beverage", "Tourism Travel", "Retail", "Government",
            "Nonprofit", "Military Defense"
        };
    }

    // Home page
    public IActionResult Index(int? page)
    {
        int pageSize = 5;
        int pageNumber = page ?? 1;

        var jobs = _context.Jobs
            .Include(j => j.Files)
            .OrderByDescending(j => j.CreatedAt)
            .ToPagedList(pageNumber, pageSize);

        ViewBag.Categories = GetStaticCategories();
        return View(jobs);
    }

    // Privacy page
    public IActionResult Privacy()
    {
        return View();
    }

    // Create job form
    [HttpGet]
    public IActionResult Create()
    {
        ViewBag.Categories = new SelectList(GetStaticCategories()); // dropdown
        return View();
    }

    //Submit new job
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Job job, List<IFormFile> Photos)
    {
        if (ModelState.IsValid)
        {
            _context.Jobs.Add(job);
            await _context.SaveChangesAsync();

            // photo uploads
            if (Photos != null && Photos.Count > 0)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");

                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                foreach (var photo in Photos)
                {
                    if (photo.Length > 0)
                    {
                        var filePath = Path.Combine(uploadsFolder, photo.FileName);

                       using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await photo.CopyToAsync(stream);
                        }

                    }
                }
            }

            return RedirectToAction("Index");
        }

        //re-set category 
        ViewBag.Categories = new SelectList(GetStaticCategories());
        return View(job);
    }
}