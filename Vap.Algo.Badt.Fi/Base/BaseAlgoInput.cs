using HalconDotNet;
using System.Collections.Generic;
using Vap.Algo.Badt.Fi.Common;

namespace Vap.Algo.Badt.Fi.Base
{
    public class BaseAlgoInput
    {
        /// <summary>原图</summary>
        public HObject SrcImg { get; set; } = new HObject();

        /// <summary>检测 ROI</summary>
        public ROIRect RoiRect { get; set; }

        /// <summary>屏蔽 ROI 列表</summary>
        public List<ROIRect> ShieldRois { get; set; }
    }
}
