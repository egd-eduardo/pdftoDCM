using WorklistExplorer.Core.Query;
using WorklistExplorer.Core.Text;

using Xunit;

namespace WorklistExplorer.Core.Tests;

/// <summary>
/// How one returned row is written on one line, which is what somebody reads at a glance.
/// </summary>
public sealed class LogFormatTests
{
    /// <summary>
    /// One row, with the few values a test varies offered as arguments.
    /// </summary>
    /// <remarks>
    /// A factory rather than <c>with</c>: <see cref="WorklistRow"/> is a class, and turning
    /// it into a record to suit a test would give the tool's rows value equality, which
    /// nothing there asked for.
    /// </remarks>
    private static WorklistRow Row(
        string birthDate = "19700903",
        string sex = "M",
        string stepDescription = "Relatório de Consulta",
        string remarks = "") => new()
    {
        Server = "Radiologia",
        ResponseNumber = 42,
        PatientID = "P0000042",
        PatientName = "GONÇALVES^JOÃO MIGUEL",
        PatientBirthDate = birthDate,
        PatientSex = sex,
        AccessionNumber = "ACC000042",
        ScheduledProcedureStepStartDate = "20251204",
        ScheduledProcedureStepStartTime = "091500",
        Modality = "OT",
        ScheduledStationAETitle = "CT1",
        ScheduledProcedureStepDescription = stepDescription,
        RequestedProcedureDescription = "Consulta Externa",
        StudyInstanceUID = "1.2.3.4",
        Remarks = remarks
    };

    [Fact]
    public void TheLineCarriesTheFieldsSomebodyLooksForInThatOrder()
    {
        var line = LogFormat.Row(Row());

        Assert.Equal(
            "Radiologia | P0000042 | GONÇALVES^JOÃO MIGUEL | 19700903 | M | ACC000042 | " +
            "20251204 | 091500 | OT | CT1 | Relatório de Consulta | 1.2.3.4 | 42",
            line);
    }

    [Fact]
    public void AccentsSurviveExactlyAsTheServerSentThem()
    {
        // The whole point of the tool is to show the truth, so nothing here folds, trims or
        // transliterates a value on the way to the log.
        Assert.Contains("GONÇALVES^JOÃO MIGUEL", LogFormat.Row(Row()));
        Assert.Contains("Relatório", LogFormat.Row(Row()));
    }

    [Fact]
    public void AnEmptyValueIsVisiblyEmptyRatherThanNothing()
    {
        // Two adjacent separators are easy to miscount by eye, and seeing at a glance that
        // the birth date was not sent is the reason to read a line at all.
        var line = LogFormat.Row(Row(birthDate: "", sex: "   "));

        Assert.Contains("| - | - |", line);
    }

    [Fact]
    public void TheStepDescriptionWinsAndTheRequestedOneStandsInForIt()
    {
        Assert.Contains("Relatório de Consulta", LogFormat.Row(Row()));

        var withoutStep = LogFormat.Row(Row(stepDescription: ""));

        Assert.Contains("Consulta Externa", withoutStep);
    }

    [Fact]
    public void ASeparatorInsideAValueCannotSplitTheLine()
    {
        var line = LogFormat.Row(Row(stepDescription: "before | after"));

        Assert.Contains("before / after", line);
        Assert.Equal(12, line.Count(c => c == '|'));
    }

    [Fact]
    public void ARemarkIsAppendedRatherThanReplacingAField()
    {
        // A remark means the row was formed unusually, for example from a response with no
        // step sequence. Losing it would hide why a row looks half empty.
        var line = LogFormat.Row(Row(remarks: "no scheduled step sequence"));

        Assert.EndsWith("| REMARK no scheduled step sequence", line);
        Assert.Contains("P0000042", line);
    }

    [Fact]
    public void ARowIsRequired()
    {
        Assert.Throws<ArgumentNullException>(() => LogFormat.Row(null!));
    }
}
