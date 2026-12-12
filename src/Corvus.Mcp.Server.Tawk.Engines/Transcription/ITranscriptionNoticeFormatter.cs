using Corvus.Mcp.Server.Tawk.Core.Transcription;

namespace Corvus.Mcp.Server.Tawk.Engines.Transcription;

/// <summary>Writes what an agent is told about a transcription job. Every transcript is fenced as untrusted.</summary>
public interface ITranscriptionNoticeFormatter
{
    /// <summary>The answer to a call that queued a job or joined one.</summary>
    string Started(TranscriptionJob job, bool joined);

    /// <summary>The answer when a call finds the message already transcribed: that job's transcript, and no new job.</summary>
    string Reused(TranscriptionJob job);

    /// <summary>A job as it stands: what the channel event carries when it ends, and what get_transcript answers.</summary>
    string Describe(TranscriptionJob job);

    /// <summary>How far a job is, in one line with no transcript in it: the step it is on and how long ago it was asked for.</summary>
    string Progress(TranscriptionJob job, TranscriptionProgress? progress, DateTimeOffset now);
}
