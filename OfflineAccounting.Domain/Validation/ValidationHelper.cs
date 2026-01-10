using System.Text.RegularExpressions;

namespace OfflineAccounting.Domain.Validation
{
    /// <summary>
    /// Validation helpers for common business data formats
    /// </summary>
    public static class ValidationHelper
    {
        // GSTIN format: 2 digits state code + 10 alphanumeric PAN + 1 entity code + 1 "Z" + 1 checksum
        private static readonly Regex GstinPattern = new Regex(
            @"^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z]{1}[1-9A-Z]{1}Z[0-9A-Z]{1}$",
            RegexOptions.Compiled);

        // PAN format: 5 letters + 4 digits + 1 letter
        private static readonly Regex PanPattern = new Regex(
            @"^[A-Z]{5}[0-9]{4}[A-Z]{1}$",
            RegexOptions.Compiled);

        // Basic email pattern
        private static readonly Regex EmailPattern = new Regex(
            @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // Indian phone: 10 digits, optionally starting with +91
        private static readonly Regex PhonePattern = new Regex(
            @"^(\+91)?[6-9]\d{9}$",
            RegexOptions.Compiled);

        /// <summary>
        /// Validates GSTIN format (15 character alphanumeric)
        /// </summary>
        public static bool IsValidGstin(string? gstin)
        {
            if (string.IsNullOrWhiteSpace(gstin)) return true; // Optional field
            return GstinPattern.IsMatch(gstin.ToUpperInvariant());
        }

        /// <summary>
        /// Validates PAN format (10 character alphanumeric)
        /// </summary>
        public static bool IsValidPan(string? pan)
        {
            if (string.IsNullOrWhiteSpace(pan)) return true; // Optional field
            return PanPattern.IsMatch(pan.ToUpperInvariant());
        }

        /// <summary>
        /// Validates email format
        /// </summary>
        public static bool IsValidEmail(string? email)
        {
            if (string.IsNullOrWhiteSpace(email)) return true; // Optional field
            return EmailPattern.IsMatch(email);
        }

        /// <summary>
        /// Validates Indian phone number format
        /// </summary>
        public static bool IsValidPhoneNumber(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return true; // Optional field
            // Remove spaces and dashes
            var cleaned = phone.Replace(" ", "").Replace("-", "");
            return PhonePattern.IsMatch(cleaned);
        }

        /// <summary>
        /// Extracts state code from GSTIN (first 2 digits)
        /// </summary>
        public static string? GetStateCodeFromGstin(string? gstin)
        {
            if (string.IsNullOrWhiteSpace(gstin) || gstin.Length < 2) return null;
            return gstin[..2];
        }
    }
}
