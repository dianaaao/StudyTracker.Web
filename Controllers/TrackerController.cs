using Microsoft.AspNetCore.Mvc;
using StudyTracker.Web.Data;
using StudyTracker.Web.Models;
using System.Linq;

namespace StudyTracker.Web.Controllers
{
    public class TrackerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TrackerController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Список звичок для поточного користувача
        public IActionResult Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var habits = _context.Habits
                .Where(h => h.UserId == userId)
                .ToList();

            return View(habits);
        }

        // GET: створення нової звички
        public IActionResult Create()
        {
            return View();
        }

        // POST: створення нової звички
        [HttpPost]
        public IActionResult Create(string name)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var habit = new Habit
            {
                Name = name,
                UserId = userId.Value
            };

            _context.Habits.Add(habit);
            _context.SaveChanges();

            return RedirectToAction("Index");
        }

        // (За бажанням) метод для переключення виконання дня
        [HttpPost]
        public IActionResult Toggle(int id, string day)
        {
            var habit = _context.Habits.Find(id);
            if (habit == null) return NotFound();

            switch (day)
            {
                case "Mon": habit.Monday = !habit.Monday; break;
                case "Tue": habit.Tuesday = !habit.Tuesday; break;
                case "Wed": habit.Wednesday = !habit.Wednesday; break;
                case "Thu": habit.Thursday = !habit.Thursday; break;
                case "Fri": habit.Friday = !habit.Friday; break;
                case "Sat": habit.Saturday = !habit.Saturday; break;
                case "Sun": habit.Sunday = !habit.Sunday; break;
            }

            _context.SaveChanges();
            return RedirectToAction("Index");
        }
        
        // Метод для видалення звичок
        [HttpPost]
        public IActionResult Delete(int id)
        {
            var habit = _context.Habits.Find(id);
            if (habit != null)
            {
                _context.Habits.Remove(habit);
                _context.SaveChanges();
            }
            return RedirectToAction("Index");
        }

    }
}

