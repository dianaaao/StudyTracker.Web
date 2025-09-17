using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace StudyTracker.Web.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;
        public ICollection<Event>? Events { get; set; }
    }
}
