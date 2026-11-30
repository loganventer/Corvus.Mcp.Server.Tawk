using Microsoft.Extensions.Logging.Abstractions;
using Corvus.Mcp.Server.Tawk.Engines;
using Corvus.Mcp.Server.Tawk.Managers;
using Corvus.Mcp.Server.Tawk.ResourceAccess;

namespace Corvus.Mcp.Server.Tawk.Tests.Fakes;

/// <summary>Builds the real engines and managers around a fake control, the way the composition root does.</summary>
public sealed class TestParts
{
    public TestParts(FakeTawkControl? control = null)
    {
        Control = control ?? new FakeTawkControl();
        Transcript = new TranscriptFormatter(Clock, new AudioDetailFormatter(Clock));
        Directory = new ChatDirectoryFormatter(Transcript);
        Gate = new ConfirmationGate(Control);
        Reading = new ChatReadingManager(Control, Transcript, Directory, Fence, new CatchUpPlanner(Clock), new DraftReplyPlanner(), new Corvus.Mcp.Server.Tawk.Managers.Loki.LokiGuidanceSource(Loki, new Corvus.Mcp.Server.Tawk.ResourceAccess.Loki.NoChatCategories(), new Corvus.Mcp.Server.Tawk.Engines.Loki.LokiAudienceMapper(), new Corvus.Mcp.Server.Tawk.Engines.Loki.LokiGuidanceFormatter()));
        Sending = new MessageSendingManager(Control, Transcript, Jitter);
        Files = new FileSendingManager(Control, new SentFileDescriber());
        Messages = new MessageManagementManager(Gate);
        Chats = new ChatManagementManager(Gate, Directory, Fence);
        Schedule = new ScheduleManagementManager(Gate, Transcript, Jitter);
        Statuses = new StatusManager(Control, Gate, Fence);
        Profile = new ProfileManager(Control, Gate);
        Settings = new SettingsManager(Control, Gate);
        App = new AppManager(Control, Gate, new TawkControlOptions { Version = "9.9.9" });
    }

    public ManualTimeProvider Clock { get; } = new();

    public FakeLokiPersonaAccess Loki { get; } = new();

    /// <summary>Off by default so tests see the time they asked for.</summary>
    public IScheduleJitter Jitter { get; } = new RandomScheduleJitter(TimeSpan.Zero, () => 0.5);

    public FakeTawkControl Control { get; }

    public TranscriptFormatter Transcript { get; }

    public ChatDirectoryFormatter Directory { get; }

    public UntrustedTextFence Fence { get; } = new();

    public ConfirmationGate Gate { get; }

    public ChatReadingManager Reading { get; }

    public MessageSendingManager Sending { get; }

    public FileSendingManager Files { get; }

    public MessageManagementManager Messages { get; }

    public ChatManagementManager Chats { get; }

    public ScheduleManagementManager Schedule { get; }

    public StatusManager Statuses { get; }

    public ProfileManager Profile { get; }

    public SettingsManager Settings { get; }

    public AppManager App { get; }

    public LiveUpdatesManager LiveUpdates(params IEventSink[] sinks) =>
        new(Control, sinks, Transcript, new NotificationFormatter(), Fence, NullLogger<LiveUpdatesManager>.Instance);
}
