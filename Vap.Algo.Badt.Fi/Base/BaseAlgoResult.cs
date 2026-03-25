using System.Collections.Generic;
using Vap.Algo.Badt.Fi.Common;

namespace Vap.Algo.Badt.Fi.Base
{
    public class SingleDefect
    {
        /// <summary>缺陷类型（输出到界面上显示）</summary>
        public DefectType DefectType { get; set; }

        /// <summary>缺陷位置（像素坐标）</summary>
        public NRect DefectRect { get; set; }

        /// <summary>缺陷置信度</summary>
        public double DefectConf { get; set; }

        /// <summary>缺陷面积（实际面积，单位 um²）</summary>
        public double DefectArea { get; set; }

        /// <summary>缺陷宽度（单位 um）</summary>
        public double DefectWidth { get; set; }

        /// <summary>缺陷高度（单位 um）</summary>
        public double DefectHeight { get; set; }

        /// <summary>缺陷长度（单位 um，划伤专用）</summary>
        public double Length { get; set; }
    }

    public class BaseAlgoResult
    {
        /// <summary>缺陷列表</summary>
        public List<SingleDefect> Defects { get; set; } = new List<SingleDefect>();

        /// <summary>报错信息</summary>
        public string ErrMsg { get; set; } = string.Empty;
    }
}
