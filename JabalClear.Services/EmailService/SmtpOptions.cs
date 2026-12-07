using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace JabalClear.Services.EmailService
{
    public class SmtpOptions
    {
        [Required] public string Host { get; set; } = "";
        public int Port { get; set; } = 587;
        public bool UseStartTls { get; set; } = true;

        [Required] public string Username { get; set; } = "";
        [Required] public string Password { get; set; } = "";

        [Required, EmailAddress] public string FromEmail { get; set; } = "";
        public string FromName { get; set; } = "Support";

        // OTP defaults (optional)
        public int OtpTtlSeconds { get; set; } = 150;
        public string OtpSubject { get; set; } = "Your Verification Code";
    }
}
