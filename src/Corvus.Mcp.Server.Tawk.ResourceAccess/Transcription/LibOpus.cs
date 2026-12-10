using System.Runtime.InteropServices;

namespace Corvus.Mcp.Server.Tawk.ResourceAccess.Transcription;

/// <summary>
/// The libopus functions the voice-note decoder calls. The library ships with the server for every platform it runs on
/// (Concentus.Native.NetCore, referenced by the host) and .NET finds it the usual way, inside a single-file bundle too.
/// </summary>
internal static partial class LibOpus
{
    private const string Library = "opus";

    /// <summary>libopus's success code; errors are negative.</summary>
    internal const int Ok = 0;

    [LibraryImport(Library, EntryPoint = "opus_decoder_create")]
    internal static partial OpusDecoderHandle DecoderCreate(int sampleRate, int channels, out int error);

    [LibraryImport(Library, EntryPoint = "opus_decoder_destroy")]
    internal static partial void DecoderDestroy(IntPtr decoder);

    [LibraryImport(Library, EntryPoint = "opus_decode")]
    internal static partial int Decode(OpusDecoderHandle decoder, byte[] data, int length, [Out] short[] pcm, int frameSize, int decodeFec);

    [LibraryImport(Library, EntryPoint = "opus_packet_get_nb_samples")]
    internal static partial int PacketSamples(byte[] packet, int length, int sampleRate);
}
