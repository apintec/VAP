using VAP.Core.Models;

namespace VAP.Core.Messaging.Messages
{
    public sealed class InspectionResultMessage : MessageBase
    {
        public string EngineId { get; set; } = string.Empty;
        public InspectionResult Result { get; set; } = new InspectionResult();
    }
}
