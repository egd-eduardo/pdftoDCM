using System.Text.Json;

using WorklistExplorer.Core.Configuration;
using WorklistExplorer.Core.Query;

using Xunit;

namespace WorklistExplorer.Core.Tests;

/// <summary>
/// The settings file this tool owns, which is the one file it is allowed to write.
/// </summary>
public sealed class LocalSettingsTests : IDisposable
{
    private readonly string _folder = Path.Combine(
        Path.GetTempPath(), "worklist-explorer-tests", Guid.NewGuid().ToString("N"));

    public LocalSettingsTests() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        try { Directory.Delete(_folder, recursive: true); } catch { /* a leftover temp folder is not a test failure */ }
    }

    private string SettingsPath => Path.Combine(_folder, LocalSettings.FileName);

    private static LocalSettings WithOneServer() => new()
    {
        Servers =
        [
            new SavedServer
            {
                Name = "Radiologia",
                Host = "10.0.0.5",
                Port = 104,
                CalledAeTitle = "WORKLIST",
                CallingAeTitle = "PDF2DCM",
                Modality = "OT",
                ScheduledStationAeTitle = "CT1",
                TimeoutSeconds = 45,
                UseTls = true,
                AcceptAnyTlsCertificate = true,
                Selected = false
            }
        ],
        DateMode = nameof(DateMode.LastSevenDays),
        PageSize = 250,
        Ceiling = 12345,
        LogEveryEntry = false
    };

    [Fact]
    public void EverySettingSurvivesBeingWrittenAndReadBack()
    {
        // Every field, not a sample of them. A settings file that loses one value loses it
        // silently, and the value most likely to be lost is the one somebody set once.
        WithOneServer().Save(SettingsPath);

        LocalSettings read = LocalSettings.Load(_folder).Settings;
        SavedServer server = Assert.Single(read.Servers);

        Assert.Equal("Radiologia", server.Name);
        Assert.Equal("10.0.0.5", server.Host);
        Assert.Equal(104, server.Port);
        Assert.Equal("WORKLIST", server.CalledAeTitle);
        Assert.Equal("PDF2DCM", server.CallingAeTitle);
        Assert.Equal("OT", server.Modality);
        Assert.Equal("CT1", server.ScheduledStationAeTitle);
        Assert.Equal(45, server.TimeoutSeconds);
        Assert.True(server.UseTls);
        Assert.True(server.AcceptAnyTlsCertificate);
        Assert.False(server.Selected);

        Assert.Equal(nameof(DateMode.LastSevenDays), read.DateMode);
        Assert.Equal(DateMode.LastSevenDays, read.ResolveDateMode());
        Assert.Equal(250, read.PageSize);
        Assert.Equal(12345, read.Ceiling);
        Assert.False(read.LogEveryEntry);
    }

    [Fact]
    public void AServerSurvivesTheRoundTripThroughTheWindowsOwnType()
    {
        // The window holds QueryTarget and the file holds SavedServer, so the conversion
        // between them is where a filter could be dropped on the way to disk.
        QueryTarget target = WithOneServer().Servers[0].ToTarget();

        Assert.Equal("saved here", target.Origin);
        Assert.Equal("OT", target.Modality);
        Assert.Equal("CT1", target.ScheduledStationAeTitle);
        Assert.False(target.Selected);

        SavedServer back = SavedServer.From(target);

        Assert.Equal("10.0.0.5", back.Host);
        Assert.Equal(45, back.TimeoutSeconds);
        Assert.True(back.UseTls);
    }

    [Fact]
    public void NoSettingsFileIsNotAnError()
    {
        LocalSettings.LoadResult result = LocalSettings.Load(_folder);

        Assert.False(result.Existed);
        Assert.Empty(result.Settings.Servers);
        Assert.Contains("No settings file yet", result.Note);

        // The defaults have to be usable, since this is what a first run gets.
        Assert.Equal(DateMode.AnyDate, result.Settings.ResolveDateMode());
        Assert.True(result.Settings.LogEveryEntry);
        Assert.True(result.Settings.PageSize > 0);
    }

    [Fact]
    public void AnUnreadableFileStartsTheToolRatherThanStoppingIt()
    {
        File.WriteAllText(SettingsPath, "{ this is not json");

        LocalSettings.LoadResult result = LocalSettings.Load(_folder);

        Assert.True(result.Existed);
        Assert.Empty(result.Settings.Servers);
        Assert.Contains("could not be read", result.Note);

        // And the file is left alone, so whoever wrote it can still look at it.
        Assert.Equal("{ this is not json", File.ReadAllText(SettingsPath));
    }

    [Fact]
    public void AnEntryWithNoHostIsDroppedAndSaidSo()
    {
        var settings = WithOneServer();
        settings.Servers.Add(new SavedServer { Name = "half typed", Host = "   " });
        settings.Save(SettingsPath);

        LocalSettings.LoadResult result = LocalSettings.Load(_folder);

        Assert.Single(result.Settings.Servers);
        Assert.Contains("1 entry with no host was ignored", result.Note);
    }

    [Fact]
    public void SavingLeavesNoHalfWrittenFileBehind()
    {
        // Written to a temporary name and moved into place, so a settings file is never
        // found truncated. A truncated one reads as "no servers", which looks exactly like
        // somebody's configuration having been thrown away.
        WithOneServer().Save(SettingsPath);

        Assert.True(File.Exists(SettingsPath));
        Assert.Empty(Directory.GetFiles(_folder, "*.writing"));

        // Saving again over an existing file works, which is the ordinary case.
        var second = WithOneServer();
        second.Servers[0].Name = "Cardiologia";
        second.Save(SettingsPath);

        Assert.Equal("Cardiologia", Assert.Single(LocalSettings.Load(_folder).Settings.Servers).Name);
    }

    [Fact]
    public void TheFileIsPlainReadableJsonWithTheNamesAsWritten()
    {
        // Somebody will edit this by hand on a workstation with no tooling, so the property
        // names have to be the ones in the file and the layout has to be readable.
        WithOneServer().Save(SettingsPath);

        var text = File.ReadAllText(SettingsPath);

        Assert.Contains("\"Servers\"", text);
        Assert.Contains("\"CalledAeTitle\": \"WORKLIST\"", text);
        Assert.Contains(Environment.NewLine, text);

        using var document = JsonDocument.Parse(text);
        Assert.Equal(JsonValueKind.Array, document.RootElement.GetProperty("Servers").ValueKind);
    }

    [Fact]
    public void AnUnknownDateModeFallsBackToAnyDate()
    {
        // The widest question is the safe fallback: it excludes nothing, so a misspelt
        // setting cannot quietly hide an examination.
        var settings = new LocalSettings { DateMode = "LastFortnight" };

        Assert.Equal(DateMode.AnyDate, settings.ResolveDateMode());
    }

    [Fact]
    public void TheFolderBesideTheProgramIsUsedWhenItCanBeWritten()
    {
        Assert.True(ToolFolder.CanWriteTo(_folder, out var reason), reason);
        Assert.Equal("", reason);
    }

    [Fact]
    public void AFolderThatCannotBeWrittenIsReportedRatherThanThrowing()
    {
        // A file where a folder should be is the portable way to make a directory
        // unusable; a permission denial is not reproducible as root on a build agent.
        var blocked = Path.Combine(_folder, "not-a-folder");
        File.WriteAllText(blocked, "x");

        Assert.False(ToolFolder.CanWriteTo(blocked, out var reason));
        Assert.NotEqual("", reason);
    }
}
