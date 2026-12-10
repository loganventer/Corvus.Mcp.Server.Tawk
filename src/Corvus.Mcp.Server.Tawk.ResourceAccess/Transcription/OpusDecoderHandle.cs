using System.Runtime.InteropServices;

namespace Corvus.Mcp.Server.Tawk.ResourceAccess.Transcription;

/// <summary>A libopus decoder's state, destroyed when the handle is released.</summary>
internal sealed class OpusDecoderHandle : SafeHandle
{
    public OpusDecoderHandle()
        : base(IntPtr.Zero, ownsHandle: true)
    {
    }

    public override bool IsInvalid => handle == IntPtr.Zero;

    protected override bool ReleaseHandle()
    {
        LibOpus.DecoderDestroy(handle);
        return true;
    }
}
