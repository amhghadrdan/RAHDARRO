#!/usr/bin/env python3
"""Export a self-contained Unity UI handoff without caches or raw source archives."""
import hashlib
import json
import subprocess
import zipfile
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
BRIEF = ROOT / "Documentation/GeminiUIHandoff"
DEST = ROOT / "Builds/EscapeWay-Gemini-UI-Handoff.zip"
PREFIX = "EscapeWay_UI_Handoff/"


def json_bytes(value):
    return (json.dumps(value, ensure_ascii=False, indent=2) + "\n").encode("utf-8")


def main():
    sources = {}

    def add(path):
        if not path.is_file() or "__pycache__" in path.parts or path.suffix == ".pyc":
            return
        if path.is_symlink():
            raise RuntimeError("Resolve symlink explicitly before export: " + str(path))
        name = "UnityProject/" + path.relative_to(ROOT).as_posix()
        sources[name] = path

    for folder in ("Assets", "Packages", "ProjectSettings", "Tools"):
        for path in sorted((ROOT / folder).rglob("*")):
            add(path)
    for folder in ("Documentation/GeminiUIHandoff", "Documentation/V04Review",
                   "Documentation/TowerAlignedProposal25x45", "Documentation/AngleViewProposal25x45"):
        for path in sorted((ROOT / folder).rglob("*")):
            if path.suffix.lower() in (".md", ".png", ".json", ".xml"):
                add(path)
    for name in ("GameDesign_FA.md", "EditMode.xml", "PlayMode.xml", "BotBaseline100.json"):
        add(ROOT / "Documentation/V04Implementation" / name)
    for path in sorted((ROOT / "Documentation/V04Implementation/Device").glob("*.png")):
        add(path)
    for name in ("Documentation/EscapeWay_GDD_v1.4.pdf", "Documentation/AssetManifest.json",
                 "Documentation/AssetDuplicates.json", "Documentation/Presentation/TextureSources.json",
                 "Documentation/Presentation/References/Approved_Concept.png", ".gitignore"):
        path = ROOT / name
        if not path.is_file():
            raise FileNotFoundError(path)
        add(path)
    sources["UnityProject/README_UPSTREAM_SNAPSHOT.md"] = ROOT / "README.md"

    project_readme = """# Escape Way — UI redesign handoff

Open this directory in Unity 2022.3.62f1. Play Assets/EscapeWay/Scenes/Bootstrap.unity.
Read Documentation/GeminiUIHandoff/START_HERE_FA.md and CURRENT_STATE_FA.md first.
The full prompt is ../PROMPT_FOR_GEMINI_FA.md. File paths in that prompt are relative to this project.

All prepared Assets, their .meta files, Packages and ProjectSettings are included.
Raw SourceAssets/help-asswt, Unity caches, SDKs, APKs, device saves and .git are excluded.
Unity Package Manager dependencies may need downloading on first import.
Tools/prepare_* need raw inputs to reconvert models; prepared models already exist here.
Tools/unity.sh prepare/v04/review regenerate content; align generators before using them on a redesigned UI.

README_UPSTREAM_SNAPSHOT.md is historical and may describe older presentation or unintegrated fixes.
CURRENT_STATE_FA.md records actual pending work. Old test reports are historical, not a fresh validation.
"""
    generated = {
        "START_HERE_FA.md": (BRIEF / "START_HERE_FA.md").read_bytes(),
        "PROMPT_FOR_GEMINI_FA.md": (BRIEF / "PROMPT_FOR_GEMINI_FA.md").read_bytes(),
        "UnityProject/README.md": project_readme.encode("utf-8"),
    }
    git = lambda *args: subprocess.check_output(["git", *args], cwd=ROOT, text=True).strip()
    state = {
        "createdUtc": datetime.now(timezone.utc).isoformat(),
        "headCommit": git("rev-parse", "HEAD"),
        "branch": git("branch", "--show-current"),
        "workingTreeStatus": git("status", "--porcelain=v1", "--untracked-files=all"),
        "snapshotIncludesUncommittedFiles": True,
        "scope": "Current prepared Unity project plus selected art/gameplay documentation and UI brief",
        "runtimeVersion": "0.4.0",
        "unityVersion": "2022.3.62f1",
        "freshUnityOrDeviceTestsRunForThisExport": False,
        "exclusions": ["SourceAssets", "help-asswt", "Library", "Temp", "obj", "Builds",
                       "UserSettings", ".git", "SDKs", "device logs and saves", "signing keys"],
    }
    generated["SOURCE_STATE.json"] = json_bytes(state)

    records = []
    for name, path in sorted(sources.items()):
        data = path.read_bytes()
        records.append({"path": name, "bytes": len(data), "sha256": hashlib.sha256(data).hexdigest()})
    assets = [r for r in records if r["path"].startswith("UnityProject/Assets/")]
    asset_names = {r["path"] for r in assets}
    missing_meta = [name for name in asset_names if not name.endswith(".meta") and name + ".meta" not in asset_names]
    if missing_meta:
        raise RuntimeError("Assets without preserved meta: " + repr(sorted(missing_meta)))
    index = {
        "pathBase": "Archive root EscapeWay_UI_Handoff",
        "allAssetFilesIncludingMeta": assets,
        "mapping": {
            "characters": ["Engineer", "Warrior", "Wizard", "King"],
            "walls": ["Standard", "Iron", "Magic", "Diamond"],
            "bombs": ["Standard", "Brick", "Plant", "Magic", "Golden", "Piercing"],
            "iconPattern": "UnityProject/Assets/EscapeWay/Art/V04/UI/{Character|Wall|Bomb}_{zeroBasedIndex}.png",
            "animationActions": ["Idle", "Walk", "Interact", "Throw", "Win", "Lose"],
            "animationStorage": "Imported clips embedded in Character_*_Rigged.fbx; see VisualAssetsV04.asset",
        },
        "licenses": [r["path"] for r in assets if "license" in r["path"].lower() and not r["path"].endswith(".meta")],
        "missingAssetMetaFiles": missing_meta,
    }
    generated["ASSET_INDEX.json"] = json_bytes(index)
    for name, data in sorted(generated.items()):
        records.append({"path": name, "bytes": len(data), "sha256": hashlib.sha256(data).hexdigest()})
    checksums = "".join(r["sha256"] + "  " + r["path"] + "\n" for r in sorted(records, key=lambda r: r["path"]))

    required = ["UnityProject/Assets/EscapeWay/Scenes/" + n + ".unity" for n in ("Bootstrap", "MainMenu", "Match")]
    required += ["UnityProject/Packages/manifest.json", "UnityProject/Packages/packages-lock.json",
                 "UnityProject/ProjectSettings/ProjectVersion.txt", "UnityProject/ProjectSettings/EditorBuildSettings.asset",
                 "UnityProject/Assets/EscapeWay/Settings/GameCatalog.asset",
                 "UnityProject/Assets/EscapeWay/Settings/VisualAssetsV04.asset",
                 "UnityProject/Assets/EscapeWay/Prefabs/V04/Arena_TowerProposal.prefab",
                 "UnityProject/Documentation/TowerAlignedProposal25x45/01-tower-match.png",
                 "UnityProject/Documentation/TowerAlignedProposal25x45/02-tower-detail.png",
                 "UnityProject/Assets/ThirdParty/RTLTMPro/LICENSE.txt",
                 "UnityProject/Assets/EscapeWay/Art/Fonts/LICENSE.txt"]
    for name in required:
        if name not in sources:
            raise RuntimeError("Missing required input " + name)

    DEST.parent.mkdir(parents=True, exist_ok=True)
    temporary = DEST.with_suffix(".zip.tmp")
    try:
        with zipfile.ZipFile(temporary, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
            for name, path in sorted(sources.items()):
                archive.write(path, PREFIX + name)
            for name, data in sorted(generated.items()):
                archive.writestr(PREFIX + name, data)
            archive.writestr(PREFIX + "SHA256SUMS.txt", checksums)
        with zipfile.ZipFile(temporary) as archive:
            names = archive.namelist()
            if len(names) != len(set(names)):
                raise RuntimeError("Duplicate ZIP members")
            for name in names:
                if name.startswith("/") or ".." in Path(name).parts:
                    raise RuntimeError("Unsafe archive path " + name)
            for record in records:
                # Reading each entry also verifies the ZIP CRC.
                data = archive.read(PREFIX + record["path"])
                if hashlib.sha256(data).hexdigest() != record["sha256"]:
                    raise RuntimeError("Checksum mismatch: " + record["path"])
            if archive.read(PREFIX + "SHA256SUMS.txt").decode("utf-8") != checksums:
                raise RuntimeError("Checksum index mismatch")
        temporary.replace(DEST)
    finally:
        temporary.unlink(missing_ok=True)
    archive_hash = hashlib.sha256(DEST.read_bytes()).hexdigest()
    report = {"archive": DEST.name, "bytes": DEST.stat().st_size, "sha256": archive_hash,
              "members": len(records) + 1, "assetFilesIncludingMeta": len(assets),
              "allEntryChecksumsAndCrcVerified": True, "missingAssetMetaFiles": missing_meta,
              "headCommit": state["headCommit"], "includesWorkingTreeChanges": True}
    DEST.with_suffix(".verification.json").write_bytes(json_bytes(report))
    DEST.with_suffix(".zip.sha256").write_text(archive_hash + "  " + DEST.name + "\n", encoding="utf-8")
    print(json.dumps(report, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
