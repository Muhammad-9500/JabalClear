using System;
using System.Collections.Generic;
using System.Text;

namespace JabalClear.Data.Entities.BaseEntities
{
    public  interface IHasSysProperties
    {
        BaseSysProperties Sys { get; set; }
    }
}
