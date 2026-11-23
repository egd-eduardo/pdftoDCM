using System.Globalization;
using System.Text;

using WorklistExplorer.Core.Configuration;
using WorklistExplorer.Core.Query;

namespace WorklistExplorer.Core.Text;

/// <summary>
/// Append only plain text log, kept beside the program and meant to be tailed.
/// </summary>
/// <remarks>
/// <para>
/// <b>One fixed file name, not one file per run.</b> A tail viewer such as BareTail follows a
/// path, so a new timestamped file every run would mean reopening the viewer every time,
/// which defeats the point of watching a query as it happens. Runs are separated by a banner
/// instead.
/// </para>
/// <para>
/// <b>Every line carries a timestamp and a short kind.</b> The kinds are fixed words, so the
/// viewer's highlighting can be set up once: ROW, ASK, SENT, STATUS, DISCARD, NOTE, ERROR.
/// A query that answers nothing shows ASK and STATUS with no ROW between them, which is the
/// shape somebody is looking for.
/// </para>
/// <para>
/// <b>It can hold patient data, and says so.</b> The rows a worklist returns are patient
/// identifiable, and writing them here is the point: a log of counts cannot answer "is the
/// examination from last December in there". The header says it in the file itself, since a
/// file that outlives the conversation that produced it has to carry its own warning. Row
/// logging can be turned off, which leaves the question asked, the counts and the statuses.
/// </para>
/// </remarks>
public sealed class DiagnosticLog
{
    /// <summary>The file name used in whichever folder is resolved.</summary>
    public const string FileName = "WorklistExplorer.log";

    /// <summary>The name the current log is moved to when it grows past the limit.</summary>
    public const string PreviousFileName = "WorklistExplorer.previous.log";

    /// <summary>
    /// How large the log may grow before it is rolled over, in bytes.
    /// </summary>
    /// <remarks>
    /// Twenty megabytes, which at roughly 200 bytes a row is about a hundred thousand rows,
    /// or several whole days of a department's worklist. Large enough that nothing is lost
    /// during a diagnosis, small enough that a tail viewer opens it without complaint. One
    /// previous file is kept and no more: this is a diagnostic trail, not an archive, and an
    /// unbounded pile of patient data beside an executable is not something to create by
    /// accident.
    /// </remarks>
    public const long MaximumBytes = 20L * 1024 * 1024;

    private static readonly UTF8Encoding NoBom = new(false);

    private readonly object _sync = new();

    /// <summary>Creates the log, rolling the existing one over first if it is already large.</summary>
    /// <param name="folder">Where to write. Null resolves the folder beside the program.</param>
    /// <param name="includeRows">Whether rows returned by a server are written.</param>
    public DiagnosticLog(string? folder = null, bool includeRows = true)
    {
        string note;

        if (folder is null)
        {
            (folder, note) = ToolFolder.Resolve();
        }
        else
        {
            note = $"Log kept in {folder}";
        }

        Directory.CreateDirectory(folder);

        Folder = folder;
        FilePath = Path.Combine(folder, FileName);
        IncludeRows = includeRows;
        FolderNote = note;

        RollOverIfLarge();
        WriteBanner();
    }

    /// <summary>The folder the log is in.</summary>
    public string Folder { get; }

    /// <summary>The log file itself, the path to point a tail viewer at.</summary>
    public string FilePath { get; }

    /// <summary>Plain language note about which folder was used and why.</summary>
    public string FolderNote { get; }

    /// <summary>Whether rows are written. Settable, because the window offers a tick box.</summary>
    public bool IncludeRows { get; set; }

    /// <summary>Writes one line, timestamped, under the given kind.</summary>
    public void Line(string kind, string text)
    {
        var stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);

        Append($"{stamp}  {kind,-7}  {Flatten(text)}{Environment.NewLine}");
    }

    /// <summary>
    /// Writes a block of several lines, each one timestamped under the same kind.
    /// </summary>
    /// <remarks>
    /// Each line is stamped rather than the block being written as it stands. A tail viewer
    /// filters and highlights by line, so an unstamped continuation line is a line that
    /// disappears from a filtered view, and the dataset that was sent is exactly what
    /// somebody filters for.
    /// </remarks>
    public void Block(string kind, string text)
    {
        if (string.IsNullOrEmpty(text)) return;

        foreach (var line in text.Replace("\r\n", "\n").Split('\n'))
        {
            if (line.Trim().Length == 0) continue;
            Line(kind, line);
        }
    }

    /// <summary>Writes one returned row, when rows are being written.</summary>
    public void Row(WorklistRow row)
    {
        if (!IncludeRows) return;

        Line("ROW", LogFormat.Row(row));
    }

    /// <summary>Writes every returned row, and says so when there are none.</summary>
    public void Rows(IReadOnlyCollection<WorklistRow> rows)
    {
        if (!IncludeRows)
        {
            Line("NOTE", $"{rows.Count} row(s) returned; row logging is off, so they are not written here.");
            return;
        }

        foreach (var row in rows) Row(row);
    }

    /// <summary>Separates one run from the next, and carries the warning the file needs.</summary>
    private void WriteBanner()
    {
        var rule = new string('=', 100);

        Append(
            $"{rule}{Environment.NewLine}" +
            $"Worklist Explorer, started {DateTime.Now:yyyy-MM-dd HH:mm:ss}{Environment.NewLine}" +
            $"{FolderNote}{Environment.NewLine}" +
            (IncludeRows
                ? $"THIS FILE CONTAINS PATIENT IDENTIFIABLE DATA: every row a worklist returns is written below.{Environment.NewLine}"
                : $"Row logging is off, so this file holds the questions asked, the counts and the statuses only.{Environment.NewLine}") +
            $"Columns on a ROW line: server | patient ID | name | birth date | sex | accession | " +
            $"SPS date | SPS time | modality | station | procedure | study UID | response number{Environment.NewLine}" +
            $"{rule}{Environment.NewLine}");
    }

    /// <summary>
    /// Moves the log aside once it passes the limit, keeping exactly one previous file.
    /// </summary>
    /// <remarks>
    /// Checked at startup rather than on every write. A size check per line would be a file
    /// system call per row, and a log that overshoots by one run is harmless, while a query
    /// that slows down because of its own logging is not.
    /// </remarks>
    private void RollOverIfLarge()
    {
        try
        {
            var current = new FileInfo(FilePath);
            if (!current.Exists || current.Length < MaximumBytes) return;

            var previous = Path.Combine(Folder, PreviousFileName);
            File.Move(FilePath, previous, overwrite: true);
        }
        catch
        {
            // A log that cannot be rolled over is still a log. Failing to start a diagnostic
            // tool because of its own housekeeping would be the wrong trade.
        }
    }

    private void Append(string text)
    {
        lock (_sync)
        {
            try
            {
                File.AppendAllText(FilePath, text, NoBom);
            }
            catch
            {
                // Deliberately swallowed. The window and the console already show everything
                // this writes, so a locked or full disk should cost the trail, not the query
                // somebody is in the middle of.
            }
        }
    }

    /// <summary>Keeps one logical entry on one physical line, which is what a tail viewer reads.</summary>
    private static string Flatten(string text) =>
        text.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ').TrimEnd();
}
