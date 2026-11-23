using WorklistExplorer.Core.Query;
using WorklistExplorer.Core.Text;

using Xunit;

namespace WorklistExplorer.Core.Tests;

/// <summary>
/// The log file, which is what somebody watches in a tail viewer while a query runs.
/// </summary>
public sealed class DiagnosticLogTests : IDisposable
{
    private readonly string _folder = Path.Combine(
        Path.GetTempPath(), "worklist-explorer-tests", Guid.NewGuid().ToString("N"));

    public DiagnosticLogTests() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        try { Directory.Delete(_folder, recursive: true); } catch { /* a leftover temp folder is not a test failure */ }
    }

    private static WorklistRow Row(
        string id = "TESTE0000008",
        string name = "OLIVEIRA^CARLOTA",
        string stepDescription = "Relatório de Consulta") => new()
    {
        Server = "Radiologia",
        ResponseNumber = 8,
        PatientID = id,
        PatientName = name,
        PatientBirthDate = "19481103",
        PatientSex = "F",
        AccessionNumber = "ACC000008",
        ScheduledProcedureStepStartDate = "20251204",
        ScheduledProcedureStepStartTime = "091500",
        Modality = "OT",
        ScheduledStationAETitle = "TESTWL",
        ScheduledProcedureStepDescription = stepDescription,
        StudyInstanceUID = "1.2.826.0.1.3680043.9.6008.99.8"
    };

    private string Read(DiagnosticLog log) => File.ReadAllText(log.FilePath);

    /// <summary>
    /// The stamped lines of one kind.
    /// </summary>
    /// <remarks>
    /// Matched on the timestamp and the kind column rather than on the word appearing
    /// anywhere. The header explains the ROW columns and therefore contains the word ROW,
    /// which a looser filter counted as a row; a tail viewer's own filter has the same
    /// trap, so the pattern here is the one worth documenting.
    /// </remarks>
    private List<string> Lines(DiagnosticLog log, string kind) =>
        File.ReadAllLines(log.FilePath)
            .Where(l => System.Text.RegularExpressions.Regex.IsMatch(l, $@"^\d{{4}}-\d{{2}}-\d{{2}} [\d:.]+  {kind} "))
            .ToList();

    [Fact]
    public void TheLogIsOneFixedFileInTheFolderItWasGiven()
    {
        // One fixed name, because a tail viewer follows a path. A new file per run would
        // mean reopening the viewer every time, which is the opposite of what it is for.
        var log = new DiagnosticLog(_folder);

        Assert.Equal(Path.Combine(_folder, DiagnosticLog.FileName), log.FilePath);
        Assert.True(File.Exists(log.FilePath));

        var second = new DiagnosticLog(_folder);
        Assert.Equal(log.FilePath, second.FilePath);
    }

    [Fact]
    public void EveryReturnedRowIsWrittenOnItsOwnLine()
    {
        var log = new DiagnosticLog(_folder);
        log.Rows([Row(), Row("TESTE0000009", "RIBEIRO^MATEUS")]);

        var rows = Lines(log, "ROW");

        Assert.Equal(2, rows.Count);
        Assert.Contains("TESTE0000008", rows[0]);
        Assert.Contains("OLIVEIRA^CARLOTA", rows[0]);
        Assert.Contains("20251204", rows[0]);
        Assert.Contains("TESTE0000009", rows[1]);
    }

    [Fact]
    public void EveryLineCarriesATimestampAndAKind()
    {
        // A tail viewer highlights and filters by line, so a line with no kind on it is a
        // line that disappears from a filtered view.
        var log = new DiagnosticLog(_folder);
        log.Line("ASK", "Query started");
        log.Rows([Row()]);

        foreach (var line in File.ReadAllLines(log.FilePath))
        {
            if (line.Length == 0 || line.StartsWith('=') || !line.Contains("  ")) continue;

            Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3}  [A-Z]+ ", line);
        }
    }

    [Fact]
    public void TurningRowsOffLeavesTheCountsAndSaysWhatItDid()
    {
        var log = new DiagnosticLog(_folder, includeRows: false);
        log.Rows([Row(), Row()]);

        var text = Read(log);

        Assert.DoesNotContain("TESTE0000008", text);
        Assert.Contains("row logging is off", text);
        Assert.Contains("Row logging is off", text);
    }

    [Fact]
    public void TheHeaderWarnsThatTheFileHoldsPatientData()
    {
        // The file outlives the conversation that produced it, so it carries its own warning.
        Assert.Contains("PATIENT IDENTIFIABLE DATA", Read(new DiagnosticLog(_folder)));
    }

    [Fact]
    public void RowLoggingCanBeTurnedOnAndOffWhileRunning()
    {
        var log = new DiagnosticLog(_folder);
        log.Rows([Row("FIRST")]);

        log.IncludeRows = false;
        log.Rows([Row("SECOND")]);

        log.IncludeRows = true;
        log.Rows([Row("THIRD")]);

        var text = Read(log);

        Assert.Contains("FIRST", text);
        Assert.DoesNotContain("SECOND", text);
        Assert.Contains("THIRD", text);
    }

    [Fact]
    public void AMultipleLineBlockIsStampedLineByLine()
    {
        var log = new DiagnosticLog(_folder);
        log.Block("REPORT", $"first line{Environment.NewLine}second line{Environment.NewLine}{Environment.NewLine}third line");

        var report = Lines(log, "REPORT");

        Assert.Equal(3, report.Count);
        Assert.All(report, l => Assert.Matches(@"^\d{4}-\d{2}-\d{2} ", l));
        Assert.Contains("third line", report[2]);
    }

    [Fact]
    public void ALargeLogIsRolledOverAndExactlyOnePreviousFileIsKept()
    {
        var path = Path.Combine(_folder, DiagnosticLog.FileName);
        File.WriteAllText(path, new string('x', (int)DiagnosticLog.MaximumBytes + 1));

        var log = new DiagnosticLog(_folder);

        Assert.True(File.Exists(Path.Combine(_folder, DiagnosticLog.PreviousFileName)));
        Assert.True(new FileInfo(log.FilePath).Length < DiagnosticLog.MaximumBytes);

        // A second rollover replaces the previous file rather than piling up: an unbounded
        // heap of patient data beside an executable is not something to create by accident.
        File.WriteAllText(path, new string('y', (int)DiagnosticLog.MaximumBytes + 1));
        _ = new DiagnosticLog(_folder);

        Assert.Equal(2, Directory.GetFiles(_folder, "*.log").Length);
    }

    [Fact]
    public void TwoRunsAppendRatherThanReplacing()
    {
        var first = new DiagnosticLog(_folder);
        first.Line("NOTE", "from the first run");

        var second = new DiagnosticLog(_folder);
        second.Line("NOTE", "from the second run");

        var text = Read(second);

        Assert.Contains("from the first run", text);
        Assert.Contains("from the second run", text);
    }

    [Fact]
    public void ARowWithLineBreaksStaysOnOneLine()
    {
        // A free text description from a server can contain anything at all, and a line
        // break in one would split a row into two and lose its timestamp.
        var log = new DiagnosticLog(_folder);
        log.Rows([Row(stepDescription: $"first{Environment.NewLine}second")]);

        var rows = Lines(log, "ROW");

        Assert.Single(rows);
        Assert.Contains("first second", rows[0]);
    }
}
