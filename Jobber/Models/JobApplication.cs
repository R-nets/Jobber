using Jobber.Models;
using System.ComponentModel.DataAnnotations;

public class JobApplication
{
    public int Id { get; set; }
    public int JobId { get; set; }
    public Job Job { get; set; } = null!;
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    public string ResumePath { get; set; } = string.Empty;
    public byte[]? ResumeData { get; set; }       
    public string? ResumeMimeType { get; set; }

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; } = DateTime.Now;

    public bool IsViewed { get; set; } = false;
}