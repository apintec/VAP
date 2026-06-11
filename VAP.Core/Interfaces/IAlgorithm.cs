using System.Collections.Generic;
using VAP.Core.Models;

namespace VAP.Core.Interfaces
{
    /// <summary>
    /// 算法接口。
    /// <para>算法插件必须实现此接口。提供 Initialize/Execute/Dispose 生命周期。</para>
    /// </summary>
    public interface IAlgorithm
    {
        /// <summary>算法显示名称</summary>
        string Name { get; }

        /// <summary>
        /// 初始化算法（加载模型、分配资源等）。
        /// 在首次执行前调用一次。
        /// </summary>
        /// <param name="parameters">算法参数</param>
        void Initialize(Dictionary<string, object> parameters);

        /// <summary>执行算法分析</summary>
        AlgorithmResult Execute(AlgorithmContext context);

        /// <summary>释放算法资源（关闭模型、释放内存等）</summary>
        void Dispose();
    }
}
