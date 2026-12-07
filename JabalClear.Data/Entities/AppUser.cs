using JabalClear.Data.Entities.BaseEntities;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;


namespace JabalClear.Data.Entities
{
    public class AppUser: IdentityUser<int>, IHasSysProperties
    {
        [MaxLength(120)]
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Otp { get; set; }
        public DateTime? OtpExpiryDate { get; set; }

        public DateTime? LastLoginUtc { get; set; }
        public DateTime? Dob {  get; set; }
        public BaseSysProperties Sys { get; set; } = new();
    }
}
