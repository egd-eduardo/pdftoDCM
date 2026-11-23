namespace WorklistExplorer.Core.Configuration;

/// <summary>
/// The folder the tool keeps its own files in: its settings and its log.
/// </summary>
/// <remarks>
/// <para>
/// Beside the executable, which is what somebody carrying this on a memory stick to a
/// workstation expects. Copy one folder, run it, and the settings and the log are in that
/// same folder rather than scattered under a profile directory nobody will think to look in.
/// </para>
/// <para>
/// <b>Which property gives that folder.</b> <see cref="AppContext.BaseDirectory"/>, which on
/// .NET 5 and later is the folder holding the single file executable rather than the
/// temporary directory its native libraries are extracted to. That is the one case worth
/// knowing about, since it was the extraction directory on .NET Core 3.
/// </para>
/// <para>
/// <see cref="Environment.ProcessPath"/> is deliberately <b>not</b> used first, and this was
/// found by running the tool rather than by reasoning about it. Started as
/// <c>dotnet WorklistExplorer.Cli.dll</c>, which is how it runs from a development checkout,
/// the process is the dotnet host, so its folder is the .NET installation directory: the
/// settings file and the log were written into <c>/usr/lib/dotnet</c>. On a workstation that
/// would be Program Files, where the write fails and the fallback quietly takes over, so the
/// files would appear in neither place anybody looked. The process path is kept only as a
/// fallback for a host that leaves the base directory empty.
/// </para>
/// <para>
/// <b>Why writability is probed rather than assumed.</b> A tool run from Program Files, from
/// a read only share or from a locked down workstation cannot write beside itself, and the
/// failure would otherwise arrive as an exception at the moment somebody pressed Save. The
/// fallback is the per user application data folder, and whichever is used is reported.
/// </para>
/// </remarks>
public static class ToolFolder
{
    /// <summary>The folder holding the program's own files.</summary>
    public static string BesideExecutable
    {
        get
        {
            var baseDirectory = AppContext.BaseDirectory;

            if (!string.IsNullOrWhiteSpace(baseDirectory))
            {
                return baseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }

            var process = Environment.ProcessPath;

            if (!string.IsNullOrWhiteSpace(process))
            {
                var folder = Path.GetDirectoryName(process);
                if (!string.IsNullOrWhiteSpace(folder)) return folder;
            }

            return Directory.GetCurrentDirectory();
        }
    }

    /// <summary>The per user fallback, used when the executable's folder cannot be written.</summary>
    public static string PerUserFallback => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WorklistExplorer");

    /// <summary>
    /// Whether a file can actually be created in a folder, established by creating one.
    /// </summary>
    /// <remarks>
    /// A permission check that reads an access control list would answer a different
    /// question, since a read only medium, a full disk and a redirected folder all deny a
    /// write without denying permission. Writing a small file and deleting it answers the
    /// question that matters.
    /// </remarks>
    public static bool CanWriteTo(string folder, out string reason)
    {
        try
        {
            Directory.CreateDirectory(folder);

            var probe = Path.Combine(folder, $".worklistexplorer-write-test-{Guid.NewGuid():N}");
            File.WriteAllText(probe, "probe");
            File.Delete(probe);

            reason = "";
            return true;
        }
        catch (Exception ex)
        {
            reason = $"{ex.GetType().Name}: {ex.Message}";
            return false;
        }
    }

    /// <summary>
    /// The folder to use for the settings and the log, with a note saying which and why.
    /// </summary>
    public static (string Folder, string Note) Resolve()
    {
        var beside = BesideExecutable;

        if (CanWriteTo(beside, out var reason))
        {
            return (beside, $"Settings and log are kept beside the program, in {beside}");
        }

        var fallback = PerUserFallback;

        return (fallback,
            $"The folder holding the program cannot be written to ({reason}), " +
            $"so the settings and the log are kept in {fallback} instead. " +
            "Copy the program to a folder you own, such as the desktop, to keep everything together.");
    }
}
