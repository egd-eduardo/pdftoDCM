# Worklist Explorer

A read only diagnostic tool that asks a DICOM Modality Worklist the plainest possible
question and shows everything that comes back, together with exactly what was asked.

It sends C-ECHO and C-FIND only. There is no code path for C-STORE, N-CREATE, N-SET or MPPS;
the whole network surface is in `src/WorklistExplorer.Core/Dicom/DicomConnection.cs` and
`WorklistQueryRunner.cs`.

## Structure

| Project | Target | Purpose |
|---|---|---|
| `WorklistExplorer.Core` | net10.0, fo-dicom 5.2.2 | Configuration reader (read only), query builder, C-FIND runner, diagnostic report, raw dump, local name folding, CSV, page arithmetic |
| `WorklistExplorer.Cli` | net10.0 | Console mode: same configuration, CSV out, full report on screen |
| `WorklistExplorer.Wpf` | net10.0-windows | Window with server list, date mode, paged grid, exports, raw mode |

## Build and publish (Windows, .NET 10 SDK)

```
publish.cmd
```

produces `publish\WorklistExplorer.exe` (window) and `publish\WorklistExplorer.Cli.exe`
(console), both self contained single files for win-x64.

## Console examples

```
WorklistExplorer.Cli --host 10.0.0.5 --port 104 --called WORKLIST --calling PDF2DCM --save-settings --echo
WorklistExplorer.Cli --out all.csv          (uses the saved servers when there are any)
WorklistExplorer.Cli --list
WorklistExplorer.Cli --clear-filters --out plain.csv
WorklistExplorer.Cli --date range --from 2025-12-01 --to 2025-12-31 --clear-filters --raw D:\secure\raw
WorklistExplorer.Cli --host 10.0.0.5 --port 104 --called WORKLIST --calling PDF2DCM --echo
```

Exit code 0: rows returned. 1: every server answered with nothing. 2: a failure, a non
Success final status, or the ceiling was reached.

## Behaviour worth knowing

* **Filters.** Imported `Modality` and `ScheduledStationAeTitle` are sent as imported by
  default, so the first query reproduces the other application's question. They are shown in
  red in the window; *Clear modality and station filters* (or `--clear-filters`) sends them
  empty. The configuration file is never changed.
* **Dates.** Default is any date, which sends a zero length Scheduled Procedure Step Start
  Date. The file's own `DateRange` is displayed for comparison but not used.
* **Ceiling.** Default 1 000 000 rows per server. Beyond it, rows are still received and
  counted, but not kept; the screen, the report and the exit code all say so.
* **Timeout.** `TimeoutSeconds` is an inactivity timeout, reset by every response, so a long
  but steady answer is never cut short.
* **Discards.** A pending response is discarded only when it carries no dataset or its
  dataset cannot be read; each discard is reported with its reason and response number.
  A response without a step sequence is kept as a row with empty step fields and a remark.
* **Its own settings, beside the program.** `WorklistExplorer.settings.json` sits in the
  folder the executable is in. It holds the servers, the date mode, the page size and the
  ceiling, and it is written only when you press *Save settings* or pass `--save-settings`.
  The window opens with those servers when the file has any, and falls back to importing the
  PDF to DICOM configuration when it has none, which is the first run. Saved servers win on
  purpose: re-importing on top of them would quietly put back a modality filter you had
  cleared, which is the thing this tool exists to expose.

  Copy the folder to a workstation and everything travels with it. If the folder cannot be
  written to, Program Files being the usual reason, the per user application data folder is
  used instead and the tool says so on screen rather than failing when you press Save.

* **One log, beside the program, meant to be tailed.** `WorklistExplorer.log` in that same
  folder, plain text, appended across runs with a banner between them, and a fixed name so
  BareTail or any other tail viewer can follow one path. Every line carries a timestamp and
  one of a few fixed kinds, so highlighting can be set up once:

  ```
  2026-11-23 02:40:38.294  ECHO     Teste: C-ECHO to TESTWL@10.0.0.5:104 answered Success
  2026-11-23 02:40:45.880  ASK      Console query against 1 server(s); dates any date; ceiling 1,000,000
  2026-11-23 02:40:46.018  ROW      Teste | P0000042 | GONÇALVES^JOÃO MIGUEL | 19700903 | M | ACC000042 | 20251204 | 091500 | OT | CT1 | Relatório de Consulta | 1.2.3.4 | 42
  ```

  **Every returned row is written, so this file holds patient identifiable data**, and its own
  header says so. That is the point: a log of counts cannot answer "is the examination from
  last December in there". Untick *Log every entry*, or pass `--no-row-log`, to keep the
  questions, the counts and the statuses only, which is the version that can be sent to
  somebody else. The file rolls over at 20 MB and exactly one previous file is kept.

  Filtering in a tail viewer: match `  ROW ` with the two leading spaces. The header line
  explains the ROW columns and therefore contains the word on its own.

## How this differs from the application's own worklist query

Compared key by key against `WorklistService.BuildQuery` in `PdfToDicom.Core`. **Both send
the same eighteen keys**, the same nine top level return keys, the same seven inside one
`ScheduledProcedureStepSequence` item, the same `SpecificCharacterSet` of `ISO_IR 192`, the
same SOP class, the same query retrieve level of not applicable, and the same effective
priority. Nothing is asked for by one and not the other, so a row this tool sees and the
application does not is not explained by a missing key.

Four differences remain, and each one matters when reading an answer:

| | Application | This tool |
|---|---|---|
| `PatientName`, `PatientID` | The operator's text. Contains matching wraps it as `*text*`, and a search that returns nothing is retried with these two emptied and the rows matched locally, ignoring case and accents | Always empty. There is no patient filter, so the question is deliberately the widest one |
| `Modality`, `ScheduledStationAETitle` | Trimmed before sending | Sent exactly as the file holds them. A stray space in the configuration is therefore sent, which a literally matching server will not match. That is on purpose, since the point is to show what the file would ask, but it is the one case where this tool can find less than the application |
| `ScheduledProcedureStepStartDate` | Empty for any date, a plain `yyyyMMdd` for one day, `from-to` for a range. Suppressed entirely when a patient ID was typed, so an old examination can be found by number. An explicit range missing one end is completed with today | The same three forms, and additionally an open ended `from-` or `-to`, which the application cannot express |
| Dataset validation | Left on | `NotValidated()` on both datasets, so the string shown is exactly the string sent |

The last row was checked rather than assumed: fo-dicom 5.2.2 accepts `20251101-20261119` and
`-20251231` in a validated `DA` element, so the application is not at risk from its own
ranges and the flag only guarantees that this tool can never alter a value on the way out.

## Verification status

Compiled against the real **fo-dicom 5.2.2**, the version `PdfToDicom.Core` uses, with no
errors and no warnings, and exercised end to end against `PdfToDicom.TestWorklistServer`:
509 pending responses, 509 rows kept, none discarded, `ISO_IR 192` declared on every
response, final status Success, and a step scheduled on 2025-12-04 present in the CSV with
its accents intact.

The three fo-dicom members this file previously flagged as unverified are all correct as
written, confirmed by reflection against the 5.2.2 assembly:

1. `DefaultTlsInitiator` is in `FellowOakDicom.Network.Tls` and has `IgnoreSslPolicyErrors`;
   `DicomClientFactory.Create(string host, int port, ITlsInitiator tlsInitiator, string callingAe, string calledAe)`
   exists. **Compile verified only**: no TLS worklist server was available, so the branch has
   not been exercised.
2. `IDicomClient.ClientOptions.AssociationRequestTimeoutInMs` exists and is settable.
3. `IDicomClient.SendAsync(CancellationToken cancellationToken, DicomClientCancellationMode cancellationMode)`
   exists, and `DicomClientCancellationMode.ImmediatelyReleaseAssociation` is a member.

**The WPF window has still not been compiled or run.** It is now part of
`PDF to DICOM.sln`, so continuous integration compiles it on its Windows runners, which is
evidence that it builds and none at all that it opens. Its twenty three event handlers were
checked against the XAML by hand; nothing else about it has been verified.
