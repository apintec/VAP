namespace VAP.Core.Messaging.Messages
{
    public sealed class RunStateMessage : MessageBase
    {
        public RunStateKind State { get; set; }
        public string Reason { get; set; }
    }

    public enum RunStateKind { Started, SingleRun, Paused, Stopped, DebugMode }
}
