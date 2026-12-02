using System.Threading.Tasks;

namespace Shineway.Net;

/// <summary>
/// 发送上下文（用于 SocketAsyncEventArgs.UserToken）
/// </summary>
internal sealed class SendContext
{
    public TaskCompletionSource<bool>? TaskCompletionSource { get; set; }
    public SendFlowController? FlowController { get; set; }
    public bool IsCustomBuffer { get; set; }
}
