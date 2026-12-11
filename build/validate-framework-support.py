#!/usr/bin/env python3
"""
Fails, or warns loudly, when this product targets a .NET version that no longer gets
security fixes.

WHY THIS EXISTS. Every executable this repository ships is published self contained, so a
copy of the .NET runtime is inside each one and runs on a hospital workstation. When a
channel reaches end of life, Microsoft stops issuing security fixes for it, and a self
contained application cannot be patched by updating the machine: the fix has to be rebuilt
and redistributed. There is nothing in a compiler, a test or a NuGet audit that notices
this. A product can sit for a year on an unpatched runtime with every check green, which is
exactly what happened here: .NET 8 went out of support on 10 November 2026 and the build
said nothing for a month. This check is why the next one will not be silent; the move to
.NET 10 is why there is nothing to be silent about today.

HOW IT BEHAVES. An out of support channel fails the build. If one is listed in
ACKNOWLEDGED with a review date, it is a loud warning until that date and a failure after
it, because stopping all work on a repository is not a proportionate response to a decision
that takes weeks to carry out, while a deadline nobody wrote down is not a deadline. The
list is empty today: the product targets .NET 10, which is supported until November 2028.

An unknown channel also fails, because a channel this table has never heard of is more
likely a table that was never updated than a version of .NET nobody has written down.

THE DATES are from Microsoft's own release metadata, not from memory:
    https://raw.githubusercontent.com/dotnet/core/main/release-notes/releases-index.json
read on 2026-12-11. They are copied here rather than fetched, so the check works on a build
machine with no internet and gives the same answer twice.

IT ALSO CATCHES A FRAMEWORK WRITTEN INTO A PATH. Two verification scripts held a build
output path with the old framework spelled out in it, so the move to .NET 10 turned them
into a red build reporting "the command line front end was not produced": it had been
produced, one directory along. Same rot, same cure, and the check that knows which
frameworks are in use is the one that can see it.

This paragraph deliberately describes that path instead of quoting it. The scan has no
exception for this file, so a literal example here would be a finding, and a check that
skips its own source is a check nobody can trust about its own source.

Usage:  python3 build/validate-framework-support.py [repository-root]
Exit:   0 when every target framework is supported, or acknowledged and not yet due.
        1 when one is out of support and past its review date, or is unknown.
"""

from __future__ import annotations

import datetime as dt
import re
import sys
from pathlib import Path

# channel -> end of life. A channel absent from this table is treated as unknown.
EOL_DATES = {
    "6.0": dt.date(2024, 11, 12),
    "7.0": dt.date(2024, 5, 14),
    "8.0": dt.date(2026, 11, 10),
    "9.0": dt.date(2026, 11, 10),
    "10.0": dt.date(2028, 11, 14),
    "11.0": dt.date(2028, 11, 14),
}

# An out of support channel this product knowingly still targets, with the date by which
# the decision has to be made. Empty, and meant to stay empty: the product moved to .NET 10
# the same day this check was written, so nothing here is out of support.
#
# It is kept rather than deleted because it is the part that makes the check usable. An
# entry buys time with a deadline attached, which is what a platform migration needs; the
# alternative, a check that can only fail, is a check somebody deletes the first time it is
# inconvenient. The 8.0 entry that was briefly here is in the history, as is what it said.
ACKNOWLEDGED: dict[str, dict[str, object]] = {}

TARGET = re.compile(r"<TargetFramework>\s*([^<]+?)\s*</TargetFramework>")
TARGETS = re.compile(r"<TargetFrameworks>\s*([^<]+?)\s*</TargetFrameworks>")


def channel_of(framework: str) -> str | None:
    """The channel a target framework belongs to, or None when it is not a .NET 5+ one."""
    match = re.fullmatch(r"net(\d+\.\d+)(?:-[a-z0-9.]+)?", framework.strip())

    return match.group(1) if match else None


def frameworks(root: Path) -> dict[str, list[str]]:
    """Every target framework used, mapped to the projects using it."""
    found: dict[str, list[str]] = {}

    for project in sorted(root.rglob("*.csproj")):
        if any(part in {"bin", "obj"} for part in project.parts):
            continue

        text = project.read_text(encoding="utf-8")
        values: list[str] = []

        for pattern in (TARGET, TARGETS):
            for hit in pattern.findall(text):
                values.extend(v for v in hit.split(";") if v.strip())

        for value in values:
            found.setdefault(value.strip(), []).append(str(project.relative_to(root)))

    return found


LITERAL_IN_PATH = re.compile(r"(?:bin|obj)[\\/](?:Release|Debug)[\\/](net\d+\.\d+(?:-[a-z0-9.]+)?)")

# Files worth scanning for a build output path with a framework written into it. Scripts
# and workflows only: a document naming an old framework is wrong but harmless, while a
# script naming one fails the build in a way that reads as something else entirely.
SCANNED = ("*.sh", "*.ps1", "*.bat", "*.cmd", "*.yml", "*.yaml", "*.py", "*.iss")


def stale_paths(root: Path, in_use: set[str]) -> list[str]:
    """Build output paths naming a framework no project targets."""
    found: list[str] = []

    for pattern in SCANNED:
        for script in sorted(root.rglob(pattern)):
            if any(part in {"bin", "obj", ".git"} for part in script.parts):
                continue

            try:
                text = script.read_text(encoding="utf-8")
            except (UnicodeDecodeError, OSError):
                continue

            for line, content in enumerate(text.splitlines(), start=1):
                for match in LITERAL_IN_PATH.finditer(content):
                    if match.group(1) not in in_use:
                        found.append(
                            f"{script.relative_to(root)}:{line} names {match.group(1)} "
                            "in a build output path, and no project targets it"
                        )

    return found


def main() -> int:
    root = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else Path(__file__).resolve().parent.parent
    today = dt.date.today()
    used = frameworks(root)

    if not used:
        print("No project files were found, so no target framework could be checked.", file=sys.stderr)
        return 1

    stale = stale_paths(root, set(used))
    unknown: list[str] = []
    overdue: list[str] = []
    warned: list[str] = []
    supported = 0

    for framework, projects in sorted(used.items()):
        channel = channel_of(framework)

        if channel is None:
            # A framework such as netstandard2.0 has no support channel of its own.
            continue

        eol = EOL_DATES.get(channel)

        if eol is None:
            unknown.append(f"{framework} (channel {channel}), used by {len(projects)} project(s)")
            continue

        if eol >= today:
            supported += 1
            continue

        note = ACKNOWLEDGED.get(channel)

        if note is None:
            overdue.append(
                f"{framework} reached end of life on {eol}, used by {len(projects)} project(s), "
                "and is not acknowledged anywhere"
            )
            continue

        if note["review_by"] < today:
            overdue.append(
                f"{framework} reached end of life on {eol} and the review date "
                f"{note['review_by']} has passed"
            )
        else:
            warned.append(
                f"{framework}: out of support since {eol}. {len(projects)} project(s) target it. "
                f"Decision due by {note['review_by']}. {note['why']}"
            )

    for line in warned:
        print(f"    WARNING  {line}")

    if stale:
        print()
        print("A script points at build output for a framework nothing targets:", file=sys.stderr)

        for line in stale:
            print(f"    {line}", file=sys.stderr)

        print(
            "\nRead the framework from the project file instead of writing it down, as "
            "build/verify-against-dcmtk.sh does. A path like this does not fail where it is "
            "wrong: it fails later, saying the thing it was looking for was never built.",
            file=sys.stderr,
        )

    if unknown or overdue:
        print()
        print("The target frameworks are not acceptable:", file=sys.stderr)

        for line in unknown + overdue:
            print(f"    {line}", file=sys.stderr)

        print(
            "\nEvery executable here is published self contained, so the runtime inside it "
            "cannot be patched by updating the workstation. Either move off the channel or, "
            "if the decision is genuinely still open, record it in ACKNOWLEDGED in this file "
            "with a date it has to be made by.",
            file=sys.stderr,
        )
        return 1

    if stale:
        return 1

    if warned:
        print(f"Target frameworks: {supported} supported, {len(warned)} out of support and acknowledged.")
    else:
        print(f"Target framework support OK ({supported} supported framework(s), none out of support)")

    return 0


if __name__ == "__main__":
    sys.exit(main())
