"""Create a reproducible install ZIP from the allowlisted runtime files."""
import argparse
import hashlib
import json
import re
import xml.etree.ElementTree as ET
from pathlib import Path, PurePosixPath
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED

MOD = "Medieval-Stealth-Framework"
VERSION = "0.1.0-alpha.1"
RIMREF = "1.7.5028"
HARMONYREF = "3.0.0-rc.2"
REQUIRED = {
    "About/About.xml", "LoadFolders.xml",
    "1.7/Assemblies/MedievalStealth.dll",
    "1.7/Defs/Jobs/MFSF_Jobs.xml",
    "1.7/Defs/ThingDefs_Buildings/MFSF_Lookout.xml",
    "1.7/Defs/ThingDefs_Buildings/MFSF_Watchcrow.xml",
    "1.7/Defs/WorkTypes/MFSF_WorkTypes.xml",
    "1.7/Defs/WorkGivers/MFSF_WorkGivers.xml",
    "1.7/Languages/English/Keyed/MSF.xml",
    "1.7/Languages/ChineseSimplified/Keyed/MSF.xml",
    "ALPHA-TEST.md", "SAFE-REMOVAL.md", "README.md",
    "docs/M7-performance-test.md", "docs/M7-information-boundary.md",
}

def sha(data):
    return hashlib.sha256(data).hexdigest()

def require(condition, message):
    if not condition:
        raise ValueError(message)

def collect(source, dll):
    files = {}
    for prefix in ("About", "1.7/Defs", "1.7/Languages", "1.7/Textures"):
        folder = source / prefix
        if not folder.exists():
            continue
        for path in sorted(folder.rglob("*")):
            if path.is_file():
                require(not path.is_symlink(), f"Symlink is not allowed: {path}")
                require(path.suffix.lower() in {".xml", ".png", ".dds", ".jpg", ".jpeg"}, f"Unexpected runtime file: {path}")
                files[path.relative_to(source).as_posix()] = path.read_bytes()
    for rel in ("LoadFolders.xml", "ALPHA-TEST.md", "SAFE-REMOVAL.md",
                "README.md", "docs/M7-performance-test.md", "docs/M7-information-boundary.md"):
        files[rel] = (source / rel).read_bytes()
    data = dll.read_bytes()
    require(len(data) > 1024 and data.startswith(b"MZ"), "Compiled PE assembly missing or invalid")
    files["1.7/Assemblies/MedievalStealth.dll"] = data
    require(REQUIRED <= files.keys(), f"Missing runtime files: {REQUIRED - files.keys()}")
    require(len({p.casefold() for p in files}) == len(files), "Case-insensitive duplicate archive paths")
    return files

def validate(files):
    roots = {p: ET.fromstring(b) for p, b in files.items() if p.endswith(".xml")}
    meta = roots["About/About.xml"]
    require(meta.tag == "ModMetaData" and meta.findtext("packageId") == "allen.medievalstealthframework",
            "Unexpected package identity")
    require(any(x.text == "1.7" for x in meta.findall("supportedVersions/li")), "Missing supported version 1.7")
    load = roots["LoadFolders.xml"]
    require([x.text for x in load.findall("v1.7/li")] == ["1.7"], "Invalid version load folder")
    defs = set()
    for p, xml in roots.items():
        if p.startswith("1.7/Defs/"):
            require(xml.tag == "Defs", f"Invalid Def root: {p}")
            for item in xml:
                name = item.findtext("defName")
                if name:
                    key = (item.tag, name)
                    require(key not in defs, f"Duplicate def: {key}")
                    defs.add(key)
    for tag, names in {
        "ThingDef": ["MFSF_LookoutPost", "MFSF_WatchcrowTower"],
        "JobDef": ["MFSF_Patrol", "MFSF_LostContactSearch", "MFSF_ManLookout", "MFSF_RefillWatchcrow"],
        "WorkTypeDef": ["MFSF_PatrolWorkType", "MFSF_LookoutWorkType"],
        "WorkGiverDef": ["WorkGiver_MFSFPatrol", "WorkGiver_MFSFRefillWatchcrow", "WorkGiver_MFSFManLookout"]
    }.items():
        require(all((tag, name) in defs for name in names), f"Missing {tag} wiring")
    translations = {}
    for lang in ("English", "ChineseSimplified"):
        keys = []
        for p, xml in roots.items():
            if p.startswith(f"1.7/Languages/{lang}/Keyed/"):
                require(xml.tag == "LanguageData", f"Invalid language root: {p}")
                keys.extend(x.tag for x in xml)
        require(len(keys) == len(set(keys)), f"Duplicate {lang} keyed entry")
        translations[lang] = set(keys)
    require(translations["English"] == translations["ChineseSimplified"],
            f"Keyed translation mismatch: {translations['English'] ^ translations['ChineseSimplified']}")
    for rel in files:
        path = PurePosixPath(rel)
        require(not path.is_absolute() and ".." not in path.parts, "Unsafe archive path")
    require([p for p in files if p.lower().endswith(".dll")] == ["1.7/Assemblies/MedievalStealth.dll"],
            "Only the compiled mod assembly may be redistributed")

def write_zip(destination, files):
    with ZipFile(destination, "w", compression=ZIP_DEFLATED, compresslevel=9) as z:
        for rel in sorted(files):
            info = ZipInfo(f"{MOD}/{rel}", date_time=(2026, 12, 12, 0, 0, 0))
            info.compress_type = ZIP_DEFLATED
            info.external_attr = 0o644 << 16
            z.writestr(info, files[rel])
    with ZipFile(destination) as z:
        require(z.testzip() is None, "ZIP CRC verification failed")
        require(set(z.namelist()) == {f"{MOD}/{p}" for p in files}, "ZIP entries mismatch")
        for rel, data in files.items():
            require(sha(z.read(f"{MOD}/{rel}")) == sha(data), f"ZIP content verification failed: {rel}")

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--assembly", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--commit", required=True)
    parser.add_argument("--run-id", required=True)
    args = parser.parse_args()
    require(re.fullmatch(r"[0-9a-f]{40}", args.commit) is not None, "Invalid commit SHA")
    files = collect(args.source, args.assembly)
    validate(files)
    manifest = {
        "version": VERSION, "channel": "experimental-alpha",
        "source_commit": args.commit, "workflow_run": args.run_id,
        "rimworld_reference": RIMREF, "harmony_reference": HARMONYREF,
        "runtime_tested": False,
        "files": {p: {"sha256": sha(b), "bytes": len(b)} for p, b in sorted(files.items())},
    }
    files["BUILD-MANIFEST.json"] = (json.dumps(manifest, indent=2, sort_keys=True) + "\n").encode()
    args.output.mkdir(parents=True, exist_ok=True)
    target = args.output / f"MFSF-Alpha1-RW17-{args.commit[:8]}.zip"
    write_zip(target, files)
    (args.output / "SHA256SUMS.txt").write_text(f"{sha(target.read_bytes())}  {target.name}\n", encoding="utf-8")
    print(f"Verified {len(files)} files in {target.name}; bytes={target.stat().st_size}")
    print(f"SHA256={sha(target.read_bytes())}")

if __name__ == "__main__":
    main()
