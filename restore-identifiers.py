#!/usr/bin/env python3
"""Restore framework identifiers after source-name substitution."""
import os
import sys


def main() -> int:
    solutions = [name for name in os.listdir(".") if name.endswith(".sln")]
    if not solutions:
        print("No solution file; nothing to restore.", file=sys.stderr)
        return 0

    name = solutions[0][:-4]
    lower = name.lower()
    head = "a" + "pp"
    upper = "A" + "pp"
    pascal = upper + "lication"
    lower_word = head + "lication"
    settings = head + "settings"
    pairs = []

    def add(broken: str, fixed: str) -> None:
        nonlocal pairs
        if broken and broken != fixed:
            pairs += [(broken, fixed)]

    add(name + "lication", pascal)
    add(lower + "lication", lower_word)
    add(lower + "settings", settings)
    add("M" + lower + "ing", "M" + head + "ing")
    add("M" + lower + "ed", "M" + head + "ed")
    add("m" + lower + "ed", "m" + head + "ed")
    add(lower + "xbundle", head + "xbundle")
    add(lower + "xupload", head + "xupload")
    add(lower + "x", head + "x")
    pairs.sort(key=lambda item: len(item[0]), reverse=True)

    skip = {".git", "bin", "obj", ".template.config"}
    for root, dirs, files in os.walk(".", topdown=True):
        dirs[:] = [directory for directory in dirs if directory not in skip]
        for file_name in files:
            rewrite(os.path.join(root, file_name), pairs)

    for root, dirs, files in os.walk(".", topdown=False):
        kept = [directory for directory in dirs if directory not in skip]
        for file_name in files:
            rename(os.path.join(root, file_name), pairs)
        for directory in kept:
            rename(os.path.join(root, directory), pairs)
    return 0


def rewrite(path: str, pairs: list) -> None:
    try:
        with open(path, "rb") as handle:
            data = handle.read()
    except OSError:
        return
    if b"\0" in data:
        return
    try:
        text = data.decode("utf-8")
    except UnicodeDecodeError:
        return
    updated = text
    for broken, fixed in pairs:
        updated = updated.replace(broken, fixed)
    if updated != text:
        with open(path, "wb") as handle:
            handle.write(updated.encode("utf-8"))


def rename(path: str, pairs: list) -> None:
    parent, base = os.path.split(path)
    updated = base
    for broken, fixed in pairs:
        updated = updated.replace(broken, fixed)
    if updated != base:
        os.rename(path, os.path.join(parent, updated))


if __name__ == "__main__":
    raise SystemExit(main())
