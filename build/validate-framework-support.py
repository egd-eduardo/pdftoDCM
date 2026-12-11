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
said nothing for a month.

HOW IT BEHAVES. While an acknowledgement below is current, an out of support channel is a
loud warning and the build carries on, because stopping all work on a repository is not a
proportionate response to a decision that takes weeks to carry out. Once the review date
passes, it fails. That is the point: the deadline lives in the repository rather than in
somebody's memory.

An unknown channel also fails, because a channel this table has never heard of is more
likely a table that was never updated than a version of .NET nobody has written down.

THE DATES are from Microsoft's own release metadata, not from memory:
    https://raw.githubusercontent.com/dotnet/core/main/release-notes/releases-index.json
read on 2026-12-11. They are copied here rather than fetched, so the check works on a build
machine with no internet and gives the same answer twice.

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
# the decision has to be made. Eduardo's to change: shortening it makes the build fail
# sooner, and the only way to remove the entry is to move off the channel.
ACKNOWLEDGED = {
    "8.0": {
        "review_by": dt.date(2027, 2, 28),
        "why": (
            "Moving the product to .NET 10, the current long term support release, is a "
            "platform change for clinical software: it alters the runtime embedded in every "
            "installer and obliges a fresh test pass on real Windows, including ARM64. It is "
            "tracked in section 9b of the technical documentation."
        ),
    }
}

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


def main() -> int:
    root = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else Path(__file__).resolve().parent.parent
    today = dt.date.today()
    used = frameworks(root)

    if not used:
        print("No project files were found, so no target framework could be checked.", file=sys.stderr)
        return 1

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

    if warned:
        print(f"Target frameworks: {supported} supported, {len(warned)} out of support and acknowledged.")
    else:
        print(f"Target framework support OK ({supported} supported framework(s), none out of support)")

    return 0


if __name__ == "__main__":
    sys.exit(main())
