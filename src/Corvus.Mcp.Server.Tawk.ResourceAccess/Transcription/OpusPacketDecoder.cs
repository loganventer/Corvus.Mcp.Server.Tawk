namespace Corvus.Mcp.Server.Tawk.ResourceAccess.Transcription;

/// <summary>Decodes Opus packets of one mono stream with libopus.</summary>
internal sealed class OpusPacketDecoder : IDisposable
{
    private readonly int _sampleRate;
    private OpusDecoderHandle _decoder;

    public OpusPacketDecoder(int sampleRate)
    {
        _sampleRate = sampleRate;
        _decoder = Create(sampleRate);
    }

    /// <summary>Decodes a packet into <paramref name="pcm"/> and returns how many samples it gave, or a negative libopus error when it refuses the packet.</summary>
    public int Decode(byte[] packet, short[] pcm) => LibOpus.Decode(_decoder, packet, packet.Length, pcm, pcm.Length, 0);

    /// <summary>How many samples a packet stands for, by what it says of itself, or none when it does not say.</summary>
    public int SamplesIn(byte[] packet) => Math.Max(LibOpus.PacketSamples(packet, packet.Length, _sampleRate), 0);

    /// <summary>Starts the decoder afresh, as after a packet it refused.</summary>
    public void Reset()
    {
        _decoder.Dispose();
        _decoder = Create(_sampleRate);
    }

    public void Dispose() => _decoder.Dispose();

    private static OpusDecoderHandle Create(int sampleRate)
    {
        var decoder = LibOpus.DecoderCreate(sampleRate, 1, out var error);
        if (error != LibOpus.Ok || decoder.IsInvalid)
        {
            decoder.Dispose();
            throw new InvalidOperationException($"libopus could not make a decoder (error {error})");
        }

        return decoder;
    }
}
