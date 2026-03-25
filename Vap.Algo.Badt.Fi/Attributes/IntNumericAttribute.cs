using System;
using System.Collections.Generic;
using System.Text;

namespace Vap.Algo.Badt.Fi.Attributes
{
    public class IntNumericAttribute : RemarkAttribute
    {
        public IntNumericAttribute(string remarkLocalName, bool isEnabled = true, int min = 0, int max = 100, int increment = 1, string description = null) :
            base(remarkLocalName, isEnabled, description)
        {
            Min = min;
            Max = max;
            Increment = increment;
        }

        public int Min { get; set; }
        public int Max { get; set; }
        public int Increment { get; set; }
    }
}
