using Microsoft.Extensions.Logging;
using Vap.Algo.Badt.Fi.Base;

namespace Vap.Algo.Badt.Fi.ProtectiveFilm
{
    public class InspectionAlgo
        : BaseInspectionAlgo<InspectionInput, InspectionParam, InspectionResult>
    {
        public InspectionAlgo(ILogger<InspectionAlgo> logger = null) : base(logger) { }

        protected override void OnInit(InspectionParam param)
        {
            // TODO: 模型加载等初始化逻辑
        }

        protected override RESULT_TYPE OnRun(InspectionInput input, InspectionParam param, InspectionResult result)
        {
            // TODO: 算法主体逻辑
            return RESULT_TYPE.OK;
        }
    }
}
