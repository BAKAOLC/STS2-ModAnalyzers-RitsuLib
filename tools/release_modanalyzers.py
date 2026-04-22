#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Release flow for STS2.ModAnalyzers.RitsuLib (NuGet).

Default (version bump):
  1) Choose new PackageVersion (patch / minor / major / custom).
  2) First explicit confirm: type YES before ModAnalyzers.csproj is modified.
  3) dotnet pack -c Release, then dotnet nuget verify on the .nupkg.
  4) Second explicit confirm: type YES before dotnet nuget push (unless --no-push).

With --keep-version:
  No csproj change, no first confirm; same pack / verify / push (--no-push) as above.

Environment (push step):
  NUGET_API_KEY   required to push (unless --no-push).
  NUGET_SOURCE    optional, default https://api.nuget.org/v3/index.json

Run from repo root:
  python tools/release_modanalyzers.py
  python tools/release_modanalyzers.py --no-push
  python tools/release_modanalyzers.py --keep-version [--no-push]

  --keep-version : do not change <PackageVersion>; only pack / verify / (optional) push.

Or:
  tools\\release.cmd
  sh tools/release.sh
"""

from __future__ import annotations

import argparse
import os
import re
import subprocess
import sys
from pathlib import Path


REPO_ROOT = Path(__file__).resolve().parent.parent
CSPROJ = REPO_ROOT / "ModAnalyzers" / "ModAnalyzers" / "ModAnalyzers.csproj"
REL_BIN = REPO_ROOT / "ModAnalyzers" / "ModAnalyzers" / "bin" / "Release"
PACKAGE_ID = "STS2.ModAnalyzers.RitsuLib"
DEFAULT_SOURCE = "https://api.nuget.org/v3/index.json"

_PKG_VERSION_RE = re.compile(
    r"(<PackageVersion>\s*)([^<\s]+)(\s*</PackageVersion>)", re.MULTILINE
)


def read_csproj_text() -> str:
    if not CSPROJ.is_file():
        sys.stderr.write(f"Missing csproj: {CSPROJ}\n")
        sys.exit(1)
    return CSPROJ.read_text(encoding="utf-8")


def parse_package_version(text: str) -> str:
    m = _PKG_VERSION_RE.search(text)
    if not m:
        sys.stderr.write("Could not find <PackageVersion> in ModAnalyzers.csproj\n")
        sys.exit(1)
    return m.group(2).strip()


def set_package_version(text: str, new_version: str) -> str:
    def repl(m: re.Match[str]) -> str:
        return f"{m.group(1)}{new_version}{m.group(3)}"

    new_text, n = _PKG_VERSION_RE.subn(repl, text, count=1)
    if n != 1:
        sys.stderr.write("Failed to replace <PackageVersion> exactly once.\n")
        sys.exit(1)
    return new_text


def bump_semver(version: str, part: str) -> str:
    parts = [p for p in version.split(".") if p != ""]
    while len(parts) < 3:
        parts.append("0")
    try:
        major, minor, patch = (int(parts[0]), int(parts[1]), int(parts[2]))
    except ValueError as e:
        raise ValueError(f"Not a simple semver: {version}") from e
    if part == "patch":
        patch += 1
    elif part == "minor":
        minor += 1
        patch = 0
    elif part == "major":
        major += 1
        minor = 0
        patch = 0
    else:
        raise ValueError(part)
    return f"{major}.{minor}.{patch}"


def run(cmd: list[str], *, cwd: Path | None = None) -> None:
    print("+", " ".join(cmd))
    subprocess.run(cmd, cwd=cwd or REPO_ROOT, check=True)


def confirm(prompt: str) -> None:
    print()
    print(prompt)
    print("Type YES (all caps) to continue, anything else aborts.")
    line = input("> ").strip()
    if line != "YES":
        print("Aborted.")
        sys.exit(2)


def pick_new_version(current: str) -> str:
    print(f"Current PackageVersion: {current}")
    print("  1) patch   2) minor   3) major   4) custom")
    choice = (input("Choice [1]: ").strip() or "1").lower()
    if choice == "1":
        return bump_semver(current, "patch")
    if choice == "2":
        return bump_semver(current, "minor")
    if choice == "3":
        return bump_semver(current, "major")
    if choice == "4":
        v = input("New version (e.g. 0.2.0): ").strip()
        if not re.fullmatch(r"\d+\.\d+\.\d+", v):
            sys.stderr.write("Expected Major.Minor.Patch with digits only.\n")
            sys.exit(1)
        return v
    sys.stderr.write("Unknown choice (use 1–4).\n")
    sys.exit(1)


def find_latest_nupkg(version: str) -> Path:
    pat = f"{PACKAGE_ID}.{version}.nupkg"
    direct = REL_BIN / pat
    if direct.is_file():
        return direct
    candidates = sorted(
        REL_BIN.glob(f"{PACKAGE_ID}.*.nupkg"),
        key=lambda p: p.stat().st_mtime,
        reverse=True,
    )
    if not candidates:
        sys.stderr.write(f"No nupkg under {REL_BIN}\n")
        sys.exit(1)
    return candidates[0]


def try_verify_nupkg(nupkg: Path) -> None:
    print()
    print("Running: dotnet nuget verify (non-fatal if package is unsigned)")
    cmd = ["dotnet", "nuget", "verify", str(nupkg), "--verbosity", "minimal"]
    print("+", " ".join(cmd))
    r = subprocess.run(cmd, cwd=REPO_ROOT)
    if r.returncode != 0:
        print(
            "(verify exited non-zero; unsigned or local feeds often do this — continuing if you only need pack.)"
        )


def main() -> None:
    parser = argparse.ArgumentParser(description="Release STS2.ModAnalyzers.RitsuLib NuGet package.")
    parser.add_argument(
        "--no-push",
        action="store_true",
        help="Stop after pack + verify (no push; no second YES).",
    )
    parser.add_argument(
        "--keep-version",
        action="store_true",
        help="Do not modify csproj; pack and verify using existing <PackageVersion>.",
    )
    args = parser.parse_args()

    os.chdir(REPO_ROOT)
    text = read_csproj_text()
    current = parse_package_version(text)

    if args.keep_version:
        new_ver = current
        print(f"--keep-version: leaving <PackageVersion> as {new_ver!r} (no csproj edit).")
    else:
        new_ver = pick_new_version(current)
        if new_ver == current:
            print("New version equals current; nothing to do.")
            sys.exit(0)
        confirm(
            f"Will set <PackageVersion> in\n  {CSPROJ}\n"
            f"from {current!r} to {new_ver!r}.\n"
            "This edits the file on disk (commit separately if you use git)."
        )
        new_text = set_package_version(text, new_ver)
        CSPROJ.write_text(new_text, encoding="utf-8", newline="\n")
        print(f"Wrote PackageVersion = {new_ver}")

    run(
        [
            "dotnet",
            "pack",
            str(CSPROJ.relative_to(REPO_ROOT)),
            "-c",
            "Release",
            "--nologo",
        ]
    )

    nupkg = find_latest_nupkg(new_ver)
    print(f"Package: {nupkg}")
    try_verify_nupkg(nupkg)

    if args.no_push:
        print()
        print("Done (--no-push). Push manually when ready:")
        print(
            f'  dotnet nuget push "{nupkg}" --api-key <KEY> --source {DEFAULT_SOURCE}'
        )
        return

    source = os.environ.get("NUGET_SOURCE", DEFAULT_SOURCE).strip()
    key = os.environ.get("NUGET_API_KEY", "").strip()
    if not key:
        sys.stderr.write(
            "NUGET_API_KEY is not set; cannot push. Re-run with --no-push or set the variable.\n"
        )
        sys.exit(3)

    confirm(
        f"Will push\n  {nupkg}\n"
        f"to\n  {source}\n"
        "using NUGET_API_KEY from the environment."
    )

    run(
        [
            "dotnet",
            "nuget",
            "push",
            str(nupkg),
            "--api-key",
            key,
            "--source",
            source,
            "--skip-duplicate",
        ]
    )
    print()
    print("Push finished. If this was nuget.org, the package may take a minute to index.")


if __name__ == "__main__":
    main()
