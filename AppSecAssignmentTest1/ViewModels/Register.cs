//using System.ComponentModel.DataAnnotations;

//public class Register
//{
//    [Required]
//    [StringLength(50)]
//    public string FirstName { get; set; }

//    [Required]
//    [StringLength(50)]
//    public string LastName { get; set; }

//    [Required]
//    [CreditCard]   // built-in validation
//    public string CreditCardNo { get; set; }

//    [Required]
//    [Phone]        // built-in validation
//    public string MobileNo { get; set; }

//    [Required]
//    public string BillingAddress { get; set; }

//    [Required]
//    public string ShippingAddress { get; set; }

//    [Required]
//    [DataType(DataType.EmailAddress)]
//    public string Email { get; set; }

//    [Required]
//    [DataType(DataType.Password)]
//    [StringLength(100, MinimumLength = 12, ErrorMessage = "Password must be at least 12 characters.")]
//    [RegularExpression(
//        @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{12,}$",
//        ErrorMessage = "Password must include uppercase, lowercase, number, and special character."
//    )]
//    public string Password { get; set; }

//    [Required]
//    [DataType(DataType.Password)]
//    [Compare(nameof(Password), ErrorMessage = "Password and confirmation password does not match")]


//    public string ConfirmPassword { get; set; }


//    [DataType(DataType.Upload)]
//    public IFormFile Photo { get; set; }
//}

using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace AppSecAssignmentTest1.ViewModels
{
    public class Register
    {
        [Required]
        [StringLength(50)]
        public string FirstName { get; set; }

        [Required]
        [StringLength(50)]
        public string LastName { get; set; }

        [Required]
        [CreditCard(ErrorMessage = "Invalid credit card format")]
        public string CreditCardNo { get; set; }

        [Required]
        [Phone(ErrorMessage = "Invalid phone number format")]
        public string MobileNo { get; set; }

        [Required]
        public string BillingAddress { get; set; }

        [Required]
        public string ShippingAddress { get; set; }

        [Required]
        [DataType(DataType.EmailAddress)]
        [EmailAddress(ErrorMessage = "Invalid email address")]
        public string Email { get; set; }

        [Required]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 12, ErrorMessage = "Password must be at least 12 characters.")]
        [RegularExpression(
            @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{12,}$",
            ErrorMessage = "Password must include uppercase, lowercase, number, and special character."
        )]
        public string Password { get; set; }

        [Required]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Password and confirmation password do not match")]
        public string ConfirmPassword { get; set; }

        [Required(ErrorMessage = "Photo is required")]
        [DataType(DataType.Upload)]
        public IFormFile Photo { get; set; }
    }

    // Custom validation attribute for JPG only
    public class JpgOnlyAttribute : ValidationAttribute
    {
        protected override ValidationResult IsValid(object value, ValidationContext validationContext)
        {
            var file = value as IFormFile;

            if (file == null)
                return new ValidationResult("Photo is required");

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (extension != ".jpg" && extension != ".jpeg")
            {
                return new ValidationResult("Only JPG files are allowed");
            }

            // Optional: Check file signature (magic numbers) for additional security
            using (var stream = file.OpenReadStream())
            {
                var header = new byte[2];
                stream.Read(header, 0, 2);

                // JPG magic numbers: FF D8
                if (header[0] != 0xFF || header[1] != 0xD8)
                {
                    return new ValidationResult("File is not a valid JPG image");
                }
            }

            return ValidationResult.Success;
        }
    }
}