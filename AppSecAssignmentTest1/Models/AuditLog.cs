using System.ComponentModel.DataAnnotations;

namespace AppSecAssignmentTest1.Models
{
    public class AuditLog
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserEmail { get; set; }

        [Required]
        public string Activity { get; set; }

        [Required]
        public DateTime Timestamp { get; set; }

        public string IpAddress { get; set; }

        public string UserAgent { get; set; }

        public bool IsSuccessful { get; set; }

        public string AdditionalInfo { get; set; }
    }
}