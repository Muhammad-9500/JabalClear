using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Globalization;
using System.Text;

namespace JabalClear.Data.Entities.BaseEntities
{
    [Owned]
    public class BaseSysProperties
    {
        // --- Core audit fields ---
        public DateTime SysRegDate { get; set; } = DateTime.UtcNow;
        public int? SysRegUser { get; set; }
        public DateTime? SysEditDate { get; set; }
        public int? SysEditUser { get; set; }

        // --- State flags ---
        public bool SysActive { get; set; } = true;
        public bool SysLocked { get; set; } = false;
        public bool SysDeleted { get; set; } = false;


        // --- UI-friendly text props (not mapped to DB) ---
        [NotMapped]
        public string? SysRegDateText
        {
            get => SysRegDate == default ? null : SysRegDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            set
            {
                if (!string.IsNullOrWhiteSpace(value) &&
                    DateTime.TryParseExact(value, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                {
                    SysRegDate = parsed;
                }
            }
        }

        [NotMapped]
        public string? SysEditDateText
        {
            get => SysEditDate == null ? null : SysEditDate.Value.ToString("dd/MM/yyyy H:mm:ss", CultureInfo.InvariantCulture);
            set
            {
                if (!string.IsNullOrWhiteSpace(value) &&
                    DateTime.TryParseExact(value, "dd/MM/yyyy H:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                {
                    SysEditDate = parsed;
                }
            }
        }

        [NotMapped]
        public string? SysRegUserText { get; set; }
    }
}
