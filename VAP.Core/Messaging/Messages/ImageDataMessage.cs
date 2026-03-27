using VAP.Core.Imaging;

namespace VAP.Core.Messaging.Messages;

/// <summary>
/// 图像数据就绪消息（相机采集或本地加载后发布）。
/// 订阅者可以是预处理模块、算法执行器、UI 预览等。
/// </summary>
public sealed class ImageDataMessage : MessageBase
{
    public ImageData Image { get; init; } = null!;
}
