using Microsoft.AspNetCore.Identity;

namespace Jobber.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string ContactNumber { get; set; } = string.Empty;
    }
}
