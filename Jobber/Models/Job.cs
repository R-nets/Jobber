using Microsoft.AspNetCore.Builder;
using System.ComponentModel.DataAnnotations.Schema;

namespace Jobber.Models
{
    public class Job
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? CareerAspects { get; set; }
        public decimal? Salary { get; set; }

        public string? ImagePath { get; set; }
        public string? DocumentPath { get; set; }

        public ICollection<JobFile>? Files { get; set; }

        public List<JobApplication> Applications { get; set; } = new();
        
        //For HRs
        public string? CreatedById { get; set; }
        [ForeignKey("CreatedById")]
        public ApplicationUser? CreatedBy { get; set; }
    }
}