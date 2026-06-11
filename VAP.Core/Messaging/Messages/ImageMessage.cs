using VAP.Core.Imaging;

namespace VAP.Core.Messaging.Messages
{
    public sealed class ImageDataMessage : MessageBase
    {
        public ImageData Image { get; set; }
    }
}
