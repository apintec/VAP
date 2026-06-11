using System;
using VAP.Core.Models;

namespace VAP.Core.Interfaces
{
    /// <summary>视觉引擎接口</summary>
    public interface IVisionEngine
    {
        string Name { get; }
        bool IsRunning { get; }
        void Start();
        void Stop();
        event EventHandler<InspectionResult> InspectionCompleted;
    }
}
