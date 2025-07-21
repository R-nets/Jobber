using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Jobber.Models;

namespace Jobber.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Job> Jobs { get; set; } = null!;

        public DbSet<JobFile> JobFiles { get; set; } = null!;

        public DbSet<JobApplication> JobApplications { get; set; } = null!;

        public DbSet<UserMessage> UserMessages { get; set; } = null!;

    }

}
