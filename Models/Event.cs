using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StudyTracker.Web.Models
{
    public class Event
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public User User { get; set; } = null!;
        public string Title { get; set; } = null!; // Назва події
        public string Subject { get; set; } = null!; // Предмет або курс
        public string Type { get; set; } = null!; // Екзамен, Залік, Дедлайн...
        public DateTime EventDate { get; set; }
        public string? Note { get; set; }
        public bool IsDone { get; set; }
    }
}
