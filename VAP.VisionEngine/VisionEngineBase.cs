using VAP.Core.Interfaces;
using VAP.Core.Models;

namespace VAP.VisionEngine;

/// <summary>视觉引擎基类</summary>
public abstract class VisionEngineBase : IVisionEngine
{
    public abstract string Name { get; }
    public bool IsRunning { get; private set; }

    public event EventHandler<InspectionResult>? InspectionCompleted;

    public void Start()
    {
        IsRunning = true;
        OnStart();
    }

    public void Stop()
    {
        IsRunning = false;
        OnStop();
    }

    protected virtual void OnStart() { }
    protected virtual void OnStop() { }

    protected void RaiseInspectionCompleted(InspectionResult result)
        => InspectionCompleted?.Invoke(this, result);
}
