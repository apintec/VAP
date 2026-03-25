using System;

namespace Vap.Algo.Badt.Fi.Base
{
    public enum RESULT_TYPE
    {
        OK,
        NG,
        ERROR
    }

    public interface IAlgoBase<TInput, TParam, TResult> : IDisposable
        where TInput  : BaseAlgoInput
        where TParam  : BaseAlgoParam
        where TResult : BaseAlgoResult
    {
        void Init(TParam param);
        RESULT_TYPE Run(TInput input, TParam param, out TResult result);
    }
}
