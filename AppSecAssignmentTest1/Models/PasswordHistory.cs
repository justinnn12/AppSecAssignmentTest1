using System;

namespace AppSecAssignmentTest1.Models
{
    public class PasswordHistory
    {
        public int Id { get; set; }
        public string UserId { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
    }
}