using JabalClear.Shared.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace JabalClear.Services.EmailService
{
    public interface IEmailService
    {
        /// <summary>
        /// Sends an email. If html is null, plainText will be used for both plain and HTML.
        /// </summary>
        Task SendEmailAsync(
            string toEmail,
            string subject,
            string plainText,
            string? html = null,
            string? replyTo = null,
            IEnumerable<(string FileName, byte[] Bytes, string Mime)>? attachments = null);

        Task<ServiceResult> GenerateAndSendOtpAsync(string email, string firstName);

        Task<ServiceResult> VerifyOtpAsync(string email, string otpCode);
        void StoreOtp(string email, string otp, int ttlSeconds);
        bool TryGetOtp(string email, out string otp);
        void RemoveOtp(string email);
    }
}
