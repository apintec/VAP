using HalconDotNet;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System;

namespace Vap.Algo.Badt.Fi.Base
{
    /// <summary>
    /// 所有检测算法的抽象基类。
    /// 负责通用流程（日志、图像尺寸读取、异常捕获），子类只需实现 OnInit / OnRun。
    /// </summary>
    public abstract class BaseInspectionAlgo<TInput, TParam, TResult>
        : IAlgoBase<TInput, TParam, TResult>
        where TInput  : BaseAlgoInput
        where TParam  : BaseAlgoParam
        where TResult : BaseAlgoResult, new()
    {
        protected readonly ILogger Logger;

        protected BaseInspectionAlgo(ILogger logger = null)
        {
            Logger = logger ?? NullLogger.Instance;
        }

        public void Init(TParam param)
        {
            try
            {
                Logger.LogInformation("Init — EnableDetect={Enable}, ModelPath={Path}",
                    param.EnableDetect, param.ModelPath);
                OnInit(param);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Init 异常");
                throw;
            }
        }

        public RESULT_TYPE Run(TInput input, TParam param, out TResult result)
        {
            result = new TResult();
            try
            {
                HOperatorSet.GetImageSize(input.SrcImg, out HTuple width, out HTuple height);
                Logger.LogInformation("Run 开始 — 图像尺寸 {W}x{H}", width.I, height.I);

                var ret = OnRun(input, param, result);

                Logger.LogInformation("Run 完成 — 结果={Ret}, 缺陷数={Count}", ret, result.Defects.Count);
                return ret;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Run 异常");
                result.ErrMsg = ex.Message;
                return RESULT_TYPE.ERROR;
            }
        }

        public virtual void Dispose()
        {
            Logger.LogDebug("Disposed.");
        }

        /// <summary>子类实现：模型加载、参数初始化等</summary>
        protected abstract void OnInit(TParam param);

        /// <summary>子类实现：算法主体逻辑，直接填充 result，返回 OK/NG/ERROR</summary>
        protected abstract RESULT_TYPE OnRun(TInput input, TParam param, TResult result);
    }
}
