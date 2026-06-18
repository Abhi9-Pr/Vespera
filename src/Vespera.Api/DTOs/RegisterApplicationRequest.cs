using System.ComponentModel.DataAnnotations;

namespace Vespera.Api.DTOs
{
    public class RegisterApplicationRequest
    {
        [Required]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Application name must be between 2 and 100 characters.")]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(100, ErrorMessage = "Category name cannot exceed 100 characters.")]
        public string Category { get; set; } = string.Empty;
    }
}