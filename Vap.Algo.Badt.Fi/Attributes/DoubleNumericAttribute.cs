using System;
using System.Collections.Generic;
using System.Text;

namespace Vap.Algo.Badt.Fi.Attributes
{
    public class DoubleNumericAttribute : RemarkAttribute
    {
        public DoubleNumericAttribute(string remarkLocalName, bool isEnabled = true, double min = 0, double max = 100, double increment = 1, string description = null) :
            base(remarkLocalName, isEnabled, description)
        {

            Min = min;
            Max = max;
            Increment = increment;
        }

        public double Min { get; set; }
        public double Max { get; set; }
        public double Increment { get; set; }
    }
}
