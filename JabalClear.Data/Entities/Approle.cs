using JabalClear.Data.Entities.BaseEntities;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Text;

namespace JabalClear.Data.Entities
{
    public class AppRole : IdentityRole<int>, IHasSysProperties
    {
        public BaseSysProperties Sys { get; set; } = new();

    }
}
