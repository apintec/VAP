using System;
using System.Collections.Generic;
using System.Text;
using Vap.Algo.Badt.Fi.Common;

namespace Vap.Algo.Badt.Fi.Attributes
{
    public class UnitType : Attribute
    {
        public UnitType(UnitEnum unitEnum)
        {
            UnitEnum = unitEnum;
        }

        public UnitEnum UnitEnum { get; set; }
    }
}
