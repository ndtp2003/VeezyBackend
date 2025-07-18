using System.Text.RegularExpressions;

namespace IdentityService.Application.Common
{
    public static class ValidationUtils
    {
        // Email validation using RFC 5322 standard
        private static readonly Regex EmailRegex = new Regex(
            @"^[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)*$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase
        );

        // Vietnamese phone number: starts with 0 or +84, followed by 9 digits
        private static readonly Regex PhoneRegex = new Regex(
            @"^(\+84|0)[1-9][0-9]{8}$",
            RegexOptions.Compiled
        );

        // Username: 3-30 characters, alphanumeric and underscores only
        private static readonly Regex UsernameRegex = new Regex(
            @"^[a-zA-Z0-9_]{3,30}$",
            RegexOptions.Compiled
        );

        // Full name: 2-50 characters, letters, spaces, and Vietnamese diacritics
        private static readonly Regex FullNameRegex = new Regex(
            @"^[\p{L}\s]{2,50}$",
            RegexOptions.Compiled
        );

        // Password: at least 8 characters, must contain uppercase, lowercase, number, and special character
        private static readonly Regex PasswordRegex = new Regex(
            @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{8,}$",
            RegexOptions.Compiled
        );

        public static (bool IsValid, string? ErrorMessage) ValidateEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return (false, "Email is required");

            if (email.Length > 254)
                return (false, "Email cannot exceed 254 characters");

            if (!EmailRegex.IsMatch(email))
                return (false, "Invalid email format");

            return (true, null);
        }

        public static (bool IsValid, string? ErrorMessage) ValidatePassword(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
                return (false, "Password is required");

            if (password.Length < 8)
                return (false, "Password must be at least 8 characters long");

            if (password.Length > 128)
                return (false, "Password cannot exceed 128 characters");

            if (!PasswordRegex.IsMatch(password))
                return (false, "Password must contain at least one uppercase letter, one lowercase letter, one number, and one special character (@$!%*?&)");

            return (true, null);
        }

        public static (bool IsValid, string? ErrorMessage) ValidatePhone(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
                return (true, null); // Phone is optional

            if (!PhoneRegex.IsMatch(phone))
                return (false, "Invalid Vietnamese phone number format. Please use format: 0xxxxxxxxx or +84xxxxxxxxx");

            return (true, null);
        }

        public static (bool IsValid, string? ErrorMessage) ValidateUsername(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return (false, "Username is required");

            if (!UsernameRegex.IsMatch(username))
                return (false, "Username must be 3-30 characters long and contain only letters, numbers, and underscores");

            return (true, null);
        }

        public static (bool IsValid, string? ErrorMessage) ValidateFullName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return (false, "Full name is required");

            if (!FullNameRegex.IsMatch(fullName))
                return (false, "Full name must be 2-50 characters long and contain only letters and spaces");

            return (true, null);
        }

        public static (bool IsValid, string? ErrorMessage) ValidateDateOfBirth(DateTime? dateOfBirth)
        {
            if (!dateOfBirth.HasValue)
                return (true, null); // Date of birth is optional

            var today = DateTime.Today;
            var age = today.Year - dateOfBirth.Value.Year;

            // Adjust age if birthday hasn't occurred this year
            if (dateOfBirth.Value.Date > today.AddYears(-age))
                age--;

            if (dateOfBirth.Value.Date > today)
                return (false, "Date of birth cannot be in the future");

            if (age < 13)
                return (false, "You must be at least 13 years old to register");

            if (age > 120)
                return (false, "Invalid date of birth");

            return (true, null);
        }

        // Comprehensive validation for registration
        public static List<string> ValidateRegistration(string username, string email, string password, string fullName, string? phone, DateTime? dateOfBirth)
        {
            var errors = new List<string>();

            var usernameValidation = ValidateUsername(username);
            if (!usernameValidation.IsValid)
                errors.Add(usernameValidation.ErrorMessage!);

            var emailValidation = ValidateEmail(email);
            if (!emailValidation.IsValid)
                errors.Add(emailValidation.ErrorMessage!);

            var passwordValidation = ValidatePassword(password);
            if (!passwordValidation.IsValid)
                errors.Add(passwordValidation.ErrorMessage!);

            var fullNameValidation = ValidateFullName(fullName);
            if (!fullNameValidation.IsValid)
                errors.Add(fullNameValidation.ErrorMessage!);

            var phoneValidation = ValidatePhone(phone);
            if (!phoneValidation.IsValid)
                errors.Add(phoneValidation.ErrorMessage!);

            var dobValidation = ValidateDateOfBirth(dateOfBirth);
            if (!dobValidation.IsValid)
                errors.Add(dobValidation.ErrorMessage!);

            return errors;
        }

        // Validation for profile updates (no username/password)
        public static List<string> ValidateProfileUpdate(string fullName, string email, string? phone, DateTime? dateOfBirth)
        {
            var errors = new List<string>();

            var fullNameValidation = ValidateFullName(fullName);
            //if (!fullNameValidation.IsValid)
            //    errors.Add(fullNameValidation.ErrorMessage!);

            var emailValidation = ValidateEmail(email);
            //if (!emailValidation.IsValid)
            //    errors.Add(emailValidation.ErrorMessage!);

            var phoneValidation = ValidatePhone(phone);
            if (!phoneValidation.IsValid)
                errors.Add(phoneValidation.ErrorMessage!);

            var dobValidation = ValidateDateOfBirth(dateOfBirth);
            if (!dobValidation.IsValid)
                errors.Add(dobValidation.ErrorMessage!);

            return errors;
        }
    }
} 