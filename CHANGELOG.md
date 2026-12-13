# Changelog

## 4.0.1

**A patch release about finding things and not losing them: the worklist keeps every
scheduled step a server sends and pages through them, a patient is found whatever the
keyboard gave you while the record keeps the worklist's own spelling, a diagnostic tool
asks a worklist the plainest possible question, and the product moves to .NET 10 because
.NET 8 stopped receiving security fixes.**

No behaviour a site relies on changes, and nothing new has to be installed: the executables
were self contained before and still are, carrying the .NET 10 runtime instead of the last
.NET 8 one.


**The ImageSharp advisories were being suppressed in the one project that never reported
them.** A Windows build showed twenty five restore warnings, five advisories across five
projects, while this repository's documentation said the matter was analysed and settled. Both
were true at once: the analysis was sound and the suppression was in the wrong place.

A `NuGetAuditSuppress` item applies only to the project that declares it, and nothing is
inherited along a project reference. `PdfToDicom.Core` declares ImageSharp, so Core was
silent; `App`, `Cli`, `Integration` and both of their test projects inherit the package
through Core and each reported all five. The items now sit in `Directory.Build.props`, which
every project imports, including the temporary project WPF generates while compiling XAML,
which was complaining too. The analysis moves with them, word for word.

**Audit findings stay warnings.** They were briefly made errors, since twenty five of them had
sat unread in build logs for weeks, and that was reversed on the author's judgement: a new
advisory against any package would stop a build in the middle of unrelated work, which on a
one person product is a poor trade against a problem whose real fix is somebody reading the
log. What carries the weight instead is that an accepted advisory is named individually with
its reasoning, in the one file every project inherits, so a warning that appears is one
nobody has looked at yet.

**Both build scripts now run the framework support check.** It was added to continuous
integration and to the list in CLAUDE.md, and not to `build.ps1` or `build.sh`, so the one
place an author would notice it, their own build, was the one place it did not run.

## 4.0.1

**A patch release about finding things and not losing them: the worklist keeps every
scheduled step a server sends and pages through them, a patient is found whatever the
keyboard gave you while the record keeps the worklist's own spelling, a diagnostic tool
asks a worklist the plainest possible question, and the product moves to .NET 10 because
.NET 8 stopped receiving security fixes.**

No behaviour a site relies on changes, and nothing new has to be installed: the executables
were self contained before and still are, carrying the .NET 10 runtime instead of the last
.NET 8 one.


**The worklist could not find an older examination, and the reason was not the one it
looked like.** Reported from a site: incomplete examinations from a year back were never
fetched, one from last month did not appear either, and setting the date range to "Every
date" did not help. Three separate defects, one of them the cause of the other two looking
unfixable.

**The two search boxes did not do what they said.** They are labelled "Patient ID contains"
and "Surname contains" and the typed text was sent as an exact DICOM matching key, with no
wildcards anywhere. The surname box was the worse half: Patient's Name is `Family^Given`, so
an exact key of `Silva` does not match `Silva^Maria` on a conformant server, which is every
record with a given name in it. Typing a surname therefore found nothing at all, and typing
part of a number found nothing unless it was the whole number. That is why widening the
dates changed nothing: the identifier was excluding the patient before the date ever
mattered. The boxes now match on part of what was typed, and anything wildcarded by hand is
left exactly as typed, because the command line documents wildcards and people use them.

**The conformance statement describes what the client actually sends.** Its match key
paragraph still said `PatientID` and `PatientName` carry what the operator typed with
wildcards passed through, which was true before contains matching arrived. It now states the
`*text*` wrapping and the exception for text that already carries `*` or `?`, that a patient
identifier suppresses the scheduled date key, and that a query matching nothing is followed
by one wider query with the name keys emptied and the choosing done in the client. It also
says the two things an SCP administrator would otherwise have to take on faith: that nothing
sent is ever transliterated, and that no response is discarded to shorten an answer. Document
version 1.2.

**The product now targets .NET 10, the long term support channel, supported until November
2028.** This is the fix for the finding below rather than a modernisation: .NET 8 stopped
receiving security fixes on 10 November 2026, and because every executable here is published
self contained, the runtime inside each installer is the runtime a hospital runs, patchable
by nobody but a rebuild.

All fifteen projects move from `net8.0` and `net8.0-windows` to `net10.0` and
`net10.0-windows`. `global.json` raises the SDK floor to 10.0.100, so an 8.0 SDK no longer
builds this at all, which is the honest state rather than a hardship.
`Microsoft.Extensions.Logging.Abstractions` goes from 8.0.2 to 10.0.16: no advisory stood
against it, but sitting on an out of support line one layer down is the same mistake.
Continuous integration installs one SDK now instead of two, since an 8.0 SDK cannot build a
`net10.0` project and keeping it would only hide which SDK was in use. The test SDK goes to
17.14.2, the last of the VSTest line, because 17.12.0 predates .NET 10; 18.x was rejected on
purpose, since it makes Microsoft.Testing.Platform the default for some runners and would not
accept the spelling of `--logger trx` the workflow uses, so that jump would be a second
change wearing the first one's clothes.

**No source change was needed**, and `LangVersion` stays at 12.0, so the migration did not
quietly bring a new language version with it. A site installs nothing new: the executables
were self contained before and still are, with 10.0.x inside them instead of 8.0.34.

**Two verification scripts had the old framework written into a path**, and that is what the
first continuous integration run of the migration found. `verify-against-dcmtk.sh` and
`verify-hl7-interop.sh` both pointed at `bin/Release` with `net8.0` spelled out, so the run
failed reporting "the command line front end was not produced" when it had been produced one
directory along. Both now read the target framework out of the project file, so the next
retarget needs no edit there at all.

Worth recording how they were missed. The sweep for stale references filtered out lines
containing `/bin/` to skip build output, and a path to build output is exactly a line
containing `/bin/`: the filter hid the only two lines that mattered. The framework check now
scans scripts and workflows for a build output path naming a framework no project targets,
which is the same rot in a different disguise, and it was proved by planting one.

**What could and could not be verified here.** The sandbox this work happens in has only the
8.0 SDK, and by design it can no longer build the repository at all: `dotnet --version` now
reports that no compatible SDK was found. So the five validators were run and the 723 tests
were not, and continuous integration is the only evidence that this builds, that both WPF
windows compile, and that the tests pass on .NET 10. Opening the application on real Windows,
including the ARM64 machine, is the release step it always was, and after a runtime change it
matters more than usual rather than less.

**A security review of the dependencies and the framework, and the one real finding.** Asked
for after the .NET and ASP.NET advisories in the news. The dependencies came out clean and
the framework did not.

**ASP.NET Core does not apply at all.** There is no such dependency, direct or transitive, no
`HttpListener`, no Kestrel and no HTTP server anywhere in the product. The only listener in
the repository is the HL7 commissioning receiver, which is raw TCP in a tool that is on the
forbidden list and never ships.

**The package audit still finds exactly five advisories, all against ImageSharp, all already
suppressed by URL with the reasoning beside them.** Nothing new has appeared, and the four
"not reachable" answers were re-verified against today's source rather than taken on trust:
`HistogramEqualization`, `TiffEncoder`, `ColorProfileHandling` and `IccProfile` appear nowhere
in the solution. The fifth is still a slow decode of a file the operator chose on their own
workstation. No change needed, and section 9a still describes the position correctly.

**.NET 8 reached end of life on 10 November 2026, and that is the finding.** Microsoft's
release metadata records the 8.0 channel as `eol` with 8.0.34 as its final runtime. Every
project here targets it, and every executable is published self contained, so a copy of that
runtime is inside each installer and running on hospital workstations where nothing the site
can do will ever patch it. A build made today carries every 8.0 fix that exists, because a
self contained publish takes the newest patch and 8.0.34 is the last there will be; from now
on, any new .NET vulnerability stays unfixed in what sites are running.

Nothing in this repository noticed. The compiler, 723 tests, four validators, the DCMTK
checks and the NuGet audit were all green through the month after the support date, because
none of them knows what a support date is. `build/validate-framework-support.py` now reads
the target frameworks out of the project files and compares them with the channel dates,
copied from Microsoft's own metadata with the day they were read. It runs in continuous
integration and is in the list to run before pushing. While the channel is acknowledged in
that file it warns loudly and lets the build pass, since stopping all work is not a
proportionate answer to a decision that takes weeks; **after the review date in that file it
fails the build**, which puts the deadline in the repository instead of in somebody's memory.

`TargetLatestRuntimePatch` is now stated explicitly rather than inherited. It was already the
default for a self contained publish, so it changes nothing today, but the patch level of a
runtime nobody can update afterwards is worth deciding in writing.

The fix itself, moving to .NET 10 and its support until November 2028, is a platform change
for clinical software rather than a version bump: it alters the runtime in every installer on
every architecture and obliges a test pass on real Windows including ARM64, and the sandbox
most of this work happens in has only the 8.0 SDK, so only continuous integration can prove
such a build. It is section 9d of the technical documentation, and it is the author's
decision rather than a change to slip in.

Also corrected while checking: the technical documentation said ImageSharp 2.1.11 where the
product uses 2.1.13.

**The worklist explorer now keeps its own settings and writes a log worth watching.** Two
things it could not do: it could only take its servers from the PDF to DICOM application's
configuration, which a workstation being used to diagnose a worklist often does not have, and
its log deliberately held no rows, which meant it could say how many came back and not whether
the examination somebody was looking for was among them.

`WorklistExplorer.settings.json` now sits beside the executable. The window saves the server
list, the dates, the page size and the ceiling to it, and opens with them next time; the
console takes `--save-settings` and uses them when nothing more specific is asked for. Saved
servers win over importing, because re-importing on top of them would quietly put back a
modality filter somebody had cleared, which is the thing this tool exists to expose. The
application's configuration is still read only and still one button away.

`WorklistExplorer.log` sits in the same folder: plain text, one fixed name so a tail viewer
such as BareTail can follow it, appended across runs with a banner between them, every line
timestamped under a fixed kind, and **one line per returned row**. That makes the file hold
patient identifiable data, which its own header states in capitals; it can be turned down to
the questions, the counts and the statuses, and it rolls over at 20 MB keeping one previous
file.

Both files land beside the program so that copying one folder to a workstation takes
everything with it. A folder that cannot be written to falls back to the per user application
data folder and says so on screen, rather than failing at the moment somebody presses Save.

Two defects were found by running the tool rather than by reading it, which is the only
reason they are not still there. `--save-settings` did nothing at all when combined with
`--echo`, because the echo branch returned before the settings were written, and the first
thing anybody runs was therefore also unlogged. And "beside the program" was resolved from
the process path, which is the dotnet host when the tool is started as
`dotnet WorklistExplorer.Cli.dll`: the settings file and the log were written into the .NET
installation directory. On a workstation that would be Program Files, where the write fails
and the fallback takes over, so the files would have appeared in neither place anybody looked.

Twenty seven tests cover the two files, in a test project of its own, because this is
persistence code whose failures are silent: a settings file that comes back empty looks
exactly like somebody's configuration having been thrown away, and a log missing its rows
looks exactly like a worklist with nothing in it.

**The one click build now builds the tools as well.** `BUILD.bat` passes a new `-Tools`
switch to `build.ps1`, so a double click produces the worklist explorer, its console front
end, the test worklist server and the HL7 test receiver as self contained executables beside
the application, for both architectures. They go to `artifacts\<runtime>\tools`, which is
outside every package folder, and the packaging check already refuses a handover folder
containing any of them by name, so the build can make them and cannot hand them over. The
batch file names all four on screen with what each one does and why none belongs on a site.

The switch is off by default in `build.ps1` itself, because the release pipeline runs that
same script and what it assembles is what ships. `-Task tools` publishes them alone, which is
also how continuous integration now exercises the path: four publishes that nothing else in
the workflow touched would otherwise have been tried for the first time on somebody's desk.
On an ordinary push that check runs on win-x64 and keeps nothing.

A tag or a build asked for by hand builds them for all three architectures and uploads them,
so whoever asked can run them without installing an SDK first. Asking somebody to set up a
toolchain is a poor answer to "the examination from December is missing", and the ARM build
matters because an x64 tool under emulation is not what should be used to diagnose a worklist
on the machine this is tested on. They are uploaded as artefacts of their own, from a folder
outside every package, and the packaging check still refuses a handover folder containing any
of them by name. Their retention is seven days, the shortest used here, because this
repository is public and an artefact is a public download for as long as it exists.

The single file and self contained properties are passed on the command line rather than left
to the project files, because the explorer's own project applies them only for win-x64. An
arm64 build would otherwise have come out as a folder of loose assemblies needing an
installed runtime, which is the one thing nobody wants to arrange on a hospital workstation.

**A second implementation of the worklist question, in the repository.**
`tools/WorklistExplorer` is a read only diagnostic tool, three projects of its own, that asks
a worklist the widest possible question and shows everything that comes back beside the exact
identifier it sent. It was written from the standard rather than from this code, and it
references none of this application's projects on purpose: a tool sharing `PdfToDicom.Core`
would inherit the same query builder and could only ever agree with the application about the
thing being investigated.

It is now in `PDF to DICOM.sln` under a `tools` solution folder, so continuous integration
compiles all three projects, and it is on the same forbidden list as the two test servers. It
is not a listener; it is on the list because it exports patient data to wherever whoever runs
it points it, so handing it to a site is a decision to take by copying the executable.

Compiled against fo-dicom 5.2.2, the version this application uses, with no errors and no
warnings, and run end to end against the test worklist server: 509 responses, 509 rows, none
discarded, and the step scheduled on 2025-12-04 present with its accents intact. The three
fo-dicom members its own notes flagged as unverified are correct as written. The window has
still not been opened by anybody, and its README says so.

Compared key by key with `WorklistService.BuildQuery`, the two send **the same eighteen
keys**, so a row one sees and the other does not is not explained by a missing key. The four
differences that remain are in the values, and they are written down in the tool's README:
the application sends the operator's name and identifier filters where the tool always sends
them empty; the application trims the modality and station filters where the tool sends them
exactly as the file holds them; the tool can express an open ended date range and the
application completes a half open one with today; and the tool builds its datasets
`NotValidated()` so the string shown is the string sent, which was checked to be cosmetic,
since fo-dicom accepts a date range in a validated element either way.

**An examination that was fetched and then thrown away.** Reported from the same site after
the matching fixes below: an examination scheduled in December 2025 still did not appear.
The query was not the problem this time. The entries were being fetched and discarded,
twice over.

The first cut was a ceiling of ten times the configured maximum, five thousand by default,
applied as responses arrived and therefore in whatever order the server chose to send them.
A department with more scheduled steps than that lost the rest before anything was sorted,
so an old examination could be received and dropped without ever being counted. The ceiling
is now a fixed fifty thousand, unrelated to how many a window shows, and reaching it is
written to the log as a warning and said on screen rather than being absorbed.

The second cut was the configured maximum itself. It was documented as "largest number of
entries to show" and it decided what the query kept, so the five hundred and first entry was
not shown later, it was destroyed. It now means what it said: the page size. A query holds
everything the server sent, and the window pages through it with First, Previous, Next and
Last, a line reading "Page 2 of 7, showing 501 to 1000 of 3214 found", and no entry that
cannot be reached. The setting is untouched in every site's configuration file, because
renaming the key would have reset it to the default on the next read.

Two consequences came with it. Column sorting is switched off while there is more than one
page, because sorting five hundred rows out of three thousand reorders what is visible and
presents it as the whole answer, which is the same defect as cutting a list before sorting
it approached from the other side. And "one result selects itself" now counts the whole
result rather than the page, since a page holding one row with nineteen pages behind it is
not one result.

The arithmetic lives in `WorklistPaging` in the Core assembly rather than in the view model,
with fourteen tests over it. The view models have no automated coverage, an off by one here
is a patient nobody can scroll to, and 3.3.0 is the precedent for what untested view model
code does in a release.

**The command line can now ask for the dates, and print everything.** `--date-range today`,
`yesterday`, `week` or `any` applies to one query and leaves the saved setting alone, and
`--all` prints every entry rather than one page of them, with a note saying how many were
found and how many printed when it does not. This is the shortest way to establish whether a
server returns an old scheduled step at all, which is a different question from whether this
software then displays it, and the two could not be separated from the window alone.

**The test worklist server can reproduce the report.** Every entry it served was scheduled
today, so a defect about old examinations could be read about and not reproduced. Its entries
are now spread over the preceding year, with roughly a quarter today so that asking for today
still returns a usable list, and two fixed entries scheduled a year and a month ago. The
first query against it after the change found 509 entries for every date where the old code
would have kept 500, with the year old one at the top of the list.

**The search now ignores capitals and accents, and the record still gets the worklist's own
spelling.** Reported after the matching fix above: a Portuguese worklist is full of names
like GONÇALVES and JOÃO, and an operator typing `goncalves` found nothing, because DICOM
matching folds no accents and PS3.4 only permits a server to ignore case, never requires it.
So the behaviour depended on which archive the hospital bought, which is not something an
operator can be asked to know.

The strict query is still sent first, unchanged, and a server that answers it is believed.
Only when that returns nothing is a second query sent with the name keys left empty and the
rows filtered here, comparing values with accents decomposed and discarded and case folded
away. Doing the second pass only on an empty answer keeps the normal lookup as cheap as it
was and keeps the server's own matching authoritative where it works; the alternative,
fetching the day's list and filtering everything locally, would have made every search
pull rows it did not need.

What is never folded is what gets written. The folded form exists for the duration of one
comparison and is not stored, not displayed and not transmitted: the demographics are copied
from the selected row verbatim, so GONÇALVES, JOÃO MIGUEL reaches the archive with its
cedilla and its tilde, matching what the worklist holds, which is the whole point of reading
a worklist rather than a keyboard. A test asserts that, because it is the half of this that
would fail silently.

The fold maps the characters whose accent is part of the letter rather than a mark on it
(Ł Ø Đ Þ Æ Œ ß Ħ) and the Turkish dotless pair, which `ToUpperInvariant` leaves alone, so
`isik` finds IŞIK. Those are cases where decomposing does nothing, which is why they are
listed rather than relied upon.

**A patient number now ignores the dates entirely.** Asking "where is this patient's
examination" and "what is scheduled today" at the same time answers neither, and an operator
with a document in their hand is as likely to want last month's examination as today's. The
scheduled date is a column in the list, so somebody who gets several can still see which is
which, and the window says in words what was searched.

One consequence of matching on part of a number had to be closed at the same time. A single
result used to select itself, which was safe when a number matched exactly and is not when
`123` can return the only patient whose number contains it. Where a number was typed and the
single result is not that number, the row is now left to be chosen on purpose. Typing the
whole number, which is what the hint asks for, still selects itself.

**The scheduled dates are now on the worklist window**, not only in Settings behind the
protected password. Looking up one old examination is not a decision about how a workstation
should behave tomorrow, so the control changes one search and leaves the saved setting alone.
It opens showing what that server is configured with, because defaulting to today regardless
would be wrong for a site that configured something else, and defaulting to every date would
quietly undo a deliberate setting on every search.

**The list was cut in the wrong order.** The maximum number of results was applied as
responses arrived and the list was sorted afterwards, so a wide query kept whichever entries
the server happened to send first and then presented them in date order. That looks like a
complete answer and is not: the examination somebody was looking for could be absent while
the list appeared full. Entries are now collected, sorted, and then cut, with a ceiling that
still stops a runaway schedule exhausting the process.

**The message and the log line now say what was actually asked for.** Both keep their
original wording and append it, because the DICOM verification script greps these messages
and that script is worth more than the phrasing. What they add is the dates, the filters, and the modality and
scheduled station if the server has them set. A modality left over from an earlier
configuration silently excludes everything else and nothing on screen said it was there. A
log that reads "0 scheduled step(s)" could not distinguish a server that had nothing from a
query that asked about one day, which is the only question worth asking when this goes wrong.

**Enter in a password box now unlocks the page.** It went to the dialog's default button,
which is Save, so typing the settings password and pressing Enter saved the settings and
closed the dialog with the page still locked. The keystroke is marked handled, so unlocking
and saving cannot both happen on one press.

## 4.0.0

**An HL7 version 2 integration engine: a report can now tell a record system that it
exists, configured on screen rather than written into the source. Plus a clean build, a
visible way out, settings that can be carried to the next machine, a fifth of the memory,
and a build that produces both architectures and signs them.**

The major version is for the HL7 engine. Nothing about the existing behaviour changes, and
a site that configures no interface takes the same path through the same code it did in
3.4: the switch that makes any of it live is off until somebody turns it on. The number
went up because the product now does something it did not do before, and because a reader
deciding whether to upgrade should be told that rather than finding it in a minor release.

### The build

**Both architectures from one command.** `build.ps1` and `build.sh` now build win-x64 and
win-arm64 every time, because the machine a build is made on is not the machine it runs on:
the sites are 64 bit and the testing is done on a Windows on ARM virtual machine, where a
native build avoids the emulation layer. `-Runtimes` takes a list, `RID` and `RIDS` do the
same on a Mac, and `-Runtime` is kept as an alias so older notes still work.

**The command line tool is no longer built every time.** It is a second self contained
publish, as large and as slow as the application's, and a build about to be copied to a test
machine has no use for it. `-Cli`, or `CLI=1`, adds it; the release pipeline passes it so
what reaches a site is still complete. A stale one left by an earlier build is removed
rather than packaged, because shipping yesterday's tool beside today's application would be
worse than shipping none.

**A task that does the least possible**, for the loop of change something, build it, run it:

```
.\build\build.ps1 -Task app        build/build.sh app
```

No tests, no handover folder, no installer. Two signed executables and nothing else.

**Signing happens by default wherever it can**, and is not asked about. The certificate
goes in **one folder on both machines**, `~/.pdftodicom` or `%USERPROFILE%\.pdftodicom`,
under any of `codesign.pfx`, `codesign.p12`, `certificate.pfx` or `certificate.p12`, with
its password in `codesign.password` beside it if you would rather not be asked. On Windows
the certificate store is used as a fallback, so a self signed certificate still works with
no file at all. A machine with neither builds unsigned, says so, and carries on. `-Sign`
turns a missing certificate into an error for a release build, and `-NoSign` skips it.

**Both scripts can now explain themselves**, which they could not when this first shipped:
the Windows script read only the certificate store, so a certificate placed in that folder
on a Windows machine was ignored in silence, and neither script said where it had looked.

```
.\build\build.ps1 -Task signing        build/build.sh signing
```

It builds nothing and reports every path examined, what is actually in the folder when the
expected name is not there, the certificate store's contents on Windows, and which of the
two would be used.

**A password file is rarely plain text, and that cost a signing run.** PowerShell's
`> file` writes UTF-16 with a byte order mark, as does Notepad's "Unicode": handing those
bytes to `osslsigncode` offers it a password beginning `0xFF 0xFE` with a NUL between every
character, and it answers "invalid password", which sends somebody hunting for a wrong
password rather than a wrong encoding. `build.sh` now converts UTF-16 and strips a UTF-8
byte order mark; `sign.ps1` trims the trailing newline, without which the certificate fails
to open with "the password may be incorrect". Both were demonstrated failing first, against
a real certificate and all three encodings.

**The package can no longer carry signing material.** The handover check refuses any file
whose name contains `codesign`, `.pfx`, `.p12`, `.password` or `.key`. The package is
assembled from a named list of files, so none could reach it today; the check is there so
that handing a private signing key to a hospital never comes to depend on nobody writing a
wildcard. Demonstrated by planting a certificate in an assembled package and watching the
build refuse it.

**A validator failed a build it had not checked.** `validate-viewmodel-commands.py`
resolved the repository from the current directory, where the other two anchor to their own
location. Started from inside `build\`, which is what right clicking `build.ps1` does, it
looked for `build\src\**\ViewModels` and reported that a repository full of view models
held none. Every automated run starts at the repository root, so this could only appear on
somebody's own machine. It now anchors to itself and the build passes the root explicitly.

**Windows PowerShell turned that message into something unrecognisable.** Anything a
native command writes to the error stream becomes an error record there, and with
`$ErrorActionPreference` at `Stop` it terminates the build before the exit code is read, so
the failure arrived as a `NativeCommandError` wrapped around the validator's own text. Any
validator that merely warned would have failed the build the same way. The three calls now
merge the streams and let the exit code decide, which is also how a real failure gets to
report itself in plain words. PowerShell 7 never behaved that way, which is why no
automated run saw it.

**Signing stopped on a count it was not allowed to read.** `sign.ps1` asked a list of
files how many it held, and the list was not a list: the array subexpression wrapped the
names being filtered rather than the pipeline doing the filtering, so an application only
build with no installer yet, which is the ordinary case, left one plain string behind.
Windows PowerShell under `Set-StrictMode` refuses to read `Count` from a single object, so
the build died immediately after reporting the certificate it was about to sign with.
PowerShell 7 gives every object a synthetic `Count` and answers `1`, macOS and Linux never
run that script, and CI has PowerShell 7, so nothing automated could have seen it. Both
scripts are fixed, and a new check, `build/validate-powershell-strict.py`, now fails the
build on any `.Count` read of something that may not be a collection.

**`.gitignore` now covers `*.p12`, `codesign.password`, `*.password` and `password.txt`.**
It covered `*.pfx` only, while the documentation named `.p12` and `codesign.password` as
the files to create: a name a document tells somebody to use is a name that will eventually
be typed inside a repository, and that is exactly what happened.

**A defect found while doing this: a signed build was handing over an unsigned
executable.** The handover folder's copy is a hard link to the published one, so that 80 MB
is not stored three times. `osslsigncode` cannot sign in place, so it writes a second file,
and the script moved that over the original; a move unlinks the original, so the handover
copy kept the old, unsigned bytes while the file beside it was signed. The signed bytes are
now written through the existing file, and signing runs before the folder is assembled
rather than after. Both halves were demonstrated: a move leaves the two names on different
inodes, writing through leaves them on one.

Everything above was exercised end to end on a real build of both architectures: the PE
machine types checked (0x8664 and 0xAA64), the package sound with and without the command
line tool, the stale tool removed, and a throwaway certificate used to confirm that all
three copies of the executable carry the signature.

### The beginnings of an HL7 integration engine

Nothing in the application changes. A new assembly,
`src/PdfToDicom.Interop.Hl7V2`, holds the HL7 version 2 message model, the ER7 codec and
the character set rules, with 90 tests of its own. Nothing references it yet, so the
executable that is published and the files the installer carries are exactly what they
were.

**It knows nothing about message types.** An ORU is a message whose MSH-9 happens to read
ORU, and the parser cannot tell the difference. A Z segment carrying a Study Instance UID
is an ordinary segment. That is the whole point: a site specific requirement has to be
expressible as configuration, and the only way to be sure is for the layer underneath not
to know what any of it means.

**A name is never quietly changed on its way out.** The DICOM objects carry UTF-8 so that
an accented Portuguese name survives, and a receiving system confined to a single byte
code page may have no representation for the same name. Sending a correct name to the
archive and a mangled one to the record system is the class of fault this product exists to
avoid, so the default is to refuse and name the character that caused it. Transliteration
exists, and is something somebody chooses rather than something that happens.

**The message header is not an ordinary segment**, and both directions say so. Its first
field is the field separator and its second the four encoding characters, so the separator
that would divide them is the thing being declared. Reading it with the ordinary rule puts
every field one place out; writing it with the ordinary rule escapes the encoding
characters into something that declares nothing. A round trip test holds the two halves
together.

**Messages travel over MLLP, and a timeout is never reported as a success.** The transport
makes one attempt and says exactly how far it got: failed, sent, or acknowledged. Those
three are kept apart because a successful write to a socket is not acceptance by the
receiving application, and a product showing one tick for both would be lying to the person
deciding whether a report reached the record. A destination declaring that it does not
acknowledge is not waited on, since waiting for a reply that will never come turns every
success into a timeout. A silent destination that should have answered is reported as a
timeout whose outcome is unknown, never as a failure to deliver.

The transport is tested against a receiving system that misbehaves on purpose: one that
accepts a connection and says nothing, one that hangs up halfway, one that replies with
bytes that are not a frame, one that sends noise first, and one that is not there at all. A
message of two megabytes, the size an encapsulated report really is, is tested as well,
because a transport that only works for small messages fails on exactly the ones that
matter.

**Every attempt is written down, and the same report is never sent twice by accident.** A
second assembly, `src/PdfToDicom.Interop`, holds a record of each attempt: which message,
which destination, which profile and revision built it, how far it got, what came back, how
long it took, and which DICOM object it accompanies. That last field is the only thing that
ties the two halves of a conversion together, and without it an archive holding a document
and a record system that never heard of it cannot be reconciled.

Records go to one file per day, one line each, which is readable by anybody with a text
editor at three in the morning, needs no database engine and no administrator rights, and
cannot be left half updated by a power cut. A truncated last line costs that line and not
the day.

**The report itself is not kept unless a site asks for it.** The body of an ORU is a
patient's name, their identifier and the clinical text, and a file holding it is a file that
may later be attached to a support request. Keeping it helps while an interface is being
commissioned and is a disclosure waiting to happen afterwards, so it is something somebody
turns on rather than something that happens.

Duplicate protection asks the question that matters: has this exact document already reached
this exact destination? It is answered from a hash of the transmitted bytes, so no copy of
the message is needed. An attempt that failed does not count, since the whole point of a
retry is to send it again, and a destination that acknowledges nothing still counts as
delivered, since sending again would put a second copy in the record.

**A message is never sent twice because two routing rules both matched.** Rules are
considered in order and the first to name a destination wins it; a later rule naming the
same one is ignored for that destination and still applies to the others. Two overlapping
conditions are easy to write by accident, and the result otherwise is the same report
arriving twice at one system, which is a duplicate in a patient's record rather than an
untidiness.

**A failure after the bytes have left is never retried.** This is the distinction the
delivery design exists for. A refused connection means nothing arrived, so trying again
costs nothing. A timeout waiting for an acknowledgement means the message left and nobody
knows what became of it, so trying again may put a second copy of a report in a patient's
record. The two look identical to anything that only knows the attempt failed, which is how
an automatic retry quietly duplicates a document. The transport now says which happened,
the outcome has a name of its own, and the operator is told to check the destination before
resending. It is also recorded as sent, so a later identical message is stopped by the
duplicate guard just as firmly as one that certainly arrived.

**A message can be laid out against a profile and read.** Segment by segment and field by
field, with what the profile calls each field, what it requires, and anything wrong attached
to the field it is about rather than listed separately. A mandatory field that is missing is
singled out, which is the one thing somebody opens such a screen to find: it is by
definition not in the message, so an inspection built by walking the message would never
show it. A segment the profile expects and the message lacks appears too, marked absent,
rather than being quietly left out of a list.

A message that somebody pasted in can be inspected the same way, which is the other half of
what this is for: asking why a receiver rejected a sample. Two profiles can be compared
against one message, and the answer is what they disagree about rather than two lists,
because the overlap is almost always the uninteresting part.

It is reached from a new **HL7 tab in Settings, behind the same password as Destinations
and Worklist**. An inspection puts a patient's name, identifier and clinical text on screen
beside a destination's configuration, which is exactly the material that password already
guards; a button on the main window would have handed all of it to an operator with no
reason to see any of it. Nothing is sent from the page.

The logic beneath it is tested. The page itself cannot be, because the interface has no
automated coverage, so it was kept as thin as it could be: it binds to a finished answer
rather than working one out.

**A reply is read, not assumed to mean yes.** The six codes of HL7 table 0008 are
understood, the explanation in MSA-3 and in every ERR segment is kept, and the control
identifier the reply answers is checked against the one that was sent.

Three ways a message can arrive and still not be in a patient's record used to be reported
as success, and each has its own answer now. **The receiver refused it**, which is neither
a delivery nor a transport failure: retrying it unchanged would earn the same refusal, and
nothing was stored, so a corrected message may follow and the duplicate guard lets it
through. **The reply could not be read**, or **the reply was about a different message**,
which usually means two conversations have been crossed; both leave the outcome unknown and
say so rather than claiming either way. A code this build does not recognise is never taken
for a yes.

**A document can now be converted and announced in one step, and the conversion itself was
not altered to do it.** The order is a site's choice. By default the two are independent:
both happen and neither can stop the other, because the object reaching the archive and the
message reaching the record system are separate pieces of value, and letting a record system
that is down prevent an archive receiving a report turns one failure into two. A site may
instead announce only what the archive accepted, since a message carrying a Study Instance
UID that no archive holds points at nothing; or announce first and convert only once the
message landed, for a receiver that will not file an image until an order exists. That last
one is the only arrangement where an HL7 failure stops a DICOM transmission, which is why
it has to be chosen rather than arrived at.

**An HL7 failure cannot fail a conversion**, and neither can an HL7 defect: everything the
engine can throw is caught and turned into a result. A report reaching the archive matters
more than the record system hearing about it, and an exception escaping would cost both.

The conversion workflow is untouched, and that was deliberate. It is the heart of a product
in clinical use, so the new ordering lives in an assembly above it that calls it exactly as
the front ends do. A build with no HL7 destination configured takes one call with no
branches and behaves as it did before any of this existed.

**An interface can now be commissioned from a command line, and a profile written without
reading any source.** `pdftodicom hl7-check` lays a message out against a profile and names
everything the profile objects to, touching no network. `pdftodicom hl7-send` builds a
message from a profile and sends it, reporting the control identifier, the outcome and the
reason. `--no-send` prints what would go on the wire and stops, and that output feeds
straight back into `hl7-check`, so a profile can be checked against itself before anybody is
asked for a test endpoint. `--test-data` fills a message with values that are recognisable
as a test by whoever finds them: the invented patient is named ZZZTEST, because a message
that escapes into a real system during commissioning should not look like a patient nobody
can find. The command line never retries, since a retry can duplicate a document at the far
end and that is a decision somebody takes rather than a default they inherit.

`samples/hl7-oru-r01.sample.json` is a worked ORU^R01 to start from, and
`docs/Hl7IntegrationGuide.md` is the administrator's guide: every key of the profile model,
the values available as a source, the closed transform set, the character set policy with a
recommendation per region, the acknowledgement policy, what each outcome means and what to
do about it, and a table of symptoms against the first place to look.

**The guide ships, and it says what is not built.** It was written when nothing configured
the engine, and its first paragraph said so; the settings pages described further down this
entry are what made that paragraph wrong, and it now records the one limitation that
remains, which is that a rule sends to one destination from the page while the file supports
several. The guide and the worked profile are in the handover package and in the installer.
They were held back while there was no configuration surface, because a guide to something a
site cannot switch on describes a product they do not have. Where the guide points at a
commissioning tool, the simulated receiver and the verification script, it now says that a
site does not receive it, since a shipped document must not send somebody looking for
something they were not given.

**A simulated receiver, and a verification that does not mark its own work.**
`tools/PdfToDicom.Hl7TestServer` answers in each of the seven ways a real receiver can,
including answering nothing, hanging up, replying with bytes that are not a message and
acknowledging a message it was never sent. `build/verify-hl7-interop.sh` runs 47 checks
driving the command line front end against an MLLP receiver written from the standard in the
Python standard library, independently of this code: that the frame is one an unrelated
reader can find the edges of, that segments are separated by a carriage return and nothing
else, that an accented name is encoded in the character set the message declares, that
control identifiers are unique, that a refusal never reaches the wire, and that none of the
six unhappy endings is reported as success. It is weaker evidence than the DICOM side's
verification against DCMTK, which answers to an independent and widely deployed
implementation, and the script says so when it passes rather than implying otherwise.

It earned its place immediately by finding two defects that 299 unit tests did not. **A
field with components was displayed as its first component alone**, so MSH-9 read as `ORU`
and the trigger event appeared to be missing, in the command line listing and in the
Settings inspector both; somebody checking a profile against a vendor's document would have
concluded a value was absent when it was present. The delimiter fields are the exception and
are still shown raw, because encoding MSH-1 renders the field separator as the escape
sequence that stands for it. **The simulated receiver answered AA on a mistyped behaviour**,
so `--answer silnt` would have accepted every message and told somebody their sender handles
rejections correctly, having never sent one; it now refuses what it does not recognise. One
test fixture was also a separator short, which had put the message type in MSH-8 where
nothing asserted on it.

**An interface can now be configured on screen, and a conversion can announce itself.** The
HL7 page in Settings, behind the same password as Destinations and Worklist, gained three
pages beside the inspector. **Destinations** holds one entry per receiving system, including
the four application and facility names that a receiver reads from the header and whose being
wrong is the commonest reason a first message is rejected without explanation. **Routing**
holds the rules, in the order they are considered, with the conditions each one matches on.
**Profiles** installs a profile from a file, refusing one that cannot build a message rather
than listing a name no rule could ever use, and showing a profile broken by a hand edit with
the reader's objection beside it instead of leaving it out of the list.

**Nothing is sent until one switch is turned on**, and it is off by default. Commissioning an
interface means configuring a destination on a machine that also does real work, so a
destination that exists and is not yet trusted has to be able to sit there with nothing
reaching it. The switch is at the top of the Routing page rather than buried, because it is
the first thing somebody should find when asking why nothing is being sent.

**Test the connection opens a socket and sends nothing.** A test message from a settings
dialog would put a document in a patient's record to answer the question of whether a port is
open, which is not a trade anybody would make knowingly. A real test message is sent from the
command line, deliberately, with data that is recognisable as a test.

**The routing offers no patient identifier to match on.** Routing on one is not routing: it
is one patient's reports going somewhere different from everybody else's, which is a mistake
nobody should be able to configure. A rule matches on the message type and trigger event, the
modality, the study description, the document title, whether there is an accession number,
and where the document came from.

**A configuration that is both live and broken cannot be saved.** The check that runs when
the page is saved reports a rule naming a destination that no longer exists, a profile that
is not installed, a destination that is disabled, two destinations sharing an identifier, and
the switch being on with nothing enabled to send. A site part way through commissioning can
still save a configuration that does not work yet, because the switch is off and nothing is
being sent; a site that has switched it on and whose routing can send nothing has a problem
it would otherwise discover when a report went missing.

**The operator is told, in both directions.** The confirmation that reads a patient's
identity back before anything leaves the workstation now also names the record systems that
are about to be told. Afterwards the result keeps the two halves apart, and a message that
needs attention turns the status amber rather than red: a report that reached the archive and
a record system that may not have been told is not an error to be fixed by converting and
sending the document again, which would duplicate it in the archive to solve a problem that
is not there.

**The settings are a file of their own, and that was the decision.** Putting them in the main
configuration would have given the core assembly a reference to the HL7 engine, a reason to
be rebuilt whenever the engine changes, and a shape its 291 tests would have to cover. The
price is that Export settings does not carry them, so a second workstation needs the settings
file and the profile folder copied; both paths are shown on the pages. The editable form of a
destination and a rule mirrors the engine's own immutable types, which no WPF editor can bind
to, and a pair of tests compares the two property by property so that one gaining a setting
the other lacks fails on the day it happens rather than silently doing nothing.

**Two messages could be sent under the same identifier, and the duplicate guard could not
tell one document from another.** Both were found by the interoperability script, one after
the other, and both were in code that had passed its own tests.

The message control identifier was a timestamp to the second followed by a counter starting
at zero. Two processes starting in the same second therefore both produced `...0001`: two
workstations, or two runs of the command line a moment apart, could send different documents
under the same identifier, and a receiver that discards a repeated MSH-10, which is a
reasonable thing for a receiver to do, would drop the second report. The counter now starts
somewhere random, and the sequence is four characters of base 36 rather than four digits:
both fit the twenty character field, and the second leaves one chance in 1,679,616 that two
processes in the same second agree rather than one in ten thousand.

Fixing that exposed the larger one. The duplicate guard hashed the bytes that were
transmitted, which include the moment the message was built and the identifier of that
particular transmission, so every message was unique and the check could only ever match two
attempts built in the same second with the same control identifier. In other words it worked
only by virtue of the defect above, and in a hospital it would have matched nothing at all.
It now hashes the message with those two fields cleared, which is the question it was always
meant to answer: is this the same document going to the same place again. The test that
covers it pins two clocks and two sequences rather than pausing for a second, so the reason
it passes is visible.

Two further defects were found by compiling the view models against reference assemblies
rather than waiting for the Windows runner: a missing import, and a status state that did not
exist. The scratch project that did it is not part of the solution and is not committed; the
technique is worth recording, because on this repository a view model mistake otherwise waits
four minutes for CI to find it.

**Somebody who has never seen HL7 before can now get an interface working.** The three
pages had the right fields on them and told a newcomer nothing about what belongs in those
fields, which is a page that can only be used by somebody who did not need it.

Each of Profiles, Destinations and Routing now carries the four steps in order, says whether
it is required at all, and shows an example of what belongs in it. Each also has an
**Example** button. Together they produce a complete, working configuration: the shipped
ORU^R01 profile, a destination, and a rule. The destination points at **127.0.0.1**, this
computer, and can reach nothing real; an example that defaulted to a plausible looking
hospital address would eventually be saved unchanged, and the first anybody would know of it
is a message arriving somewhere nobody expected.

The example profile is embedded in the application rather than read from beside the
executable, because that file lives in a different place depending on whether the
application arrived by installer, as a handover folder or from a checkout, and a button that
works in one of the three is worse than no button. It is embedded from `samples/`, so the
example in the application and the example in the documentation cannot drift apart.

**Send a test message** answers the question the connection test cannot. The connection test
proves a port is open; this builds a real message from the profile, sends it, and reports
what came back, which is the only check that establishes whether the receiver understands
what this application produces. It is a real send, so it asks first, and the confirmation
names the host, the port, the profile and the invented patient before anything happens: if
the destination is a live record system, somebody there will see a patient called ZZZTEST.
Previously this was possible only from the command line, which is not a reasonable thing to
require of the person who has to configure the interface.

The invented patient now has one definition, shared by the command line and the page. Two
would eventually disagree, and the one that matters is the one somebody at the receiving end
is looking for.

The announcer no longer insists on the conversion workflow. Commissioning an interface means
sending messages and converting nothing, and requiring the workflow made the commissioning
half depend on eleven collaborators it never calls.

The guide gained a section 0 answering the two questions a newcomer actually asks: whether
every tab has to be filled in, which it does not, and how to test without touching anything
real, which is four steps of which the first three need nobody at the hospital. The
interoperability script gained three checks that press the example's own values through the
whole chain, because an example offered to somebody with no experience has to work exactly
as it stands.

The scope is settled: reports outbound, ORU^R01, and nothing else. The application does not
listen, and no port is opened. See `docs/Hl7IntegrationGuide.md` for how to configure one and
`docs/Hl7IntegrationArchitecture.md` for the architecture, the configuration model and the
questions still open.

### The dark scheme, and text that could not be read in it

**Text that never asked for a colour stayed black on a dark card.** Seven places took no
theme colour at all, and in the light scheme that looks exactly right, which is why it went
unnoticed: the name of the chosen document, the destination names on the send page and in
the results, the result message itself, the names in the Destinations and Worklist lists in
Settings, and a heading in the tag viewer. Every window now sets the theme's text colour at
its root, which those inherit, and so does anything added later.

**Six kinds of control were never styled, because there is no markup to style.** A row in a
grid, an item in a list, the entries in a dropdown, a grid's column headers and the Settings
tab labels are created by other controls' templates, so they took their colours from the
operating system, which stays light while the application goes dark. The worklist results
and the Settings tab strip were the worst of it. They are styled implicitly now, by type.
Only the tab needed a template of its own, because its own template paints its chrome from
the system palette and ignores the colours a setter gives it.

**A validation message kept the colour of the scheme it was born in.** A brush converter
resolves a brush once and is never asked again, so switching to the dark scheme while the
window was open left those messages at a light scheme's contrast. The colour comes from a
trigger now, which follows the scheme.

### The dropdowns that could not show what was already chosen

Six of the seven places that bind a dropdown to a value set `SelectedValue` before
`SelectedValuePath`. Attributes are applied in the order they are written, so the control
was asked to match a value against the option objects themselves before it had been told
which part of an option the value refers to; it finds nothing and clears the selection. The
seventh was written the other way round, so the correct form was known once. The order is
now correct in all seven. This is the only defect found in the patient sex selector, whose
value mapping was checked end to end and writes M, F and O correctly for male, female and
other.

### Memory

Measured on a sixty page report, by sampling the process's own resident set rather than by
reasoning about it:

| | Peak resident |
|---|---|
| Before | 629 MB |
| Reading the rasterizer's own pixel layout | 247 MB |
| With the pixel data ceiling at 64 MB | 184 MB |

And across two conversions in one process, which is what a workstation actually does:

| | After one conversion | After two |
|---|---|---|
| Before | 246 MB | 311 MB |
| Now | 106 MB | 108 MB |

**The rasterizer's pixel layout is read where it lies.** Every page used to be converted to
one known layout first, which allocated and copied a second whole page, about 8 MB each at
150 DPI, for an image that was about to be read one pixel at a time anyway. The two four
byte layouts differ only in whether red sits at offset 0 or offset 2. That change alone took
the sixty page document from 629 MB to 247 MB, and **the pixel data is byte for byte
identical**: verified by hashing all sixty page objects before and after.

A silent failure was possible here, where a red stamp arrives blue, so a new test renders a
hand written PDF of a red half over a blue half and checks the channels. It was confirmed to
fail when the offsets are swapped. Rows are now read by stride as well, so a bitmap whose
stride exceeds its width can no longer come out sheared.

**A new ceiling on page image memory, `MaximumRenderedPixelMegabytes`, default 512.** Nothing
is transmitted until every object has passed validation, because half a document in an
archive is worse than none, so a long report's page images are all live at once, and the
product ships a 32 bit build. A document over the ceiling is rendered **at a lower
resolution, never in part**: a reader shown twelve pages of a twenty page report cannot tell
that eight are missing. Below 72 DPI nothing is rendered and the log says why. The
encapsulated document, the fidelity copy, is never affected. 0 removes the ceiling.

**The memory is handed back when the work is done.** Each rendered page is a multi megabyte
array, which lives on the large object heap: not compacted by default, swept only on a
generation two collection. Left alone, the report that has just been sent stays resident,
which is what Task Manager shows as high memory use. One blocking compacting collection now
runs at the end of a conversion, where nobody is waiting; measured at 17 to 35 milliseconds
for documents from one to sixty pages.

**Two suspicions that were measured and dismissed.** Holding the generated object for the
session was thought to keep the whole thing in memory, and a file handle with it: in fact
opening a 1 MB object grows the heap by 8 KB, the large values are read on demand and no
descriptor is retained. The result lists were thought to grow across conversions; they are
cleared at the start of every run. Nothing was changed on either count, and the
investigation is written down in the technical documentation so it is not repeated.

### Export and import the archives and worklist servers

A new **Backup** page in Settings writes the configured archives and worklist servers to a
file, and reads one back on another workstation. Configure one machine, export, import on
the rest. The same thing from a rollout script:

```
pdftodicom export-settings --out \\server\share\pacs-settings.json
pdftodicom import-settings --file \\server\share\pacs-settings.json
pdftodicom import-settings --file pacs-settings.json --worklists-only --replace
```

**Only the connection settings travel, and the omission is the point.** The file holds the
destinations and the worklist servers. It does **not** hold the calling AE Title: copying
that would give two workstations one identity on the hospital network, which is the single
thing a PACS administrator will object to, and it would have happened silently. Institution,
folders, language and templates are left out for the same reason, being local to the
machine.

**Importing the same file twice changes nothing the second time.** Two entries are the same
server when the AE Title, host and port match, ignoring case and spaces, so a file left on a
shared drive can be imported by the next person to set a machine up without doubling the
list. Identifiers are not used for the comparison, because they are generated per machine;
each imported entry gets a fresh one, and a name already in use gets a number rather than
leaving two identical entries in a list somebody picks from under pressure.

**Replace** is offered for when one workstation is the reference and the rest should match
it. It asks first, defaults to No, and says how many entries it is about to discard. In the
dialog nothing is written until Save, so Cancel still abandons an import; the command line
has nobody to press Save, so it writes at once and prints what it did.

Nothing secret is in the file: neither a destination nor a worklist server holds a password.
The page is behind the same password as Destinations and Worklist all the same, because the
file discloses the addresses of clinical systems and the page can replace them wholesale.

**One defect worth recording.** `FileKind`, the marker that says a file is ours, started out
as a property default. After deserialization a property left at its default is
indistinguishable from one the file never mentioned, so *any* JSON file passed the check. A
test written to prove the refusal is what caught it. The marker is now stamped on writing,
and the property defaults to empty.

21 tests cover the transfer: the round trip, every setting of an entry surviving it through a
serializer comparison rather than a hand written list, the AE-Title-stays-home guarantee,
idempotence, name collisions, replacing one kind while leaving the other, forgetting a
worklist that was discarded, and five ways a file can be wrong.

### A door icon that closes the application

The window can be moved or sized so that its own close button sits off the screen, which
on a shared workstation leaves somebody hunting for a corner that is not there. There is
now a door icon at the right of the header, set apart from Logs, Settings and About by a
separator because it is the one button there that ends what you are doing.

It asks before closing, and the question it asks depends on what is happening:

- **Nothing in progress.** It warns that anything typed into the form and not yet sent
  will be lost.
- **A conversion or transmission in progress.** It says so plainly, warns that a document
  part way through being sent may not have been accepted by the archive, and notes that
  nothing is deleted, so the document can be sent again from the output folder. The
  default answer here is **No**.

Answer yes and the work in flight is cancelled, the folder watcher and the configuration
listener are detached, the generated DICOM object, which can run to tens of megabytes, is
released, the result and validation lists are emptied and the log is flushed to disk
before the process ends. Cancellation is **requested, not waited for**: blocking the
window until a network operation notices could hold it open for as long as the association
timeout, which is exactly what somebody pressing an exit button is trying to escape. The
process exit ends the work either way.

The window's own close button and Alt+F4 go through the same confirmation, so there is one
closing path rather than two that could drift apart.

### The ImageSharp security advisories

Five advisories stand against every ImageSharp from 2.0.0 to 4.1.1. Each was read, and
each was checked against this code rather than assumed. **Four cannot be reached here**,
and the fifth is a slow decode of a file the operator chose on their own workstation:

| Advisory | Needs | Reachable? |
|---|---|---|
| `j3p4-wp97-rph4` | TIFF as `HalfVector4` + `HistogramEqualization()` | No, never called |
| `j9gm-c75j-xc9q` | TIFF CCITT Group 3 **encoder** | No, nothing encodes TIFF |
| `jjfr-hcj7-qf5w` | TIFF CCITT Group 4 **encoder** | No, same |
| `gwg2-r3hj-4w44` | ICC parser via `Convert` or `IccProfile.Entries` | No, default `Preserve` parses nothing |
| `wmxv-xphr-5c9g` | BigTIFF EXIF IFD, a decode of several seconds | **Yes**, availability only |

They are now suppressed **individually, by advisory URL**, with that analysis recorded
beside them in the project file and in the technical documentation. A new advisory, against
this package or any other, still fails the audit: confirmed by deleting one of the five and
watching only that one reappear. The blunt `NoWarn NU1902;NU1903` was rejected because it
would hide every future package vulnerability.

**Why not just upgrade.** The fix for all five is 4.1.2, and there is none in the 2.x line.
ImageSharp 3.0 moved to the Six Labors Split License, which does grant Apache-2.0 terms
below 1M USD annual gross revenue, so the terms are probably acceptable here. But **4.x
refuses to build without a licence key**: its build targets fail outright with
*"No Six Labors license found"*. A patched ImageSharp therefore needs a key from Six Labors
first, and until somebody obtains one the choice is 2.1.13 with these suppressions or no
image support at all.

Also moved 2.1.11 to **2.1.13**, the last of the 2.x line, which is worth having regardless.

**CI now installs two SDKs.** `NuGetAuditSuppress` needs NuGet 6.12 or later, so a .NET 9
or 10 SDK; the 8.0 SDK ignores it in silence. CI gets 8.0.x for the runtime the tests need
and 10.0.x for a NuGet that honours the suppressions, so the same repository no longer
produces five warnings on a build agent and none on a developer's machine.

### The CA1416 warnings

Three in `PdfPageRenderer.cs`, unrelated to the above. PDFtoImage declares its entry points
as supported on Android 31+, Linux, macOS and Windows; this assembly targets plain `net8.0`,
which also admits browser, iOS and tvOS, so the analyzer cannot prove the calls are not
reached there.

They are not, and the concern is already handled better than an attribute could: the
renderer loads the native library and asks it for real work before anything depends on it,
and a platform where it cannot load produces a document without page images rather than a
crash. Suppressed at the class with that reasoning written out. Narrowing with
`[SupportedOSPlatform]` was the alternative and was rejected: the attribute propagates to
every caller.

### Result

`dotnet build` reports **0 warnings and 0 errors** for all four projects. 265 tests pass and
the 94 DCMTK interoperability checks pass, including the page image rendering that depends
on the packages involved.

## 3.4.0

**Naming layouts and date formats can be built by picking from a list, and the build
produces a folder to hand over rather than a zip.**

### Picking fields instead of typing braces

The File names page now offers every available field as a button. Read a real file name
from left to right, press the fields off in that order, and the layout is assembled in the
order they were pressed:

```
Patient number  →  Name  →  Accession number     gives     {PatientId}_{Name}_{AccessionNumber}
```

The separator between fields is editable, an underscore by default, because it is whatever
the sending system uses. **Add to the list** puts the finished layout in the list, and
refuses a layout the reader could not compile, so a missing brace is caught here rather
than when a document arrives.

Date of birth formats work the same way, and each button shows the format **and the same
date written in it**, because `ddMMyyyy` means nothing to most people and `21051970` is
recognised instantly.

**Both boxes remain editable by hand.** The pickers are for the common case; anything they
cannot express, a regular expression among other things, is still typed directly. The
field buttons are generated from the reader's own list of fields, so a field added later
appears without anybody having to remember.

### The build produces a folder, not a zip

- **No zip unless you ask for one.** The handover folder can be copied to a machine, or
  onto a stick, exactly as it stands. Pass `ZIP=1` to `build.sh`, or `-Zip` to
  `build.ps1`, if you want an archive as well.
- **`build/build.sh ship`** builds 64 bit and ARM in one go into `artifacts/ship/`, one
  complete folder per architecture, with a note at the top explaining which to use and how
  to tell. Copy the whole thing, or just the one folder that matches the machine.
- A subfolder per architecture rather than the executables loose together, because the
  application is called `PdfToDicom.exe` in both and two of those cannot share a folder,
  and because what gets copied should be a complete package with its documentation and
  samples rather than a bare executable.
- CI now uploads the folder rather than the zip. `actions/upload-artifact` archives
  whatever it is given, so uploading a zip produced a zip inside a zip.

### build.sh can sign, like BUILD.bat does

`build/build.sh sign`, and signing as part of `ship`, using `osslsigncode` with the
certificate as a `.pfx` or `.p12` file:

```
SIGN_PFX=~/keys/codesign.pfx build/build.sh ship
```

Timestamped against the same three servers `sign.ps1` uses, falling back to an untimestamped
signature and saying so if none can be reached. The password is never put on a command line
where the process list would show it: it is read into a file only you can read, and deleted
immediately afterwards.

**It is opt in, and the reason is worth stating.** `sign.ps1` on Windows takes the
certificate from the Windows certificate store, where the private key can be marked non
exportable and never exists as a file. There is no equivalent here, so this needs the key
*as a file* on the disk, which is a real difference in exposure. Nothing is signed unless
`SIGN_PFX` names one. If a certificate is given and `osslsigncode` is missing, the build
fails rather than quietly handing over an unsigned build that was meant to be signed.

### Notes

- 265 tests pass. Signing was verified end to end on a real 45 MB Windows executable with
  a throwaway certificate: the signature validates against its issuer, and flipping a
  single byte breaks it.

## 3.3.1

**Fixes a crash in 3.3.0: Settings would not open at all for anybody with a worklist
server configured.**

Upgrade from 3.3.0 immediately. 3.3.0 should not be used.

### What happened

The Worklist page in Settings became a list in 3.3.0, and the view model assigns the
initial selection in its constructor:

```csharp
Worklists = new ObservableCollection<WorklistConfiguration>(Working.Worklists);
SelectedWorklist = Worklists.FirstOrDefault();
```

That setter refreshes the commands whose enabled state depends on the selection. The
commands were created further down the same constructor, so the refresh ran against a
command that did not exist yet and threw a `NullReferenceException`. The dialog could not
be opened.

**It only broke where the feature was configured.** With no worklist servers,
`FirstOrDefault()` returns null, the setter short circuits and nothing happens, which is
why every automated check and every local run passed. The same code with one server
configured throws every time.

The existing destination selection has carried a null conditional call for exactly this
reason since it was written. The new one was added without it. That is the whole defect.

### What stops it happening again

- The call sites are null conditional, so the ordering inside a constructor is no longer
  something anybody has to reason about.
- The commands are now created before any property is assigned, so the guard is not the
  only thing standing in the way.
- **A new build check, `build/validate-viewmodel-commands.py`**, fails the build on any
  `RaiseCanExecuteChanged()` in a view model that is not null conditional. It was confirmed
  to catch this exact line. It runs in CI and in both build scripts, alongside the XAML
  binding validator that exists for the same class of fault: code that compiles cleanly and
  fails when a window opens.

### Also: the application now says when it changes your settings file

Asked for after this incident, and worth having regardless. Three things, and one of them
is deliberately *not* what was asked for.

- **An upgraded file says so.** When the settings were written by an earlier version they
  are upgraded in place, and the window and `pdftodicom config` now say that happened and
  that the worklist server was kept. Nothing is lost; the file on disk has simply changed
  shape, and somebody who knows what was in it should see that rather than find out later.
- **A file from a NEWER version is a warning, and is not written over.** This is the
  direction that genuinely loses settings: an older build cannot model what a newer one
  added, so saving would write the file back without it. It now says so plainly and leaves
  the file alone on load, so there is something to go back to.
- **It does not say the file is "incompatible".** It is not. An older settings file is
  upgraded correctly and always was; what failed in 3.3.0 was the dialog, not the file.
  Telling people to recreate a working configuration would cost them a worklist connection
  and a set of destinations for no reason.

**If the Settings dialog cannot be opened at all**, the message now names the settings file
and says to rename rather than delete it, so the values can be copied back. That is the
message this release would have shown instead of "Object reference not set to an instance
of an object".

### Note

The view models have no automated test coverage, because WPF cannot run on a build agent
without a desktop session. These static checks stand in for that, and this is the second
defect of this shape to reach a release. **Opening every window once on a real Windows
machine remains a release step that cannot be skipped**, and this release is the reason to
take that seriously rather than as advice.

## 3.3.0

**Several worklist servers, chosen when the worklist is opened; the destinations are now
behind the same password as the worklist; and that password was set.**

> The password was named here when this repository was private. It has been removed from
> this file because the repository is now public. Removing it does not unpublish it: it is
> in the history, so the password named in those commits must be treated as known and
> replaced.

### Several worklist servers

A hospital does not have one worklist. Radiology and cardiology are usually different
systems, and until now this application could be pointed at only one of them at a time.
The Worklist page in Settings is now a list, like Destinations: add a server, give it a
name the operator will recognise, configure it, test it.

When the worklist is opened, a **Worklist to search** box appears at the top if there is
more than one. The choice is remembered, so a department that always uses the same one
never picks it again.

- **Look a patient up by number.** Type the patient number, press Search, and a single
  match is selected ready to use. Several scheduled procedures for the same patient all
  appear so the right one can be chosen.
- **"All worklists"** asks every enabled server at once, for when somebody has a document
  in their hand and does not know which department scheduled the examination. An extra
  **Worklist** column says which server each row came from, which is what tells two
  departments' entries apart when the same patient appears in both.
- **One server being down does not hide the others.** Each reports for itself, by name, so
  a failure is visibly one department's server rather than "the worklist is down".
- **`pdftodicom worklist --worklist <name>`** queries one named server. Without it every
  configured server is queried, which is what commissioning a site wants.

**Nothing has to be retyped when upgrading.** A configuration holding the old single
`Worklist` object is migrated into the list the first time this version starts, keeping
every setting, and the file is rewritten so it happens once. This is verified against
DCMTK over a real association, because a worklist connection is agreed with another
department and tested against a live server; losing it silently would mean somebody
retyping an AE Title from memory, and a wrong AE Title offers the wrong patients.

### The destinations are protected too, and a password is now set

The one password now guards **both** the Worklist and the Destinations pages. They are the
same kind of setting: addresses and AE Titles that decide where patient data comes from and
where it goes. A mistyped destination sends a report to the wrong archive, which is as bad
as a mistyped worklist, and the same person is trusted with both.

Unlocking either page opens the other, since whoever opened one can open the other and
typing the password twice in one dialog would protect nothing. Closing Settings locks both
again. Both outcomes of an unlock attempt now go to the audit trail: one wrong attempt is a
typo, a run of them is somebody trying.

`pdftodicom settings-password` generates the verifier, and the old name
`pdftodicom worklist-password` still works. The password in effect is now pinned by a test
as well as recorded in the comment beside the verifier; they have to agree, because a
verifier that no longer matches the password everybody believes is set locks the copyright
holder out of their own software with no way to debug it.

### When the Worklist button does not appear

The button is shown only when at least one server is **enabled**, which is deliberate: a
button that always fails is worse than no button. The cost was that a site which configured
a server and left it disabled saw nothing and had nothing to read. Two things now answer
that outright:

- **`pdftodicom config`** lists every configured worklist server with its enabled state and
  then says in as many words whether the button is shown.
- **A configuration file that could not be read now says so.** It is still set aside and
  defaults still take over, because the application must always start, but the main window
  now reports it and names the file that was kept. Before this, a file hand edited into
  invalid JSON meant every destination and every worklist silently reverted to defaults,
  with the only record a text file beside the quarantined one that nobody would think to
  look for. If the worklist has ever vanished for no apparent reason, this is the first
  thing to check.

### Notes

- 265 tests pass. The interoperability script runs 94 checks against DCMTK, up
  from 84.
- The worklist servers and the destinations are stored as `Worklists` and `Destinations` in
  the configuration file; `samples/config.sample.json` is annotated with both, including
  what the migration does.

## 3.2.0

**The file name settings now have a page of their own in the dialog, and a short patient
number gets its leading zeros back.**

### A File names page in Settings

Everything that was configuration-file-only in 3.1.0 is now in **Settings**, on a **File
names** page placed after Folders, since it acts on what the monitored folder produces.
Naming layouts and date formats are edited one per line.

The page also has a **test box**. Type a real file name, press the button, and it shows
what would be read from it: which layout matched, every field, and every note the reader
produced. It uses the settings **as they are being edited**, so a layout can be got right
without saving, closing and reopening. Nothing is converted, nothing is sent, and the file
need not exist. It is `pdftodicom check-names` without the command line, and it is where a
layout agreed with another vendor should be checked against what that vendor actually
writes.

### Leading zeros on the patient number

A sending system routinely writes `77` where the hospital's record is `0000000077`. An
archive matches patients on the string, so without this the document opens a **second
record for the same person**. The patient number read from a file name is now padded with
leading zeros, **to ten digits by default**, configurable on the new page or with
`--pad-patient-id` on the command line.

Because this changes the one value that decides whose record a document joins, it is
deliberately narrow:

- **Only a value that is entirely digits is padded.** Zeros in front of `AB12` would be
  invention rather than restoration, so an identifier containing letters is left exactly as
  it was, and the reason is reported.
- **A longer value is never shortened.** The right hand end of an identifier is the part
  that tells two people apart.
- **Every padding is reported**, in the test box, in `pdftodicom check-names` and in the
  log, so the identifier written to the object is never quietly different from the one in
  the file name.

Set the width to `0` to use the number exactly as the file name has it.

### Fixed: Settings used to discard three settings on Save

The dialog edits a copy of the configuration so Cancel can discard changes. That copy was
a hand written method that assigned each property by name, and it had **silently stopped
copying three settings** as they were added: page rendering and its resolution from 2.1.0,
then the whole file name import section from 3.1.0. Opening Settings and pressing **Save**,
having changed nothing at all, reset those settings to their defaults. There was no error
and nothing in the log.

The copy is now a serialize and deserialize round trip, which cannot drift because it
enumerates the properties instead of repeating them. A test walks every setting by
reflection and compares by value, so a setting added in the future is covered the moment it
exists; it was confirmed to fail, naming the property, when the copy was deliberately
broken.

**If you configured page rendering or its resolution and later opened Settings, check those
values.** They may have been reset without your noticing.

### Notes

- Upgrading from 3.1.0 with file name import already enabled: the patient number will now
  be padded to ten digits, because that is the new default and the setting was not in your
  configuration file. Set it to `0` on the File names page if your archive stores patient
  numbers unpadded.
- 246 tests pass, up from 235. The interoperability script runs 84 checks against DCMTK, up
  from 82, and now confirms that a document named `77_JaneRoe_TEST777777.pdf` arrives at the
  archive as Patient ID `0000000077`.

## 3.1.0

**Where documents arrive from another system with the patient identifiers already in the
file name, those identifiers are now read instead of retyped.**

This is the same problem the worklist solved, approached from the other end. A worklist
needs a worklist server; a great many systems simply write a file called
`9999999999_JohnDoe_TEST123451.pdf` into a folder. Retyping what is already in that name
is pointless and it is where a report ends up in the wrong record.

**It is off by default**, and it fills the form rather than sending anything. The
confirmation before transmission is untouched, because anybody can rename a file and the
one step this application must not short circuit is the one that decides whose record a
document joins.

### What it does

- **A configurable naming layout**, written the way the names look:
  `{PatientId}_{Name}_{AccessionNumber}_{DateOfBirth}`. Tokens for Patient ID, name,
  surname, given name, accession number, date of birth and study description, plus `{*}`
  for a part to skip, and a `regex:` form for anything the tokens cannot express. Several
  layouts can be configured at once, because different sending systems name files
  differently, and the layout that reads the most fields wins rather than the first one
  listed.
- **Date of birth and accession number are optional**, since most naming schemes carry
  neither. An absent date of birth is left empty and the sex is recorded as `O`, rather
  than invented. Both attributes are Type 2, so an empty value is conformant; a guessed
  one would not be.
- **The study date is the file's creation time**, which is normally when the sending system
  issued the document. Content Date and Content Time remain the moment of conversion, so
  both facts survive.
- **The source file is put away afterwards** so it is not processed twice: moved into
  `Imported/` by default, or renamed to `report.pdf.imported` so it no longer matches
  `*.pdf`. This applies to any document the monitored folder produced, including one whose
  name said nothing and whose details were typed in by hand; what matters is that it has
  been dealt with. A file that failed always goes to `Failed/` instead, whatever the
  setting says, and so does one whose name matched no layout at all, because that one would
  otherwise be retried for ever and never looked at. Nothing is ever deleted and nothing is
  ever overwritten; a collision adds a number, then a timestamp.
- **`pdftodicom check-names`** compiles the layouts, says which are usable and why the
  others are not, and shows exactly what each file name would produce, without converting
  anything or touching a PACS. A naming layout is agreed with another vendor and then found
  to differ in practice; this is where that should be discovered.
- **`pdftodicom send --from-filename`** for unattended conversion. It **refuses** a name it
  cannot read rather than falling back to values given on the command line.
- **A new audit event**, `PATIENT_INFO_FROM_FILENAME`, recording the file name and the
  layout that interpreted it. Where a document's identifiers came from is an audit question
  in its own right.

### Notes

- A file name that matches no layout leaves the form exactly as every previous version left
  it. Nothing about the existing behaviour changed.
- A malformed layout never stops the application. It is reported, skipped, and
  `pdftodicom config` prints the reason, so a rejected layout cannot fail silently.
- The settings live in the `FilenameImport` section of the configuration file; see
  `samples/config.sample.json`, which is annotated. There is no Settings dialog page for
  them yet.

## 3.0.0

**Patient details can now be taken from a Modality Worklist, so the step where a document
is most likely to be filed against the wrong patient disappears.**

Typing a patient number by hand is the single likeliest way a report ends up in someone
else's record. Where a department has a modality worklist, the operator now presses
**From worklist...**, picks the scheduled procedure, and the Patient ID, name, date of
birth, sex, accession number and referring physician come from the order itself.

This is a major version because the worklist changes where identity comes from, not
because anything was removed. Nothing in the previous behaviour has gone: a site with no
worklist uses the application exactly as before, and the feature is disabled by default.

### What it does

- **Modality Worklist Information Model — FIND** (`1.2.840.10008.5.1.4.31`) as an SCU.
  Configured separately from the destinations, because a worklist server is usually a
  different system from the archive.
- **The order's Study Instance UID is carried into the document.** This is the most
  valuable thing the response holds: the order already created the study the images will
  land in, so the report is filed beside them rather than in a study of its own. It
  overrides study grouping exactly as a Study Instance UID typed by the operator does.
- **Configurable match keys**: Called AE Title, host, port, Calling AE Title override,
  modality and scheduled station, each of which may be left blank. Blank is not an
  incomplete setting; it is DICOM universal matching, which is what "any modality" should
  mean.
- **Date intervals**: today (the default), yesterday and today, the last seven days, any
  date, or an explicit range. A range entered backwards is put the right way round rather
  than refused.
- **Any character set.** The query declares `ISO_IR 192`, so accented and non Latin names
  come back intact rather than transliterated.
- **Search by patient number or surname**, wildcards included, or leave both blank for
  the whole list.
- **Read only.** Nothing is ever written back to the worklist, nothing is cached on disk,
  and a worklist that is unreachable never blocks anything: the operator types the
  details in as before.

### Long names

DICOM allows 64 characters for a Person Name component group, which is the whole
`Family^Given` pair and not 64 each. Some Portuguese names are longer, and no
implementation can send them whole; the limit is the standard's.

The surname is kept complete, because that is what an archive indexes and what a
clinician searches by, and the given name is shortened at a word boundary so it still
reads as a name. Where the surname alone is over the limit, it is cut at a word boundary
and the given name dropped.

This happens without interrupting anyone, as asked. It is not hidden: the worklist window
shows the name that will actually be used underneath the selected row, and every
shortening is written to the audit log with the original length, so a later question
about why a name differs from the RIS has an answer.

Middle names are not carried across. The department does not use them, and leaving them
out means they cannot consume characters the first and last name need.

### The worklist settings are locked

Pointing a workstation at the wrong worklist server does not produce an error. It
produces a list of the wrong patients, presented exactly as convincingly as the right
ones. The Worklist tab in Settings is therefore protected by a password compiled into the
executable, with no interface to change it.

What is stored is a **PBKDF2-HMAC-SHA256 verifier**, 210,000 iterations with a random
salt, not an encrypted password. A hash is strictly stronger here: anything encrypted
inside a binary must carry its key inside the binary too, and could be decrypted back to
the password. This cannot.

Stated honestly: the check runs on the workstation, so it deters a colleague who should
not be in there. It is not a defence against someone with a decompiler, and no password a
desktop application checks by itself could be.

### A test worklist server, for sites that have none

`tools/PdfToDicom.TestWorklistServer` serves seven invented scheduled procedure steps
over a real DICOM association, so the whole path can be exercised without touching
anything clinical. Its fixtures are deliberately awkward: accented names, a patient with
no given name, a 73 character name whose surname fits, and a 75 character name whose
surname alone is over the limit.

**It is never packaged**, and the build now fails outright if it, or any of the three
documents written for the copyright holder, turns up in an assembled package.

### Also in this release

- **`pdftodicom worklist`** queries the configured worklist and prints what came back,
  including the name as it would be written to the object whenever that differs. Written
  for commissioning a site: it answers "is the worklist reachable, and does it return
  what we expect?" from a machine with nothing on it but one file.
- **`pdftodicom worklist-password`** turns a password into the verifier to compile in,
  reading it without echoing so it never has to be told to anyone.
- **The interoperability script now verifies the worklist against DCMTK `wlmscpfs`**, not
  against this project's own test server. Verifying a client against our own server would
  only prove the two agree with each other.
- **The previous release is kept** under `dist/previous/2.1.0/`.

### Verified

173 automated tests, and the full interoperability script against DCMTK `storescp` and
`wlmscpfs`: the Patient ID, Accession Number and Study Instance UID come back intact, an
accented name survives the round trip, a 73 character name is shortened with the surname
kept whole, and the filters genuinely narrow the result — a wildcard matches, an unknown
Patient ID returns nothing, and a date range in the past returns nothing.

### Upgrading

Nothing to do. Existing configuration files load unchanged; the `Worklist` section is
added with the worklist disabled. Objects produced by this version carry Implementation
Version Name `PDFTODICOM_3_0`.

---

## 2.1.0

**A converted PDF now also arrives as page images, so a viewer that needs an image will
open it.**

Many PACS viewers will only launch on a study that contains an image. An Encapsulated PDF
is not an image SOP Class, so at such a site the viewer refused to open and the report
could not be read at all, however conformant the object was.

Converting one PDF now produces two series in a single study: the encapsulated document,
and one Secondary Capture image per page. The viewer opens, the report is legible on
screen, and the document remains authoritative with selectable text.

### Why the pages are rendered rather than a blank image sent

A blank placeholder would have satisfied the viewer with far less work. It was rejected:
a blank image in a patient's record is actively misleading. A clinician scanning a worklist
sees an empty thumbnail and reasonably concludes the study is empty or the acquisition
failed, so the study holding the actual report gets skipped. It would satisfy the viewer
while defeating the purpose of sending the report.

### Details

- **150 DPI by default**, which keeps body text comfortably readable and is what this was
  verified at. Configurable through `PdfRenderDotsPerInch`.
- **Greyscale when the page has no colour**, decided from the pixels rather than assumed.
  A report is usually black text on white, and storing that as RGB would triple every
  object for nothing.
- **Every page, never a subset.** Rendering only the first page would let a reader believe
  they had seen a report whose findings continue on page three.
- **Own series, same study.** The pages are numbered so a viewer pages through them in
  order, and stay distinguishable from the document.
- **Derivation Description** records that the pixels were rendered from the document in
  the same study, so an auditor need not guess why one study holds the report twice.
- **Switchable.** `RenderPdfPagesAsImages`, on the DICOM tab in Settings, restores the
  single object behaviour for a site whose viewer already displays encapsulated documents.
- **Rendering never blocks the report.** If the renderer cannot load or a document will not
  render, the failure is logged and the encapsulated PDF is produced and sent regardless.

### The first native dependency

Rendering needs PDFium, the PDF engine in Chrome, reached through PDFtoImage. PDFium is
Apache-2.0 and PDFtoImage is MIT, matching the existing licence set, and all the pieces
ship for win-x86, win-x64 and win-arm64. The alternatives were Ghostscript and MuPDF, both
AGPL, which would place conditions on every hospital receiving this software.

This is the first native code in the product and costs roughly 11 to 13 MB per executable
before compression. The command line tool now publishes with
`IncludeNativeLibrariesForSelfExtract`, which it never needed before; without that change
its single file promise would have quietly stopped being true.

### Fixed along the way

- **The interoperability check could test the wrong object.** It took the first file the
  archive stored, which with several objects arriving was no longer reliably the document.
- **Two of its checks could pass without reading anything.** They matched on the DICOM
  keyword, which `dcmdump` prints *after* the value, so the reads returned empty strings
  and comparing two empty strings succeeded. Attributes are now read by tag number.


## 2.0.1

- **Dragging an image onto the window did nothing.** The drop handler still required a
  `.pdf` extension, so every image was refused even though the window invited one and the
  Browse button accepted one. It now takes any single file and decides what it is from the
  content, as everything else in the application does.
- **A file that is neither a PDF nor an image** was reported as not having a PDF header,
  which is true and unhelpful. The message now names what can be converted.

## 2.0.0

**Images can now be converted, and several files can share one study.** The major version
reflects a new SOP Class and a new way of forming studies, not a rewrite: the PDF
conversion is unchanged and its objects are byte for byte what 1.5.5 produced.

### Images

JPEG, PNG, TIFF, BMP, GIF, WebP and TGA files are converted to **Secondary Capture Image
Storage** objects (`1.2.840.10008.5.1.4.1.1.7`), transmitted the same way documents are.

- **A multi page source, typically a scanned TIFF, becomes one DICOM image per page**, all
  sharing one series and numbered in order, so a viewer pages through them as one document.
  Single frame Secondary Capture is used rather than the multi frame SOP Classes because it
  is the most widely supported image class in the field, including on older archives.
- **Greyscale stays greyscale, decided from the pixels rather than the file format.** A
  flatbed scanner emitting an RGB JPEG of a black and white page produces a `MONOCHROME2`
  object: two thirds smaller, and nothing is lost, because if red, green and blue are equal
  in every pixel there is no colour to discard.
- **What a file is comes from its content, not its name.** A scanner that writes a TIFF and
  calls it `.jpg`, or a renamed file, converts correctly. This applies to PDFs too.
- **Lossy history is recorded.** A JPEG source sets Lossy Image Compression to `01` and the
  method to `ISO_10918_1`, because the pixels have already lost information that no later
  step recovers and a clinician judging fine detail is entitled to know it.
- **Modality for images is configured separately** from the document modality, so a site
  using `DOC` for documents does not end up labelling photographs as encapsulated documents.

Pixel data is stored uncompressed, as the documents are, so every conformant archive
accepts it and no codec library is needed. The cost is size: a twelve megapixel photograph
becomes an object of roughly 36 MB. The operator is shown the pixel dimensions before
converting, and a page beyond roughly 1.2 GB raises a warning.

### Study grouping

A new setting decides how converted files are gathered into studies:

| Mode | Behaviour |
|---|---|
| Each file in its own study | Every conversion creates a new study. **This is the default** and is what every earlier version did |
| Files for the same patient share one study | Conversions for the same Patient ID reuse one Study Instance UID |

**Each file always gets its own Series Instance UID, in both modes.** That is what keeps
the files distinguishable inside a study, and it is why grouping loses nothing: a viewer
still shows each document or image separately, it simply shows them together.

The association is held in memory and **never written to disk**. A patient returning in
three months is having a new examination, and their new report must not silently join the
study created for the old one. Changing the Patient ID, or closing the application, starts
a new study. Patient identifiers are compared exactly, including case, because they are
opaque strings from another system and treating `ab1` and `AB1` as one patient is a guess.

A Study Instance UID typed on the form, or passed as `--study-uid`, overrides grouping.

### Command line

- `--file` converts anything; `--pdf` and `--image` are accepted as the same option, since
  the content decides what the file is.
- **`--file` may be repeated** to convert several files in one run. That is what makes
  grouping usable from a script, because the association lives for one run of the tool.
- Multi page results are reported page by page.

### Executables carry their version

The standalone builds are now named `PdfToDicom-2.0.0-win-x64.exe` and so on, so a
downloaded file says which build it is without anyone opening its properties. The
executable **inside** the package and the installer stays `PdfToDicom.exe`, because the
manuals, the Start Menu shortcut and the file associations all name it; those already sit
inside a folder and an installer that carry the version.

### Under the hood

- The modules shared by both kinds of object, Patient, General Study, General Series,
  General Equipment, SC Equipment, SOP Common and the file meta information, are written in
  one place rather than two. A correction applied to one and forgotten in the other would
  land on the attributes that decide which patient a document is filed against.
- `SopClassDicomValidator` applies the rules for whichever SOP Class an object declares, so
  the workflow does not decide what kind of object it is holding in a second place.
- The image validator checks that the pixel data is exactly the length the dimensions
  promise. A viewer handed a buffer of the wrong length renders a torn image rather than
  refusing it, which is the worst outcome for a clinical image.

### Not changed

The PDF conversion path. Its objects were compared tag for tag against 1.5.5 output and are
identical, and the DCMTK interoperability check still proves the embedded PDF byte
identical to the input.

### Verification

136 tests, up from 113. The DCMTK check now also converts a hand built three page greyscale
TIFF, transmits it to a real archive, and confirms the archive stored three instances in
one series and one study with **every pixel of every page identical** after rendering back.

---

## 1.5.5

### A registered UID root

The software now owns a UID root registered with Medical Connections Ltd,
`1.2.826.0.1.3680043.9.6008`, and the "Registered UID root" field in Settings is filled in
from it rather than left for a site to complete.

- **The field is fixed and disabled.** A registered root identifies its registrant, so it
  is not a site's to set: a hospital generating identifiers beneath it would be claiming an
  arc it does not own. Anything left in `OrganizationUidRoot` by an earlier version is read
  and discarded rather than obeyed.
- **It is shown partly masked**, as `1.2.826.0.1.3680043.*.****`, and the field is disabled
  rather than merely read only, so the text cannot be selected and copied either. This
  stops the prefix being taken off a screen. It is **not** secrecy: every DICOM object the
  software produces carries UIDs built from the root, so anyone holding one can read it,
  and it is present in the executable.
- **The uniqueness undertaking is tested, not asserted.** The registration requires that
  UIDs beneath the prefix cannot be duplicated. The random component of each identifier is
  widened from twelve digits to fifteen, a thousand million million values within any one
  millisecond, and a new test generates 20,000 identifiers in a tight loop where most share
  a timestamp, so uniqueness rests entirely on that component. A generated UID is 62
  characters, two inside the 64 character limit.
- **The choice of strategy is unchanged.** UUID derived (`2.25.`) remains the default and
  is unique by construction. Select the registered root if your archive prefers identifiers
  under a registered arc.

### Two packaging faults, both of which only appeared on Windows

- **The handover folder and the installer lost the desktop application.** The two
  executables are named `PdfToDicom.exe` and `pdftodicom.exe`, which differ only in case.
  Windows filesystems are case insensitive, so copying both into one folder did not
  produce two files: the second overwrote the first and kept the first one's spelling.
  What was handed over was a `PdfToDicom.exe` that was really the command line tool, and
  double clicking it opened a console rather than the application. The installer put both
  into its application directory too, so the Start Menu shortcut had the same problem.

  The command line tool now goes into a `Command line` subfolder in both.

  This was invisible on Linux and macOS, where the two names are distinct, which is why an
  assembly verified there looked correct. The Windows build reported 11 files in the
  package where the same code on Linux reported 12.

- **The installer shipped three documents written for the copyright holder**, on building
  the software, code signing and protecting against unauthorised distribution, the last of
  which discusses the customer. It copied `docs\*` with a wildcard. It now copies the same
  named list the handover package uses.

- **The build refuses to produce either fault again.** Before the package is zipped it
  asserts that the required files are present under their exact names, and that no two
  entries differ only in case. The first catches the loss as Windows shows it, a missing
  name; the second catches it as Linux shows it, two names that cannot coexist. Both
  checks are in `build.ps1` and `build.sh`.

### Also

- **The XAML validator now checks localization keys.** A mistyped `{loc:Localize}` key does
  not throw; the localizer returns the key, so the label renders as
  `Settings.OrganizationUidRoot.Caption` on a clinical workstation. Nothing caught that
  before a user was looking at it. All 114 keys in the interface are now checked against
  the English string table on every build.

### Not changed

The conversion, validation and transmission behaviour is as in 1.5.0. 113 tests pass, six
more than 1.5.0, all six covering the registered root.

## 1.5.0

**Licensing dropped. The software is free to use, commercially and privately.**

There is no licence key, no activation, no expiry, no seat count and no feature is
withheld. No payment is due and no agreement need be signed to install and use it, on any
number of workstations, at any number of sites.

Copyright is retained. Free to use is not the same as open source: redistributing outside
your own organisation, modifying, rebranding or charging for it still need permission,
which is generally given on request. The point of that clause is knowing where the software
is running, not restricting who may run it. See [`LICENSE`](LICENSE).

### What changed

- **Licence key enforcement removed entirely.** The codec, signing, machine fingerprint,
  transmission gate, Settings tab and generator tool are gone from the code, not merely
  disabled. Nothing checks entitlement.
- **`LICENSE` rewritten** to grant free commercial and private use, with the clinical and
  no-warranty terms strengthened rather than relaxed. Supplying software free of charge
  into a clinical setting increases the need for those terms; it does not reduce it.
- **Code signing added.** `build/sign.ps1` signs the application, the command line tool and
  the installer with a self signed certificate, and `build.ps1 -Sign` runs it as part of a
  release. Every signature is timestamped, so it outlives the certificate.

  **Nothing needs to be installed.** It uses PowerShell's `Set-AuthenticodeSignature`,
  which is part of Windows. `signtool.exe` and the Windows SDK are not required.

  **Windows will still warn that the publisher is unrecognised.** A self signed certificate
  is not trusted by default and is deliberately not being deployed to client machines. What
  signing provides is tamper evidence, a consistent publisher identity, and the ability for
  anyone to verify a file is exactly what was signed. See
  [`docs/CodeSigning.md`](docs/CodeSigning.md).
- **`BUILD.bat` added**, so the application can be built by anyone with the free .NET SDK
  and no development environment. It checks prerequisites, runs the tests, refuses to build
  if any fails, and reports where the result is. See
  [`docs/BuildingItYourself.md`](docs/BuildingItYourself.md).
- **DICOM Implementation Version Name** is now `PDFTODICOM_2_0`, which is how a PACS
  administrator identifies which build produced an object.

### Upgrading

Nothing to do. A 1.5.0 build never asks for anything. Configuration files from earlier
versions are read unchanged; the obsolete `LicenceCode` setting, if present, is ignored.

### Not changed

The conversion, validation and transmission behaviour is identical to 1.1.0. The same 107
tests pass and the same end to end interoperability check against DCMTK passes, with a byte
identical PDF round trip.

---

## 1.1.0

Licence key enforcement, since removed in 1.5.0. Not recommended; use 1.5.0.

- Signed offline licence codes, entered in Settings, gating transmission only.
- Application published for x86, x64 and ARM64.

## 1.0.0

First release.

- Converts PDF documents to DICOM Encapsulated PDF (`1.2.840.10008.5.1.4.1.1.104.1`) and
  transmits them to a PACS by C-STORE, with C-ECHO verification first.
- Single window WPF interface, English and Portuguese (Portugal).
- Self contained single file deployment; no runtime installed on the workstation, no
  administrator rights to install or run.
- Per user installer with no elevation prompt.
- Folder monitoring, barcode scanner input, patient form templates, DICOM tag viewer,
  audit trail and exportable logs.
- Verified end to end against DCMTK, with the embedded PDF proven byte identical to the
  input.
