"""Create a reproducible install ZIP from the allowlisted runtime files."""
import argparse
import hashlib
import json
import re
import struct
import zlib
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
    "1.7/Defs/HediffDefs/MFSF_Hediffs.xml",
    "1.7/Defs/ThingDefs_Items/MFSF_Telescope.xml",
    "1.7/Defs/RecipeDefs/MFSF_Telescope.xml",
    "1.7/Textures/Things/Building/MFSF/LookoutPost.png",
    "1.7/Textures/Things/Building/MFSF/WatchcrowTower.png",
    "1.7/Textures/Things/Item/MFSF/Telescope.png",
    "1.7/Textures/Things/Mote/MFSF/Telescope/Spyglass_east.png",
    "1.7/Textures/Things/Mote/MFSF/Telescope/Spyglass_north.png",
    "1.7/Textures/Things/Mote/MFSF/Telescope/Spyglass_south.png",
    "1.7/Textures/Things/Mote/MFSF/Telescope/Spyglass_west.png",
    "1.7/Defs/WorkTypes/MFSF_WorkTypes.xml",
    "1.7/Defs/WorkGivers/MFSF_WorkGivers.xml",
    "1.7/Languages/English/Keyed/MSF.xml",
    "1.7/Languages/ChineseSimplified/Keyed/MSF.xml",
    "1.7/Languages/English/DefInjected/JobDef/MFSF_Telescope.xml",
    "1.7/Languages/ChineseSimplified/DefInjected/JobDef/MFSF_Telescope.xml",
    "1.7/Languages/English/DefInjected/ThingDef/MFSF_Telescope.xml",
    "1.7/Languages/ChineseSimplified/DefInjected/ThingDef/MFSF_Telescope.xml",
    "1.7/Languages/English/DefInjected/RecipeDef/MFSF_Telescope.xml",
    "1.7/Languages/ChineseSimplified/DefInjected/RecipeDef/MFSF_Telescope.xml",
    "1.7/Languages/English/DefInjected/HediffDef/MFSF_Hediffs.xml",
    "1.7/Languages/ChineseSimplified/DefInjected/HediffDef/MFSF_Hediffs.xml",
    "ALPHA-TEST.md", "SAFE-REMOVAL.md", "README.md",
    "docs/M7-performance-test.md", "docs/M7-information-boundary.md",
    "docs/M7-preflight-audit.md", "docs/M7-allied-terrain.md",
    "docs/telescope.md", "docs/telescope-assets.md",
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
                "README.md", "docs/M7-performance-test.md", "docs/M7-information-boundary.md",
                "docs/M7-preflight-audit.md", "docs/M7-allied-terrain.md",
                "docs/telescope.md", "docs/telescope-assets.md"):
        files[rel] = (source / rel).read_bytes()
    data = dll.read_bytes()
    require(len(data) > 1024 and data.startswith(b"MZ"), "Compiled PE assembly missing or invalid")
    files["1.7/Assemblies/MedievalStealth.dll"] = data
    require(REQUIRED <= files.keys(), f"Missing runtime files: {REQUIRED - files.keys()}")
    require(len({p.casefold() for p in files}) == len(files), "Case-insensitive duplicate archive paths")
    return files

def validate_sprite(data, rel, allow_non_square=False):
    require(data.startswith(b"\x89PNG\r\n\x1a\n"), f"Not PNG: {rel}")
    pos = 8
    idat = []
    header = None
    finished = False
    while pos < len(data):
        require(pos + 12 <= len(data), f"Truncated PNG chunk: {rel}")
        size, kind = struct.unpack_from(">I4s", data, pos)
        end = pos + 12 + size
        require(end <= len(data), f"Truncated PNG payload: {rel}")
        body = data[pos + 8:end - 4]
        crc, = struct.unpack_from(">I", data, end - 4)
        require(zlib.crc32(kind + body) == crc, f"PNG CRC mismatch: {rel}")
        if kind == b"IHDR":
            require(pos == 8 and size == 13 and header is None, f"Invalid PNG header: {rel}")
            header = struct.unpack(">IIBBBBB", body)
        elif kind == b"IDAT":
            idat.append(body)
        elif kind == b"IEND":
            require(size == 0 and end == len(data), f"Invalid PNG end: {rel}")
            finished = True
            break
        pos = end
    square_ok = header is not None and header[0] == header[1] and header[0] in (256, 512, 1024)
    rect_ok = allow_non_square and header is not None and 16 <= header[0] <= 2048 and 16 <= header[1] <= 2048
    require(finished and header is not None and (square_ok or rect_ok) and
            header[2:] == (8, 6, 0, 0, 0) and idat,
            f"Expected non-interlaced RGBA sprite: {rel}")
    width, height = header[:2]
    raw = zlib.decompress(b"".join(idat))
    stride = width * 4 + 1
    require(len(raw) == height * stride, f"Invalid PNG pixel payload: {rel}")
    # Accept standard PNG row filters from the external texture workflow.
    # Only alpha is reconstructed; each predictor uses the same channel.
    def paeth(a, b, c):
        p = a + b - c
        pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
        return a if pa <= pb and pa <= pc else b if pb <= pc else c
    previous = bytearray(width)
    transparent = opaque = False
    for y in range(height):
        mode = raw[y * stride]
        require(0 <= mode <= 4, f"Invalid PNG row filter: {rel}")
        row = bytearray(width)
        for x in range(width):
            a = row[x - 1] if x else 0
            b = previous[x]
            c = previous[x - 1] if x else 0
            predictor = (0, a, b, (a + b) // 2, paeth(a, b, c))[mode]
            row[x] = (raw[y * stride + 1 + x * 4 + 3] + predictor) & 255
            transparent |= row[x] == 0
            opaque |= row[x] >= 250
        previous = row
    require(transparent and opaque, f"Sprite must have transparent and opaque pixels: {rel}")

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
        "ThingDef": ["MFSF_LookoutPost", "MFSF_WatchcrowTower", "MFSF_Telescope", "MFSF_Mote_Telescope"],
        "JobDef": ["MFSF_Patrol", "MFSF_LostContactSearch", "MFSF_ManLookout", "MFSF_RefillWatchcrow",
                   "MFSF_UseTelescope"],
        "RecipeDef": ["MFSF_MakeTelescope"],
        "WorkTypeDef": ["MFSF_PatrolWorkType", "MFSF_LookoutWorkType"],
        "WorkGiverDef": ["WorkGiver_MFSFPatrol", "WorkGiver_MFSFRefillWatchcrow", "WorkGiver_MFSFManLookout"],
        "HediffDef": ["MFSF_Sneaking"]
    }.items():
        require(all((tag, name) in defs for name in names), f"Missing {tag} wiring")
    sneak_hediffs = [item for p, xml in roots.items() if p.startswith("1.7/Defs/")
                     for item in xml if item.tag == "HediffDef" and item.findtext("defName") == "MFSF_Sneaking"]
    require(len(sneak_hediffs) == 1, "Missing sneak indicator HediffDef")
    sneak_hediff = sneak_hediffs[0]
    require(sneak_hediff.findtext("hediffClass") == "Hediff" and sneak_hediff.findtext("isBad") == "false" and
            sneak_hediff.findtext("makesAlert") == "false" and sneak_hediff.findtext("everCurableByItem") == "false" and
            sneak_hediff.findtext("tendable") == "false" and sneak_hediff.findtext("priceImpact") == "false" and
            sneak_hediff.findtext("initialSeverity") == "1" and sneak_hediff.findtext("maxSeverity") == "1" and
            sneak_hediff.find("stages") is None and sneak_hediff.find("comps") is None,
            "Sneak indicator HediffDef must stay cosmetic, non-bad and stage-free")
    for lang, label in (("English", "sneaking"), ("ChineseSimplified", "潜行")):
        rel = f"1.7/Languages/{lang}/DefInjected/HediffDef/MFSF_Hediffs.xml"
        require(rel in roots and roots[rel].findtext("MFSF_Sneaking.label") == label and
                roots[rel].findtext("MFSF_Sneaking.description"),
                f"Missing sneak HediffDef translation: {lang}")
    telescope_defs = [item for p, xml in roots.items() if p.startswith("1.7/Defs/")
                      for item in xml if item.tag == "ThingDef" and item.findtext("defName") == "MFSF_Telescope"]
    require(len(telescope_defs) == 1, "Missing telescope item Def")
    telescope = telescope_defs[0]
    require(telescope.findtext("techLevel") == "Medieval" and telescope.findtext("stackLimit") == "1" and
            telescope.findtext("statBases/Mass") == "0.8" and telescope.findtext("statBases/MaxHitPoints") == "100" and
            telescope.find("equipmentType") is None and telescope.find("apparel") is None and
            telescope.find("verbs") is None and telescope.find("tools") is None and
            telescope.find("weaponClasses") is None,
            "Telescope must be a medieval inventory tool, not a weapon or apparel")
    telescope_recipes = [item for p, xml in roots.items() if p.startswith("1.7/Defs/")
                         for item in xml if item.tag == "RecipeDef" and item.findtext("defName") == "MFSF_MakeTelescope"]
    require(len(telescope_recipes) == 1, "Missing telescope recipe Def")
    recipe = telescope_recipes[0]
    require(recipe.findtext("workAmount") == "3000" and recipe.findtext("workSkill") == "Crafting" and
            recipe.findtext("skillRequirements/Crafting") == "6" and
            recipe.findtext("researchPrerequisites/li") == "DankPyon_Engineering" and
            recipe.findtext("recipeUsers/li") == "DankPyon_Workbench" and
            recipe.findtext("products/MFSF_Telescope") == "1" and
            [li.findtext("count") for li in recipe.findall("ingredients/li")] == ["15", "15"] and
            [li.findtext("filter/thingDefs/li") for li in recipe.findall("ingredients/li")] ==
            ["Plasteel", "DankPyon_IronIngot"] and
            recipe.get("MayRequire") == "DankPyon.Medieval.Overhaul",
            "Telescope recipe must use MO DefNames, 15 Mithril + 15 Iron, 3000 ticks, Crafting 6")
    for def_name, filename, dimensions, draw_size, cost in (
        ("MFSF_LookoutPost", "LookoutPost", "(3,3)", "(3, 6)", "90"),
        ("MFSF_WatchcrowTower", "WatchcrowTower", "(1,1)", "(1, 3)", "150"),
    ):
        matching = [item for p, xml in roots.items() if p.startswith("1.7/Defs/")
                    for item in xml if item.tag == "ThingDef" and item.findtext("defName") == def_name]
        require(len(matching) == 1, f"Missing facility Def: {def_name}")
        item = matching[0]
        require(item.findtext("size") == dimensions and item.findtext("graphicData/drawSize") == draw_size,
                f"Incorrect footprint/draw size: {def_name}")
        require(item.findtext("rotatable") == "false" and item.findtext("graphicData/drawRotated") == "false",
                f"Static facility sprite must not rotate with the building: {def_name}")
        if def_name == "MFSF_LookoutPost":
            # Lookout is a native stone-only Stuff building drawn from a static
            # Graphic_Single sprite tinted by Stuff, using the BunkerPatch
            # drawing layout (drawSize (3,6), drawOffset (0,0,1.5), icon = tower).
            require(item.findtext("costStuffCount") == cost and item.find("costList") is None,
                    f"Incorrect Stuff-based default facility cost: {def_name}")
            categories = {node.text for node in item.findall("stuffCategories/li")}
            require(categories == {"Stony"},
                    f"Lookout must accept stone Stuff only: {def_name}")
            require(item.findtext("graphicData/drawOffset") == "(0, 0, 1.5)" and
                    item.findtext("altitudeLayer") == "BuildingOnTop",
                    f"Lookout must use the BunkerPatch draw layout: {def_name}")
            path = f"Things/Building/MFSF/{filename}"
            require(item.findtext("uiIconPath") == path,
                    f"Lookout must use its tower sprite as the UI icon: {def_name}")
        else:
            require(item.findtext("costList/WoodLog") == cost,
                    f"Incorrect default facility cost: {def_name}")
            path = f"Things/Building/MFSF/{filename}"
        require(item.findtext("graphicData/texPath") == path,
                f"Incorrect facility texture binding: {def_name}")
        rel = "1.7/Textures/" + path + ".png"
        require(rel in files, f"Missing facility texture: {rel}")
        validate_sprite(files[rel], rel, allow_non_square=(def_name in ("MFSF_LookoutPost", "MFSF_WatchcrowTower")))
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
