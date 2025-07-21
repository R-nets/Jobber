using System.ComponentModel.DataAnnotations;

namespace Jobber.ViewModels
{
    public class RegisterViewModel
    {
        [Required]
        [Display(Name = "Register As")]
        public string Role { get; set; } = string.Empty;

        [Required]
        public string UserName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Contact Number")]
        [RegularExpression(@"^\+?\d{5,15}$", ErrorMessage = "Enter a valid phone number with country code, e.g. +6598765432")]
        public string ContactNumber { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required, DataType(DataType.Password), Compare("Password")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class LoginViewModel
    {
        //[Required]
        //[Display(Name = "Login As")]
        //public string Role { get; set; } = string.Empty;
        
        [Required]
        public string UserName { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
    }
}