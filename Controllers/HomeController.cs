using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using StudyTracker.Web.Models;
using StudyTracker.Web.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace StudyTracker.Web.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly ApplicationDbContext _context;

    public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
    {
        _logger = logger;
        _context = context;
    }

    public IActionResult Index()
    {
        var userId = HttpContext.Session.GetInt32("UserId");
        var name   = HttpContext.Session.GetString("UserName");
        var email  = HttpContext.Session.GetString("Email");
        
        ViewBag.Username = string.IsNullOrWhiteSpace(name) ? "Користувач" : name;
        ViewBag.Email    = email ?? "";

        if (userId == null)
        {
            ViewBag.IsAuth = false;
            ViewBag.Username = null;
            ViewBag.Email = null;
            return View();
        }

        // профіль
        ViewBag.IsAuth   = true;
        ViewBag.Username = string.IsNullOrWhiteSpace(name) ? "Користувач" : name!;
        ViewBag.Email    = email ?? "";

        // статистика
        var uid = userId.Value;
        var total = _context.Events.Count(e => e.UserId == uid);
        var done  = _context.Events.Count(e => e.UserId == uid && e.IsDone);
        var next7 = _context.Events.Count(e => e.UserId == uid
                                            && e.EventDate.Date >= DateTime.Today
                                            && e.EventDate.Date <= DateTime.Today.AddDays(7));

        ViewBag.StatsTotal = total;
        ViewBag.StatsDone  = done;
        ViewBag.StatsNext7 = next7;

        // найближчі 5 подій
        var upcoming = _context.Events
            .Where(e => e.UserId == uid && e.EventDate >= DateTime.Today)
            .OrderBy(e => e.EventDate)
            .Select(e => new { e.Id, e.Title, e.Type, e.EventDate, e.IsDone })
            .Take(5)
            .ToList();

        ViewBag.Upcoming = upcoming;

        return View();  
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateName(string newName)
    {
        var userId = HttpContext.Session.GetInt32("UserId");
        if (userId == null) return RedirectToAction("Login", "Account");

        newName = (newName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(newName) || newName.Length < 2)
        {
            TempData["NameError"] = "Введіть коректне ім'я (мінімум 2 символи).";
            return RedirectToAction("Index");
        }

        var user = _context.Users.FirstOrDefault(u => u.Id == userId.Value);
        if (user == null) return RedirectToAction("Index");

        user.Username = newName; 

        _context.SaveChanges();

        // оновимо сесію, щоб у шапці/сторінці зразу відобразилось
        HttpContext.Session.SetString("UserName", newName);

        // пере-логін з новим ClaimTypes.Name
        // var claims = new List<Claim>
        // {
        //     new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        //     new Claim(ClaimTypes.Name, newName),
        //     new Claim(ClaimTypes.Email, user.Email ?? "")
        // };
        // var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        // await HttpContext.SignInAsync(
        //     CookieAuthenticationDefaults.AuthenticationScheme,
        //     new ClaimsPrincipal(identity)
        // );

        TempData["NameOk"] = "Ім'я оновлено.";
        return RedirectToAction("Index");
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
