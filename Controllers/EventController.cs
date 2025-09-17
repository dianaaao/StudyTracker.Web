using Microsoft.AspNetCore.Mvc;
using StudyTracker.Web.Data;
using StudyTracker.Web.Models;
using System.Linq;
using Microsoft.EntityFrameworkCore;


namespace StudyTracker.Web.Controllers
{
    public class EventController : Controller
    {
        private readonly ApplicationDbContext _context;

        public EventController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Показати всі події користувача
        public IActionResult Index(string type, bool? done, DateTime? date, string search)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            var events = _context.Events.Where(e => e.UserId == userId);

            if (!string.IsNullOrEmpty(type))
                events = events.Where(e => e.Type == type);
            if (done.HasValue)
                events = events.Where(e => e.IsDone == done.Value);
            if (date.HasValue)
                events = events.Where(e => e.EventDate.Date == date.Value.Date);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var lower = search.ToLower();
                events = events.Where(e => e.Title.ToLower().Contains(lower) || e.Subject.ToLower().Contains(lower));
            }

            var result = events.OrderBy(e => e.EventDate).ToList();
            return View(result);
        }

        // GET: форма для створення
        public IActionResult Create(DateTime? date)
        {
            var model = new Event
            {
                EventDate = date?.Date ?? DateTime.Today
            };
            return View(model);
        }

        // POST: збереження нової події
        [HttpPost]
        [ValidateAntiForgeryToken] 
        public IActionResult Create(Event model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            model.UserId = userId.Value;
            _context.Events.Add(model);
            _context.SaveChanges();

            return RedirectToAction("Index");
        }
        // GET: /Event/Edit/5 – показати форму редагування
        public IActionResult Edit(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            // Безпека: редагує тільки власник
            var ev = _context.Events.FirstOrDefault(e => e.Id == id && e.UserId == userId);
            if (ev == null) return NotFound();
            return View(ev);
        }

        // POST: /Event/Edit – зберегти зміни
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, Event model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");
            if (id != model.Id) return BadRequest();

            // ⚠️ Якщо в Event є обов'язкові поля, які не постяться (наприклад, UserId), приберемо їх із ModelState, щоб не валили валідацію.
            ModelState.Remove(nameof(Event.UserId));

            if (!ModelState.IsValid)
                return View(model);

            // знаходимо подію за id з URL
            var ev = _context.Events.FirstOrDefault(e => e.Id == id && e.UserId == userId);
            if (ev == null)
                return NotFound();

            // оновлюємо поля
            // ev.Title     = model.Title?.Trim();
            // ev.Subject   = model.Subject?.Trim();
            // ev.Type      = model.Type?.Trim();
            if (!string.IsNullOrWhiteSpace(model.Title))   ev.Title   = model.Title.Trim();
            if (!string.IsNullOrWhiteSpace(model.Subject)) ev.Subject = model.Subject.Trim();
            if (!string.IsNullOrWhiteSpace(model.Type))    ev.Type    = model.Type.Trim();
            ev.EventDate = model.EventDate;
            // ev.Note      = model.Note;
            ev.Note = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim();
            ev.IsDone    = model.IsDone;

            _context.SaveChanges(); // зберігаємо зміни в базі
            return RedirectToAction("Index");
        }


        // POST: /Event/Delete/5 – видалити подію
        [HttpPost]
        public IActionResult Delete(int id)
        {
            var ev = _context.Events.FirstOrDefault(e => e.Id == id);
            if (ev != null)
            {
                _context.Events.Remove(ev);
                _context.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        // POST: /Event/ToggleStatus/5 – переключити статус (виконано/не виконано)
        [HttpPost]
        public IActionResult ToggleStatus(int id)
        {
            var ev = _context.Events.FirstOrDefault(e => e.Id == id);
            if (ev != null)
            {
                ev.IsDone = !ev.IsDone;
                _context.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        // GET: /Event/GetEvents – список подій у форматі, що очікує FullCalendar
        [HttpGet]
        public IActionResult GetEvents()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return Json(Array.Empty<object>());
            
            // 1) Тільки те, що EF може віддати з БД (жодних Url/ColorFor/ToString з форматами)
            var data = _context.Events
                .AsNoTracking()
                .Where(e => e.UserId == userId)
                .Select(e => new
                {
                    e.Id,
                    e.Title,
                    e.EventDate,
                    e.Type,
                    e.Subject,
                    e.Note
                })
                .ToList();

            // 2) Клієнтська проєкція (у пам'яті): колір, URL, формат дати
            var events = data.Select(e => new
            {
                id = e.Id,
                title = e.Title,
                // якщо це події без часу — рік-місяць-день; якщо з часом — краще ISO 8601 "s"
                start = e.EventDate.ToString("yyyy-MM-dd"),
                color = ColorFor(e.Type),
                url = Url.Action("Details", "Event", new { id = e.Id }),
                extendedProps = new
                {
                    subject = e.Subject,
                    type = e.Type,
                    note = e.Note
                }
            }).ToList();

            return Json(events);
        }

        public IActionResult Calendar()
        {
            return View();
        }

        // GET: /Event/Details/5
        public IActionResult Details(int id)
        {
            var ev = _context.Events.FirstOrDefault(e => e.Id == id);
            if (ev == null) return NotFound();
            return View(ev);
        }

        // Колір для типу події 
        private static string ColorFor(string type) => type switch
        {
            "Екзамен"            => "#f06292", // рожевий
            "Іспит"              => "#ef5350", // червоний
            "Практична робота"   => "#42a5f5", // синій
            "Контрольна робота"  => "#ab47bc", // фіолетовий
            "Реферат"            => "#26a69a", // бірюзовий
            "Проект"             => "#ffa726", // помаранчевий
            "Дедлайн"            => "#ff7043", // темно-помаранчевий
            "Залік"              => "#66bb6a", // зелений
            _                    => "#90a4ae"  // сірий (Інше)
        };

    }
}
