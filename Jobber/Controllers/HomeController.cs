using Jobber.Data;
using Microsoft.AspNetCore.Mvc;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public IActionResult Index()
    {
        var jobs = _context.Jobs.ToList();
        ViewBag.Categories = _context.Jobs.Select(j => j.Category).Distinct().ToList();
        return View(jobs);
    }

    public IActionResult Search(string category)
    {
        var results = string.IsNullOrEmpty(category)
            ? _context.Jobs.ToList()
            : _context.Jobs.Where(j => j.Category == category).ToList();

        ViewBag.Categories = _context.Jobs.Select(j => j.Category).Distinct().ToList();
        return View("Index", results);
    }

    public IActionResult Privacy()
    {
        return View();
    }
}