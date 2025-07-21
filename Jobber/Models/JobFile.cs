namespace Jobber.Models
{
    public class JobFile
    {
        public int Id { get; set; }
        public string FilePath { get; set; } = string.Empty;
        public string FileType { get; set; } = string.Empty;
        public int JobId { get; set; }
        public Job Job { get; set; } = null!;
    }
}