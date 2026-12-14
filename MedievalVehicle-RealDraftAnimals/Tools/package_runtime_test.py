"""Package only our runtime test DLL and staged definitions; no upstream artwork or assemblies."""
import argparse
import shutil
from pathlib import Path
import xml.etree.ElementTree as ET
from zipfile import ZipFile, ZIP_DEFLATED


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("dll", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    root = Path(__file__).resolve().parent.parent
    staged = root / "Staging"
    assert args.dll.name == "MedievalVehicle.RealDraftAnimals.dll"
    assert args.dll.is_file() and args.dll.stat().st_size > 0
    # The test configuration must actually contain the startup class.
    assert b"DraftStartup" in args.dll.read_bytes(), "Not a runtime-test assembly"
    args.output.mkdir(parents=True, exist_ok=True)
    mod = args.output / "MVRDA-0.2.0-alpha-GAMEPLAY-TEST"
    mod.mkdir(exist_ok=False)
    for directory in ("About", "Defs", "Patches", "Languages"):
        shutil.copytree(staged / directory, mod / directory)
    (mod / "Assemblies").mkdir()
    shutil.copy2(args.dll, mod / "Assemblies" / args.dll.name)

    # Keep original RX97 graphics via its mandatory runtime dependency.
    # Remove only the four approved future-art path replacements.
    patch = mod / "Patches" / "RealDraftAnimals.xml"
    tree = ET.parse(patch)
    expected = {
        f'Defs/Vehicles.{cls}[defName="RX97_{cart}{suffix}"]/graphicData/texPath'
        for cart in ("HorseCart", "YackCart")
        for cls, suffix in (("VehicleDef", ""), ("VehicleBuildDef", "_Blueprint"))
    }
    removed = set()
    for op in list(tree.getroot()):
        xpath = op.findtext("xpath", "")
        if xpath in expected:
            assert op.attrib["Class"] == "PatchOperationReplace"
            assert xpath not in removed
            removed.add(xpath)
            tree.getroot().remove(op)
    assert removed == expected
    assert len(tree.getroot()) == 16
    assert not any("texPath" in op.findtext("xpath", "") for op in tree.getroot())
    ET.indent(tree, space="  ")
    tree.write(patch, encoding="utf-8", xml_declaration=True)

    about = mod / "About" / "About.xml"
    meta = ET.parse(about)
    meta.find("name").text = "RX97 Real Draft Animals [GAMEPLAY TEST ONLY]"
    meta.find("description").text = (
        "Unvalidated gameplay test. Use a NEW test save only. "
        "Original RX97 sprites are retained; baked and real animals may overlap. "
        "No final art. Requires RX97, Vehicle Framework and Harmony. "
        "未验收的玩法测试版，仅限新测试存档；保留原版贴图，真实役畜可能与原图重叠。"
    )
    ET.indent(meta, space="  ")
    meta.write(about, encoding="utf-8", xml_declaration=True)
    shutil.copy2(root / "Tests" / "RUNTIME-ACCEPTANCE.md", mod / "RUNTIME-ACCEPTANCE.md")
    shutil.copy2(root / "Tests" / "TEST-PACKAGE.md", mod / "TEST-PACKAGE.md")

    files = sorted(p for p in mod.rglob("*") if p.is_file())
    for p in files:
        rel = p.relative_to(mod)
        assert rel.parts[0] != "Textures"
        assert p.suffix.lower() in {".dll", ".xml", ".md"}, rel
        if p.suffix.lower() == ".dll":
            assert p.name == args.dll.name
        if p.suffix.lower() == ".xml":
            ET.parse(p)
    assert len(list(mod.rglob("*.dll"))) == 1
    archive = args.output / (mod.name + ".zip")
    with ZipFile(archive, "w", compression=ZIP_DEFLATED) as z:
        for p in files:
            z.write(p, p.relative_to(args.output).as_posix())
    with ZipFile(archive) as z:
        assert z.testzip() is None
    print(f"Created {archive}; {len(files)} files, 16 gameplay operations; no artwork or third-party DLLs.")
    print("Package integrity only; RimWorld loading and gameplay have not been tested.")


if __name__ == "__main__":
    main()
