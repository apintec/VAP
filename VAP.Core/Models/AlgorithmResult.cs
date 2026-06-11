using System.Collections.Generic;

namespace VAP.Core.Models
{
    /// <summary>算法执行结果</summary>
    public class AlgorithmResult
    {
        public bool IsOk { get; set; }
        public string DefectType { get; set; }
        public double Score { get; set; }
        public Dictionary<string, object> Data { get; set; } = new Dictionary<string, object>();
    }
}
