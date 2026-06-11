using System;
using System.Collections.Generic;
using System.Linq;

namespace VAP.Core.Models
{
    /// <summary>单次检测结果</summary>
    public class InspectionResult
    {
        public int Sn { get; set; }
        public string EngineId { get; set; } = string.Empty;
        public string ViewId { get; set; } = string.Empty;
        public string ViewName { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public bool IsOk { get; set; }
        public double ElapsedMs { get; set; }
        public List<AlgorithmResult> AlgorithmResults { get; set; } = new List<AlgorithmResult>();

        public string DefectClass
        {
            get
            {
                var ng = AlgorithmResults.FirstOrDefault(r => !r.IsOk);
                return ng?.DefectType;
            }
        }

        public double AverageScore
        {
            get
            {
                if (AlgorithmResults.Count == 0) return 1.0;
                return AlgorithmResults.Average(r => r.Score);
            }
        }
    }
}
