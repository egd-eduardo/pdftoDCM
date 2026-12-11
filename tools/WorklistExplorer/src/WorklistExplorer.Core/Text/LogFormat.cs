using System.Globalization;

using WorklistExplorer.Core.Query;

namespace WorklistExplorer.Core.Text;

/// <summary>
/// How a returned row is written on one line of the log.
/// </summary>
/// <remarks>
/// <para>
/// Separate from the log itself so it can be tested without writing a file, and so the
/// window and the console cannot drift into two different shapes for the same row.
/// </para>
/// <para>
/// Pipes rather than tabs or commas. A tab viewer shows a tab as a jump of unpredictable
/// width, and a comma would turn a procedure description into several apparent fields. A
/// pipe with a space either side stays readable in a fixed width viewer and is easy to split
/// on afterwards; a value that contains one has it replaced, because a log line is read by
/// eye first and parsed second.
/// </para>
/// </remarks>
public static class LogFormat
{
    /// <summary>The order the fields appear in, which the log's header repeats.</summary>
    public static string Row(WorklistRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        var fields = new[]
        {
            row.Server,
            row.PatientID,
            row.PatientName,
            row.PatientBirthDate,
            row.PatientSex,
            row.AccessionNumber,
            row.ScheduledProcedureStepStartDate,
            row.ScheduledProcedureStepStartTime,
            row.Modality,
            row.ScheduledStationAETitle,
            Describe(row),
            row.StudyInstanceUID,
            row.ResponseNumber.ToString(CultureInfo.InvariantCulture)
        };

        var line = string.Join(" | ", fields.Select(Clean));

        return row.Remarks.Length == 0 ? line : $"{line} | REMARK {Clean(row.Remarks)}";
    }

    /// <summary>
    /// The procedure text, preferring the scheduled step's own description.
    /// </summary>
    /// <remarks>
    /// Both are logged in the CSV, and a log line that carried both would be mostly
    /// duplication: servers that populate one usually populate the other with the same words.
    /// The scheduled step's description is the one that describes what is scheduled, so it
    /// wins, and the requested procedure description is used when the step has none.
    /// </remarks>
    private static string Describe(WorklistRow row) =>
        row.ScheduledProcedureStepDescription.Length > 0
            ? row.ScheduledProcedureStepDescription
            : row.RequestedProcedureDescription;

    /// <summary>
    /// Makes one value safe to put on a line: no separators, no line breaks, visibly empty.
    /// </summary>
    /// <remarks>
    /// An empty value becomes a dash rather than nothing. Two adjacent separators are easy to
    /// miscount by eye, and the whole point of a line is that somebody can see at a glance
    /// that the birth date was not sent.
    /// </remarks>
    private static string Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "-";

        return value
            .Replace("\r\n", " ")
            .Replace('\n', ' ')
            .Replace('\r', ' ')
            .Replace('|', '/')
            .Trim();
    }
}
