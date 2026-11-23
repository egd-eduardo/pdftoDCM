using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using WorklistExplorer.Core.Query;

namespace WorklistExplorer.Core.Configuration;

/// <summary>
/// One worklist server as this tool saves it, in its own file.
/// </summary>
/// <remarks>
/// Separate from <see cref="ImportedWorklist"/> on purpose, and not a reuse of it. That type
/// describes the PDF to DICOM application's file, which this tool reads and must never write;
/// this one describes a file this tool owns. Sharing a type would make writing to the wrong
/// file a one line mistake away.
/// </remarks>
public sealed class SavedServer
{
    public string Name { get; set; } = "";
    public string Host { get; set; } = "";
    public int Port { get; set; } = 104;
    public string CalledAeTitle { get; set; } = "";
    public string CallingAeTitle { get; set; } = "";
    public bool UseTls { get; set; }
    public bool AcceptAnyTlsCertificate { get; set; }
    public string Modality { get; set; } = "";
    public string ScheduledStationAeTitle { get; set; } = "";
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>Whether this server is ticked when the window opens.</summary>
    public bool Selected { get; set; } = true;

    public static SavedServer From(QueryTarget target) => new()
    {
        Name = target.Name,
        Host = target.Host,
        Port = target.Port,
        CalledAeTitle = target.CalledAeTitle,
        CallingAeTitle = target.CallingAeTitle,
        UseTls = target.UseTls,
        AcceptAnyTlsCertificate = target.AcceptAnyTlsCertificate,
        Modality = target.Modality,
        ScheduledStationAeTitle = target.ScheduledStationAeTitle,
        TimeoutSeconds = target.TimeoutSeconds,
        Selected = target.Selected
    };

    public QueryTarget ToTarget() => new()
    {
        Name = Name,
        Host = Host,
        Port = Port,
        CalledAeTitle = CalledAeTitle,
        CallingAeTitle = CallingAeTitle,
        UseTls = UseTls,
        AcceptAnyTlsCertificate = AcceptAnyTlsCertificate,
        Modality = Modality,
        ScheduledStationAeTitle = ScheduledStationAeTitle,
        TimeoutSeconds = TimeoutSeconds > 0 ? TimeoutSeconds : 30,
        Selected = Selected,
        Origin = "saved here"
    };
}

/// <summary>
/// The tool's own settings, kept in a file beside the executable.
/// </summary>
/// <remarks>
/// <para>
/// This exists so the tool can be used without the PDF to DICOM application being installed
/// at all. Importing that application's configuration is still there and still read only; it
/// answers "what would the application ask", while this answers "what do I want to ask". A
/// workstation being used to diagnose a worklist often has neither the application nor its
/// configuration on it.
/// </para>
/// <para>
/// Written whole each time rather than merged field by field. A copy written property by
/// property is how a setting goes missing, and the file is small enough that there is nothing
/// to gain from the alternative.
/// </para>
/// </remarks>
public sealed class LocalSettings
{
    /// <summary>The file name used in whichever folder is resolved. Fixed, so a tail follows it.</summary>
    public const string FileName = "WorklistExplorer.settings.json";

    public List<SavedServer> Servers { get; set; } = new();

    /// <summary>The date mode to open with, by name, for example AnyDate or Today.</summary>
    public string DateMode { get; set; } = Query.DateMode.AnyDate.ToString();

    public DateTime? From { get; set; }
    public DateTime? To { get; set; }

    public int PageSize { get; set; } = 500;

    public int Ceiling { get; set; } = 1_000_000;

    /// <summary>
    /// Whether every row returned is written to the log.
    /// </summary>
    /// <remarks>
    /// On by default, because the log exists to be read while a query runs, and a log of
    /// counts alone cannot answer "is the examination from last December in there". It does
    /// mean the log file holds patient identifiable data, which the tool says on screen, in
    /// the log's own header, and in its README. Turning it off leaves the counts, the
    /// question asked and the statuses, which is what can be sent to somebody else.
    /// </remarks>
    public bool LogEveryEntry { get; set; } = true;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        // Spelled out rather than left to the default so that a file written by one version
        // is read by the next even if the default changes.
        PropertyNamingPolicy = null,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    /// <summary>The settings as read, with where they came from and anything worth saying.</summary>
    public sealed record LoadResult(LocalSettings Settings, string Path, bool Existed, string Note);

    /// <summary>
    /// Reads the settings from a folder, returning defaults when there are none.
    /// </summary>
    /// <remarks>
    /// A file that cannot be parsed is reported and then ignored rather than throwing. The
    /// tool has to start: somebody with a corrupt settings file still needs to type a host
    /// and a port and ask a question.
    /// </remarks>
    public static LoadResult Load(string? folder = null)
    {
        string note;

        if (folder is null)
        {
            (folder, note) = ToolFolder.Resolve();
        }
        else
        {
            note = $"Settings and log are kept in {folder}";
        }

        var path = Path.Combine(folder, FileName);

        if (!File.Exists(path))
        {
            return new LoadResult(new LocalSettings(), path, false,
                $"{note}. No settings file yet; one is written when you press Save settings.");
        }

        try
        {
            var text = File.ReadAllText(path);
            var settings = JsonSerializer.Deserialize<LocalSettings>(text, Options) ?? new LocalSettings();

            // A server with no host is unusable and would show as an empty row offering to
            // query nothing, so it is dropped with the count reported rather than silently.
            var usable = settings.Servers.Where(s => !string.IsNullOrWhiteSpace(s.Host)).ToList();
            var dropped = settings.Servers.Count - usable.Count;
            settings.Servers = usable;

            var detail = dropped == 0 ? "" : $" {dropped} entry with no host was ignored.";

            return new LoadResult(settings, path, true,
                $"{note}. {settings.Servers.Count} server(s) read from {FileName}.{detail}");
        }
        catch (Exception ex)
        {
            return new LoadResult(new LocalSettings(), path, true,
                $"{note}. The settings file could not be read ({ex.GetType().Name}: {ex.Message}), " +
                "so the tool started with nothing. The file has not been changed; move it aside to start fresh.");
        }
    }

    /// <summary>
    /// Writes the settings, replacing the file.
    /// </summary>
    /// <remarks>
    /// Written to a temporary file and moved into place. A settings file truncated by a power
    /// cut or a full disk would be read as "no servers" on the next run, which looks exactly
    /// like somebody's configuration having been thrown away.
    /// </remarks>
    public void Save(string path)
    {
        var folder = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(folder)) Directory.CreateDirectory(folder);

        var temporary = path + ".writing";

        File.WriteAllText(temporary, JsonSerializer.Serialize(this, Options), new UTF8Encoding(false));
        File.Move(temporary, path, overwrite: true);
    }

    /// <summary>The date mode by name, falling back to any date when the name is not one.</summary>
    public DateMode ResolveDateMode() =>
        Enum.TryParse<DateMode>(DateMode, ignoreCase: true, out var mode) ? mode : Query.DateMode.AnyDate;
}
