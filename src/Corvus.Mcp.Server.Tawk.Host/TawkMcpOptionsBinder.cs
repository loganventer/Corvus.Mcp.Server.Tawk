using System.Globalization;
using Corvus.Mcp.Server.Tawk.Clients.Channels;
using Corvus.Mcp.Library.Brokkr.Contracts.Errors;
using Corvus.Mcp.Library.Brokkr.Engines;
using Corvus.Mcp.Server.Tawk.Core.Memory;
using Corvus.Mcp.Server.Tawk.Core.Transcription;
using Corvus.Mcp.Server.Tawk.Engines.Transcription;

namespace Corvus.Mcp.Server.Tawk.Host;

/// <summary>Reads options from the environment first, then lets command-line flags override them.</summary>
public static class TawkMcpOptionsBinder
{
    public static TawkMcpOptions Bind(IReadOnlyList<string> args, Func<string, string?> environment)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(environment);
        var options = new TawkMcpOptions();
        string? error = null;

        options = Apply(options, environment, ref error);
        for (var i = 0; i < args.Count && error is null; i++)
        {
            var arg = args[i];
            string Next()
            {
                if (i + 1 >= args.Count)
                {
                    error = $"{arg} needs a value.";
                    return string.Empty;
                }

                return args[++i];
            }

            options = Name(arg) switch
            {
                "print-token" => options with { Command = HostCommand.PrintToken },
                "healthcheck" => options with { Command = HostCommand.Healthcheck },
                "export-okf" => options with { Command = HostCommand.ExportOkf, BundlePath = Next() },
                "import-okf" => options with { Command = HostCommand.ImportOkf, BundlePath = Next() },
                "sync" => options with { Command = HostCommand.Sync },
                "fetch-model" => options with { Command = HostCommand.FetchModel, FetchModel = Next() },
                "transcribe-model-dir" => options with { TranscribeModelDir = Next() },
                "transcribe-idle-unload-m" => options with { TranscribeIdleUnloadM = Int(arg, Next(), 0, 1440, ref error) },
                "include-sensitive" => options with { IncludeSensitive = true },
                "sync-repo" => options with { SyncRepository = Repository(arg, Next(), ref error) },
                "loki" => options with { LokiCommand = Next() },
                "sync-branch" => options with { SyncBranch = Next() },
                "sync-file" => options with { SyncFile = SyncFile(arg, Next(), ref error) },
                "sync-key" => options with { SyncKeyFile = Next() },
                "sync-interval-minutes" => options with { SyncIntervalMinutes = Int(arg, Next(), 1, 10_080, ref error) },
                "workflow-every" => options with { WorkflowEvery = Int(arg, Next(), 0, 10_000, ref error) },
                "instructions-file" => options with { InstructionsFile = Next() },
                "admin-token-file" => options with { AdminTokenFile = Next() },
                "version" or "v" => options with { Command = HostCommand.Version },
                "help" or "h" => options with { Command = HostCommand.Help },
                "http" => options with { Transport = TransportKind.Http },
                "stdio" => options with { Transport = TransportKind.Stdio },
                "port" => options with { Port = Int(arg, Next(), 1, 65535, ref error) },
                "bind" => options with { Bind = Next() },
                "socket" => options with { SocketPath = Next() },
                "token-file" => options with { TokenFile = Next() },
                "data-file" => options with { DataFile = Next() },
                "memory" => options with { Memory = Memory(arg, Next(), ref error) },
                "backoff-initial-ms" => options with { BackoffInitialMs = Int(arg, Next(), 1, 600_000, ref error) },
                "backoff-max-ms" => options with { BackoffMaxMs = Int(arg, Next(), 1, 3_600_000, ref error) },
                "breaker-threshold" => options with { BreakerThreshold = Int(arg, Next(), 1, 1000, ref error) },
                "breaker-cooldown-s" => options with { BreakerCooldownS = Int(arg, Next(), 0, 86_400, ref error) },
                "request-timeout-s" => options with { RequestTimeoutS = Int(arg, Next(), 1, 600, ref error) },
                "channel" => options with { Channel = Channel(arg, Next(), ref error) },
                "channel-own" => options with { ChannelOwn = OnOff(arg, Next(), ref error) },
                "channel-read" => options with { ChannelRead = OnOff(arg, Next(), ref error) },
                "channel-played" => options with { ChannelPlayed = OnOff(arg, Next(), ref error) },
                "channel-reactions" => options with { ChannelReactions = OnOff(arg, Next(), ref error) },
                "channel-edits" => options with { ChannelEdits = OnOff(arg, Next(), ref error) },
                "channel-scheduled" => options with { ChannelScheduled = OnOff(arg, Next(), ref error) },
                "channel-presence" => options with { ChannelPresence = OnOff(arg, Next(), ref error) },
                "transcribe" => options with { Transcribe = Engine(arg, Next(), ref error) },
                "transcribe-url" => options with { TranscribeUrl = Address(arg, Next(), ref error) },
                "transcribe-remote" => options with { TranscribeRemote = OnOff(arg, Next(), ref error) },
                "transcribe-command" => options with { TranscribeCommand = Next() },
                "transcribe-model" => options with { TranscribeModel = Next() },
                "transcribe-models" => options with { TranscribeModels = Names(Next()) },
                "transcribe-language" => options with { TranscribeLanguages = Languages(arg, Next(), ref error) },
                "transcribe-max-languages" => options with { TranscribeMaxLanguages = Int(arg, Next(), 1, 10, ref error) },
                "transcribe-max-seconds" => options with { TranscribeMaxSeconds = Int(arg, Next(), 1, 86_400, ref error) },
                "transcribe-timeout-s" => options with { TranscribeTimeoutS = Int(arg, Next(), 1, 3600, ref error) },
                "transcribe-chunk-s" => options with { TranscribeChunkS = Int(arg, Next(), 30, 3600, ref error) },
                "transcribe-auto" => options with { TranscribeAuto = OnOff(arg, Next(), ref error) },
                "transcribe-concurrency" => options with { TranscribeConcurrency = Int(arg, Next(), 1, 8, ref error) },
                "schedule-jitter-s" => options with { ScheduleJitterS = Int(arg, Next(), 0, 3600, ref error) },
                _ => Unknown(options, arg, ref error),
            };
        }

        if (error is null && options.BackoffMaxMs < options.BackoffInitialMs)
        {
            error = "The backoff maximum must not be below the initial backoff.";
        }

        return options with { Error = error ?? TranscriptionError(options) };
    }

    // What the chosen engine needs, checked once every flag and variable has been read.
    private static string? TranscriptionError(TawkMcpOptions options) => options.Transcribe switch
    {
        TranscriptionEngine.Http when options.TranscribeUrl is null => "--transcribe http needs --transcribe-url.",
        TranscriptionEngine.Http or TranscriptionEngine.Auto
            when options.TranscribeUrl is not null && !options.TranscribeRemote && !options.TranscribeUrl.IsLoopback =>
            "--transcribe-url must be on this machine (127.0.0.1 or localhost). --transcribe-remote on allows another machine: "
            + "voice notes are then sent there.",
        TranscriptionEngine.Command when string.IsNullOrWhiteSpace(options.TranscribeCommand) => "--transcribe command needs --transcribe-command.",
        TranscriptionEngine.Off when options.TranscribeAuto == true => "--transcribe-auto on needs an engine: set --transcribe.",
        _ when options.TranscribeLanguages?.Count > options.TranscribeMaxLanguages =>
            "--transcribe-language names more languages than --transcribe-max-languages allows.",
        _ => null,
    };

    private static TawkMcpOptions Apply(TawkMcpOptions options, Func<string, string?> env, ref string? error)
    {
        if (env("CORVUS_TAWK_MCP_TRANSPORT") is { Length: > 0 } transport)
        {
            options = transport.ToUpperInvariant() switch
            {
                "HTTP" => options with { Transport = TransportKind.Http },
                "STDIO" => options with { Transport = TransportKind.Stdio },
                _ => Fail(options, $"CORVUS_TAWK_MCP_TRANSPORT must be stdio or http, not {transport}.", ref error),
            };
        }

        if (env("CORVUS_TAWK_MCP_PORT") is { Length: > 0 } port)
        {
            options = options with { Port = Int("CORVUS_TAWK_MCP_PORT", port, 1, 65535, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_BIND") is { Length: > 0 } bind)
        {
            options = options with { Bind = bind };
        }

        if (env("CORVUS_TAWK_MCP_TOKEN_FILE") is { Length: > 0 } tokenFile)
        {
            options = options with { TokenFile = tokenFile };
        }

        if (env("CORVUS_TAWK_MCP_DATA_FILE") is { Length: > 0 } dataFile)
        {
            options = options with { DataFile = dataFile };
        }

        if (env("CORVUS_TAWK_MCP_MEMORY") is { Length: > 0 } memory)
        {
            options = options with { Memory = Memory("CORVUS_TAWK_MCP_MEMORY", memory, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_TOKEN") is { Length: > 0 } token)
        {
            options = options with { Token = token };
        }

        if (env("CORVUS_TAWK_MCP_BACKOFF_INITIAL_MS") is { Length: > 0 } initial)
        {
            options = options with { BackoffInitialMs = Int("CORVUS_TAWK_MCP_BACKOFF_INITIAL_MS", initial, 1, 600_000, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_BACKOFF_MAX_MS") is { Length: > 0 } max)
        {
            options = options with { BackoffMaxMs = Int("CORVUS_TAWK_MCP_BACKOFF_MAX_MS", max, 1, 3_600_000, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_BREAKER_THRESHOLD") is { Length: > 0 } threshold)
        {
            options = options with { BreakerThreshold = Int("CORVUS_TAWK_MCP_BREAKER_THRESHOLD", threshold, 1, 1000, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_BREAKER_COOLDOWN_S") is { Length: > 0 } cooldown)
        {
            options = options with { BreakerCooldownS = Int("CORVUS_TAWK_MCP_BREAKER_COOLDOWN_S", cooldown, 0, 86_400, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_REQUEST_TIMEOUT_S") is { Length: > 0 } timeout)
        {
            options = options with { RequestTimeoutS = Int("CORVUS_TAWK_MCP_REQUEST_TIMEOUT_S", timeout, 1, 600, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_SCHEDULE_JITTER_S") is { Length: > 0 } jitter)
        {
            options = options with { ScheduleJitterS = Int("CORVUS_TAWK_MCP_SCHEDULE_JITTER_S", jitter, 0, 3600, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_SYNC_KEY") is { Length: > 0 } syncKey)
        {
            options = options with { SyncKeyFile = syncKey };
        }

        if (env("CORVUS_TAWK_MCP_LOKI") is { Length: > 0 } loki)
        {
            options = options with { LokiCommand = loki };
        }

        if (env("CORVUS_TAWK_MCP_SYNC_REPO") is { Length: > 0 } repository)
        {
            options = options with { SyncRepository = Repository("CORVUS_TAWK_MCP_SYNC_REPO", repository, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_SYNC_BRANCH") is { Length: > 0 } branch)
        {
            options = options with { SyncBranch = branch };
        }

        if (env("CORVUS_TAWK_MCP_SYNC_FILE") is { Length: > 0 } syncFile)
        {
            options = options with { SyncFile = SyncFile("CORVUS_TAWK_MCP_SYNC_FILE", syncFile, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_SYNC_INTERVAL_MINUTES") is { Length: > 0 } interval)
        {
            options = options with { SyncIntervalMinutes = Int("CORVUS_TAWK_MCP_SYNC_INTERVAL_MINUTES", interval, 1, 10_080, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_WORKFLOW_EVERY") is { Length: > 0 } every)
        {
            options = options with { WorkflowEvery = Int("CORVUS_TAWK_MCP_WORKFLOW_EVERY", every, 0, 10_000, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_ADMIN_TOKEN_FILE") is { Length: > 0 } adminToken)
        {
            options = options with { AdminTokenFile = adminToken };
        }

        if (env("CORVUS_TAWK_MCP_INSTRUCTIONS_FILE") is { Length: > 0 } instructions)
        {
            options = options with { InstructionsFile = instructions };
        }

        if (env("CORVUS_TAWK_MCP_CHANNEL_REACTIONS") is { Length: > 0 } channelReactions)
        {
            options = options with { ChannelReactions = OnOff("CORVUS_TAWK_MCP_CHANNEL_REACTIONS", channelReactions, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_CHANNEL_EDITS") is { Length: > 0 } channelEdits)
        {
            options = options with { ChannelEdits = OnOff("CORVUS_TAWK_MCP_CHANNEL_EDITS", channelEdits, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_CHANNEL_SCHEDULED") is { Length: > 0 } channelScheduled)
        {
            options = options with { ChannelScheduled = OnOff("CORVUS_TAWK_MCP_CHANNEL_SCHEDULED", channelScheduled, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_CHANNEL_PRESENCE") is { Length: > 0 } channelPresence)
        {
            options = options with { ChannelPresence = OnOff("CORVUS_TAWK_MCP_CHANNEL_PRESENCE", channelPresence, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_CHANNEL_READ") is { Length: > 0 } channelRead)
        {
            options = options with { ChannelRead = OnOff("CORVUS_TAWK_MCP_CHANNEL_READ", channelRead, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_CHANNEL_PLAYED") is { Length: > 0 } channelPlayed)
        {
            options = options with { ChannelPlayed = OnOff("CORVUS_TAWK_MCP_CHANNEL_PLAYED", channelPlayed, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_CHANNEL_OWN") is { Length: > 0 } channelOwn)
        {
            options = options with { ChannelOwn = OnOff("CORVUS_TAWK_MCP_CHANNEL_OWN", channelOwn, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_TRANSCRIBE") is { Length: > 0 } transcribe)
        {
            options = options with { Transcribe = Engine("CORVUS_TAWK_MCP_TRANSCRIBE", transcribe, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_TRANSCRIBE_MODEL_DIR") is { Length: > 0 } transcribeModelDir)
        {
            options = options with { TranscribeModelDir = transcribeModelDir };
        }

        if (env("CORVUS_TAWK_MCP_TRANSCRIBE_IDLE_UNLOAD_M") is { Length: > 0 } transcribeIdle)
        {
            options = options with { TranscribeIdleUnloadM = Int("CORVUS_TAWK_MCP_TRANSCRIBE_IDLE_UNLOAD_M", transcribeIdle, 0, 1440, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_TRANSCRIBE_URL") is { Length: > 0 } transcribeUrl)
        {
            options = options with { TranscribeUrl = Address("CORVUS_TAWK_MCP_TRANSCRIBE_URL", transcribeUrl, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_TRANSCRIBE_REMOTE") is { Length: > 0 } transcribeRemote)
        {
            options = options with { TranscribeRemote = OnOff("CORVUS_TAWK_MCP_TRANSCRIBE_REMOTE", transcribeRemote, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_TRANSCRIBE_COMMAND") is { Length: > 0 } transcribeCommand)
        {
            options = options with { TranscribeCommand = transcribeCommand };
        }

        if (env("CORVUS_TAWK_MCP_TRANSCRIBE_MODEL") is { Length: > 0 } transcribeModel)
        {
            options = options with { TranscribeModel = transcribeModel };
        }

        if (env("CORVUS_TAWK_MCP_TRANSCRIBE_MODELS") is { Length: > 0 } transcribeModels)
        {
            options = options with { TranscribeModels = Names(transcribeModels) };
        }

        if (env("CORVUS_TAWK_MCP_TRANSCRIBE_LANGUAGE") is { Length: > 0 } transcribeLanguage)
        {
            options = options with { TranscribeLanguages = Languages("CORVUS_TAWK_MCP_TRANSCRIBE_LANGUAGE", transcribeLanguage, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_TRANSCRIBE_MAX_LANGUAGES") is { Length: > 0 } transcribeMaxLanguages)
        {
            options = options with { TranscribeMaxLanguages = Int("CORVUS_TAWK_MCP_TRANSCRIBE_MAX_LANGUAGES", transcribeMaxLanguages, 1, 10, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_TRANSCRIBE_MAX_SECONDS") is { Length: > 0 } transcribeMaxSeconds)
        {
            options = options with { TranscribeMaxSeconds = Int("CORVUS_TAWK_MCP_TRANSCRIBE_MAX_SECONDS", transcribeMaxSeconds, 1, 86_400, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_TRANSCRIBE_TIMEOUT_S") is { Length: > 0 } transcribeTimeout)
        {
            options = options with { TranscribeTimeoutS = Int("CORVUS_TAWK_MCP_TRANSCRIBE_TIMEOUT_S", transcribeTimeout, 1, 3600, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_TRANSCRIBE_CHUNK_S") is { Length: > 0 } transcribeChunk)
        {
            options = options with { TranscribeChunkS = Int("CORVUS_TAWK_MCP_TRANSCRIBE_CHUNK_S", transcribeChunk, 30, 3600, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_TRANSCRIBE_AUTO") is { Length: > 0 } transcribeAuto)
        {
            options = options with { TranscribeAuto = OnOff("CORVUS_TAWK_MCP_TRANSCRIBE_AUTO", transcribeAuto, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_TRANSCRIBE_CONCURRENCY") is { Length: > 0 } transcribeConcurrency)
        {
            options = options with { TranscribeConcurrency = Int("CORVUS_TAWK_MCP_TRANSCRIBE_CONCURRENCY", transcribeConcurrency, 1, 8, ref error) };
        }

        if (env("CORVUS_TAWK_MCP_CHANNEL") is { Length: > 0 } channel)
        {
            options = options with { Channel = Channel("CORVUS_TAWK_MCP_CHANNEL", channel, ref error) };
        }

        return options;
    }

    // An option or a command by its name, written with two dashes, one or none: --port, -port or port.
    private static string Name(string arg) =>
        arg.StartsWith("--", StringComparison.Ordinal) ? arg[2..] : arg.StartsWith('-') ? arg[1..] : arg;

    private static int Int(string name, string value, int min, int max, ref string? error)
    {
        if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n >= min && n <= max)
        {
            return n;
        }

        error ??= $"{name} must be a whole number from {min} to {max}, not {value}.";
        return min;
    }

    // Checked with the rules sync itself applies, so a bad address fails at start rather than at the first sync.
    private static string Repository(string name, string value, ref string? error)
    {
        try
        {
            return BrokkrEnginesServiceCollectionExtensions.AddressPolicy().Normalise(value, allowLocalPath: false);
        }
        catch (SyncException refused)
        {
            error ??= $"{name}: {refused.Message}.";
            return value;
        }
    }

    private static string SyncFile(string name, string value, ref string? error)
    {
        if (value.StartsWith('/') || value.EndsWith('/') || value.Contains('\\', StringComparison.Ordinal)
            || value.Split('/').Any(part => part is "" or "." or ".."))
        {
            error ??= $"{name} must be a file path inside the repository, such as memory.db or data/memory.db, not {value}.";
        }

        return value;
    }

    private static bool OnOff(string name, string value, ref string? error)
    {
        switch (value.ToUpperInvariant())
        {
            case "ON":
                return true;
            case "OFF":
                return false;
            default:
                error ??= $"{name} must be on or off, not {value}.";
                return false;
        }
    }

    private static ChannelMode Channel(string name, string value, ref string? error)
    {
        switch (value.ToUpperInvariant())
        {
            case "AUTO":
                return ChannelMode.Auto;
            case "ON":
                return ChannelMode.On;
            case "OFF":
                return ChannelMode.Off;
            default:
                error ??= $"{name} must be auto, on or off, not {value}.";
                return ChannelMode.Off;
        }
    }

    private static TranscriptionEngine Engine(string name, string value, ref string? error)
    {
        switch (value.ToUpperInvariant())
        {
            case "OFF":
                return TranscriptionEngine.Off;
            case "AUTO":
                return TranscriptionEngine.Auto;
            case "EMBEDDED":
                return TranscriptionEngine.Embedded;
            case "HTTP":
                return TranscriptionEngine.Http;
            case "COMMAND":
                return TranscriptionEngine.Command;
            default:
                error ??= $"{name} must be auto, embedded, http, command or off, not {value}.";
                return TranscriptionEngine.Off;
        }
    }

    private static Uri? Address(string name, string value, ref string? error)
    {
        if (Uri.TryCreate(value, UriKind.Absolute, out var address) && (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps))
        {
            return address;
        }

        error ??= $"{name} must be an http or https address, such as http://127.0.0.1:8080, not {value}.";
        return null;
    }

    private static List<string> Names(string value) =>
        [.. value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.Ordinal)];

    private static List<string> Languages(string name, string value, ref string? error)
    {
        var codes = new List<string>();
        foreach (var part in Names(value))
        {
            if (TranscriptionPolicy.Language(part) is not { } code)
            {
                error ??= $"{name} must be ISO 639-1 codes such as en or af, or auto, separated by commas, not {value}.";
                return [TranscriptionOptions.Auto];
            }

            if (!codes.Contains(code, StringComparer.Ordinal))
            {
                codes.Add(code);
            }
        }

        if (codes.Count == 0)
        {
            error ??= $"{name} needs at least one language.";
            return [TranscriptionOptions.Auto];
        }

        return codes;
    }

    private static MemoryMode Memory(string name, string value, ref string? error)
    {
        switch (value.ToUpperInvariant())
        {
            case "WRITE":
                return MemoryMode.Write;
            case "READ":
                return MemoryMode.Read;
            case "OFF":
                return MemoryMode.Off;
            default:
                error ??= $"{name} must be write, read or off, not {value}.";
                return MemoryMode.Off;
        }
    }

    private static TawkMcpOptions Unknown(TawkMcpOptions options, string arg, ref string? error) =>
        Fail(options, $"Unknown argument: {arg}. Try corvus-tawk-mcp --help.", ref error);

    private static TawkMcpOptions Fail(TawkMcpOptions options, string message, ref string? error)
    {
        error ??= message;
        return options;
    }
}
