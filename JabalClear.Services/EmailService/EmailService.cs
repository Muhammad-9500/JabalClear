using JabalClear.Data.Entities;
using JabalClear.Services.Repositories.Interfaces;
using JabalClear.Shared.Models;
using MailKit.Security;
using Microsoft.AspNetCore.Builder.Extensions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using MimeKit;
using System.Security.Cryptography;

namespace JabalClear.Services.EmailService
{
    public sealed class EmailService : IEmailService
    {
        private readonly SmtpOptions _emailOptions;
        private readonly IGenericRepository<AppUser> _userRepo;
        private readonly IMemoryCache _cache;

        private const string OtpPrefix = "OTP_";

        public EmailService(
            IOptions<SmtpOptions> options,
            IGenericRepository<AppUser> userRepo,
            IMemoryCache cache)
        {
            _emailOptions = options.Value;
            _userRepo = userRepo;
            _cache = cache;
        }

        // =========================
        // SEND EMAIL
        // =========================
        public async Task SendEmailAsync(
            string toEmail,
            string subject,
            string plainText,
            string? html = null,
            string? replyTo = null,
            IEnumerable<(string FileName, byte[] Bytes, string Mime)>? attachments = null)
        {
            var msg = new MimeMessage();
            msg.From.Add(new MailboxAddress(_emailOptions.FromName, _emailOptions.FromEmail));
            msg.To.Add(MailboxAddress.Parse(toEmail));
            msg.Subject = subject;

            if (!string.IsNullOrWhiteSpace(replyTo))
                msg.ReplyTo.Add(MailboxAddress.Parse(replyTo));

            var body = new BodyBuilder
            {
                TextBody = plainText,
                HtmlBody = html ?? plainText
            };

            if (attachments is not null)
            {
                foreach (var (fileName, bytes, mime) in attachments)
                {
                    body.Attachments.Add(fileName, bytes, ContentType.Parse(mime));
                }
            }

            msg.Body = body.ToMessageBody();

            using var client = new MailKit.Net.Smtp.SmtpClient();

            SecureSocketOptions secure =
                _emailOptions.UseStartTls ? SecureSocketOptions.StartTls :
                _emailOptions.Port == 465 ? SecureSocketOptions.SslOnConnect :
                SecureSocketOptions.Auto;

             await client.ConnectAsync(_emailOptions.Host, _emailOptions.Port, secure);
            await client.AuthenticateAsync(_emailOptions.Username, _emailOptions.Password);
            await client.SendAsync(msg);
            await client.DisconnectAsync(true);
        }

        // =========================
        // GENERATE + SEND OTP
        // =========================
        public async Task<ServiceResult> GenerateAndSendOtpAsync(string toEmail, string firstName)
        {
            if (string.IsNullOrWhiteSpace(toEmail))
                return ServiceResult.Fail("Email is required.");

            var otp = GenerateOtp();
            var ttlSeconds = _emailOptions.OtpTtlSeconds;
            var expiryText = FormatDuration(ttlSeconds);

            var subject = _emailOptions.OtpSubject;

            var text =
                $"Hello {firstName},\n\n" +
                $"Your verification code is {otp} and expires in {expiryText}.\n\n" +
                $"Thanks!";

            var html =
                $"""
                <p>Hello {firstName},</p>
                <p>Your verification code is <strong>{otp}</strong> and expires in {expiryText}.</p>
                <p>Thanks!</p>
                """;

            await SendEmailAsync(toEmail, subject, text, html);

            // ✅ Store OTP in cache
            StoreOtp(toEmail, otp, ttlSeconds);

            return ServiceResult.Ok();
        }

        // =========================
        // VERIFY OTP
        // =========================
        public async Task<ServiceResult> VerifyOtpAsync(string email, string otpCode)
        {
            var normalizedEmail = NormalizeEmail(email);
            var code = otpCode?.Trim();

            if (string.IsNullOrWhiteSpace(normalizedEmail))
                return ServiceResult.Fail("Email is required.");

            if (string.IsNullOrWhiteSpace(code))
                return ServiceResult.Fail("OTP is required.");

            // 1️⃣ Check Memory Cache
            if (TryGetOtp(normalizedEmail, out var cachedOtp))
            {
                if (!string.Equals(cachedOtp, code, StringComparison.Ordinal))
                    return ServiceResult.Fail("Invalid OTP.");

                RemoveOtp(normalizedEmail);
                return ServiceResult.Ok();
            }

            // 2️⃣ Fallback to Database
            var user = await _userRepo.FirstOrDefaultAsync(
                x => x.Email != null && x.Email.ToLower() == normalizedEmail);

            if (user == null)
                return ServiceResult.Fail("Invalid OTP.");

            if (string.IsNullOrWhiteSpace(user.Otp) ||
                user.OtpExpiryDate == null)
                return ServiceResult.Fail("Invalid OTP.");

            if (!string.Equals(user.Otp.Trim(), code, StringComparison.Ordinal))
                return ServiceResult.Fail("Invalid OTP.");

            if (user.OtpExpiryDate.Value < DateTime.UtcNow)
                return ServiceResult.Fail("OTP has expired.");

            user.Otp = null;
            user.OtpExpiryDate = null;

            await _userRepo.UpdateAsync(user);

            return ServiceResult.Ok();
        }

        // =========================
        // OTP HELPERS
        // =========================
        private static string GenerateOtp()
        {
            using var rng = RandomNumberGenerator.Create();
            var bytes = new byte[4];
            rng.GetBytes(bytes);
            return (BitConverter.ToUInt32(bytes, 0) % 1_000_000).ToString("D6");
        }

        private static string NormalizeEmail(string email)
            => (email ?? "").Trim().ToLowerInvariant();

        private string GetOtpKey(string email)
            => $"{OtpPrefix}{NormalizeEmail(email)}";

        public void StoreOtp(string email, string otp, int ttlSeconds)
        {
            _cache.Set(GetOtpKey(NormalizeEmail(email)), otp, TimeSpan.FromSeconds(ttlSeconds));
        }

        public bool TryGetOtp(string email, out string otp)
        {
            if (_cache.TryGetValue<string>(GetOtpKey(email), out var cachedOtp) && cachedOtp is not null)
            {
                otp = cachedOtp;
                return true;
            }

            otp = string.Empty;
            return false;
        }

        public void RemoveOtp(string email)
        {
            _cache.Remove(GetOtpKey(email));
        }

        private static string FormatDuration(int totalSeconds)
        {
            var duration = TimeSpan.FromSeconds(totalSeconds);
            if (duration.TotalMinutes >= 1 && duration.Seconds > 0)
                return $"{(int)duration.TotalMinutes} minutes {duration.Seconds} seconds";

            if (duration.TotalMinutes >= 1)
                return $"{(int)duration.TotalMinutes} minutes";

            return $"{duration.Seconds} seconds";
        }
    }
}
