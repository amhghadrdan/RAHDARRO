#!/usr/bin/env python3
"""Export the complete Unity design workspace with the same layout as the repository."""

from pathlib import Path
import zipfile

PROJECT = Path(__file__).resolve().parents[1]
REPOSITORY = PROJECT.parents[1]
ROOT_FILES = (
    "README.md", "Design-UI-Windows.cmd", "Run-Windows.cmd", "run.sh",
    ".gitignore", ".gitattributes", "ASSET_MANIFEST.json", "RAHDARRO_ASSETS_SHA256SUMS.txt",
)
PROJECT_DIRS = ("Assets", "Packages", "ProjectSettings", "Tools", "Documentation")


def main():
    files = [REPOSITORY / name for name in ROOT_FILES]
    for folder in PROJECT_DIRS:
        files.extend(
            path for path in (PROJECT / folder).rglob("*")
            if path.is_file() and "__pycache__" not in path.parts and path.suffix != ".pyc"
            and not (path.parent == PROJECT / "Assets" and path.match("InitTestScene*.unity*"))
        )

    destination = REPOSITORY / "Builds" / "RAHDARRO-Unity-UI-Design.zip"
    destination.parent.mkdir(exist_ok=True)
    temporary = destination.with_suffix(".zip.tmp")
    try:
        with zipfile.ZipFile(temporary, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
            for path in sorted(files):
                archive.write(path, "RAHDARRO/" + path.relative_to(REPOSITORY).as_posix())

        with zipfile.ZipFile(temporary) as archive:
            invalid = archive.testzip()
            if invalid:
                raise RuntimeError(f"Archive verification failed for {invalid}")

        temporary.replace(destination)
    finally:
        temporary.unlink(missing_ok=True)

    print(f"{destination} ({len(files)} files, {destination.stat().st_size:,} bytes)")


if __name__ == "__main__":
    main()
