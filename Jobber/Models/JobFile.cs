namespace Jobber.Models
{
    public class JobFile
    {
        public int Id { get; set; }
        public required string FileType { get; set; }
        public string? FilePath { get; set; }
        public byte[]? FileData { get; set; }
        public string? FileMimeType { get; set; }
        public int JobId { get; set; }
        public Job Job { get; set; } = null!;
    }
}