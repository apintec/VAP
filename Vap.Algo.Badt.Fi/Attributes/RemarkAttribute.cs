using System;
using System.Collections.Generic;
using System.Text;

namespace Vap.Algo.Badt.Fi.Attributes
{
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
    public class RemarkAttribute : Attribute
    {
        public RemarkAttribute(string remarkLocalName, bool isEnabled = true, string description = null)
        {
            RemarkLocalName = remarkLocalName;
            IsEnabled = isEnabled;
            Description = description;
        }
        public string RemarkLocalName { get; set; }
        public bool IsEnabled { get; set; }
        public string Description { get; set; }
    }
}
