#!/usr/bin/env python3
# SPDX-License-Identifier: Apache-2.0
#
# The OpenSearch Contributors require contributions made to
# this file be licensed under the Apache-2.0 license or a
# compatible open source license.

"""Add CHANGELOG entries for NuGet package bumps merged since the last release.

Dependency update PRs (Dependabot, Mend) are merged without a CHANGELOG entry.
This script reads the package version changes from the git history and writes
one line per package under `## [Unreleased]` -> `### Dependencies`, in the
format used by earlier releases:

    - Bumps `Foo` from 1.0.0 to 1.2.0 ([#10](...), [#12](...))

PRs already linked anywhere in the Unreleased section are skipped, so running
the script again does not add duplicates.

Usage:
    python3 .github/changelog-dependencies.py            # print the new lines
    python3 .github/changelog-dependencies.py --write    # add them to CHANGELOG.md
    python3 .github/changelog-dependencies.py --since v2.4.0
"""

import argparse
import re
import subprocess
import sys
from pathlib import Path

REPO_URL = "https://github.com/opensearch-project/opensearch-net"
CHANGELOG = Path(__file__).resolve().parent.parent / "CHANGELOG.md"
PATHSPECS = ["*.props", "*.csproj", "*.fsproj"]
VERSION_RE = re.compile(
    r'<Package(?:Version|Reference)\s+(?:Include|Update)="([^"]+)"\s+Version="([^"]+)"'
)
PR_RE = re.compile(r"\(#(\d+)\)\s*$")


def git(*args):
    return subprocess.run(
        ["git", *args], check=True, capture_output=True, text=True
    ).stdout


def last_release_tag():
    return git("describe", "--tags", "--abbrev=0", "--match", "v[0-9]*", "HEAD").strip()


def collect_bumps(since, logged):
    """Return {package: (from, to, [pr, ...])} in merge order, skipping logged PRs."""
    log = git(
        "log", "--first-parent", "--reverse", "--format=%H%x09%s",
        f"{since}..HEAD", "--", *PATHSPECS,
    )
    bumps = {}
    for line in log.splitlines():
        sha, subject = line.split("\t", 1)
        pr = PR_RE.search(subject)
        if not pr or pr.group(1) in logged:
            continue
        removed, added = {}, {}
        diff = git("show", "--format=", "-U0", sha, "--", *PATHSPECS)
        for diff_line in diff.splitlines():
            if diff_line.startswith(("---", "+++")):
                continue
            match = VERSION_RE.search(diff_line)
            if not match:
                continue
            target = removed if diff_line.startswith("-") else added if diff_line.startswith("+") else None
            if target is not None:
                target[match.group(1)] = match.group(2)
        for package, new in added.items():
            old = removed.get(package)
            if old is None or old == new:
                continue  # a package added or moved, not a version bump
            if package in bumps:
                first, _, prs = bumps[package]
                bumps[package] = (first, new, prs + [pr.group(1)])
            else:
                bumps[package] = (old, new, [pr.group(1)])
    return bumps


def unreleased_bounds(lines):
    start = next(i for i, l in enumerate(lines) if l.startswith("## [Unreleased]"))
    end = next(
        (i for i in range(start + 1, len(lines)) if lines[i].startswith("## [")),
        len(lines),
    )
    return start, end


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--since", help="git ref of the last release (default: latest v* tag)")
    parser.add_argument("--write", action="store_true", help="update CHANGELOG.md in place")
    args = parser.parse_args()

    since = args.since or last_release_tag()
    lines = CHANGELOG.read_text(encoding="utf-8").splitlines(keepends=True)
    start, end = unreleased_bounds(lines)
    unreleased = "".join(lines[start:end])
    logged = set(re.findall(r"/pull/(\d+)\)", unreleased))

    entries = []
    for package, (old, new, prs) in collect_bumps(since, logged).items():
        if old == new:
            continue  # bumped and reverted within the release
        links = ", ".join(f"[#{pr}]({REPO_URL}/pull/{pr})" for pr in prs)
        entries.append(f"- Bumps `{package}` from {old} to {new} ({links})\n")

    if not entries:
        print(f"No unlogged dependency bumps since {since}.", file=sys.stderr)
        return 0

    if not args.write:
        sys.stdout.writelines(entries)
        return 0

    deps = next(
        (i for i in range(start, end) if lines[i].strip() == "### Dependencies"), None
    )
    if deps is None:
        sys.exit("CHANGELOG.md: no '### Dependencies' heading under [Unreleased]")
    insert_at = deps + 1
    while insert_at < end and lines[insert_at].startswith("- "):
        insert_at += 1
    lines[insert_at:insert_at] = entries
    CHANGELOG.write_text("".join(lines), encoding="utf-8")
    print(f"Added {len(entries)} dependency entries since {since}.", file=sys.stderr)
    return 0


if __name__ == "__main__":
    sys.exit(main())
