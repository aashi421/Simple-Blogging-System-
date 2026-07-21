using System.ComponentModel.DataAnnotations;

namespace BloggingSystem.Models.Dtos
{
    public class LoginDto
    {
        [Required(ErrorMessage = "Username or Email is required.")]
        public string UsernameOrEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        public string Password { get; set; } = string.Empty;
    }
}
