"""Extract original RX97 source PNGs for local art authoring. Never read old patch assets."""
import argparse
import hashlib
import io
import json
from pathlib import Path
from zipfile import ZipFile
from PIL import Image


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("rx97", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    if args.output.exists() and any(args.output.iterdir()):
        parser.error("Output must be empty; do not mix original sources and legacy artwork.")
    args.output.mkdir(parents=True, exist_ok=True)
    manifest = {"archive_sha256": hashlib.sha256(args.rx97.read_bytes()).hexdigest(),
                "source": "original RX97 archive", "files": []}
    with ZipFile(args.rx97) as archive:
        for cart in ("HorseCart", "YackCart"):
            for layer in ("", "Layer"):
                stem = f"RX97_{cart}{layer}"
                suffixes = ["_north", "_east", "_south", "_northm", "_eastm", "_southm"]
                if not layer:
                    suffixes.insert(0, "")
                for suffix in suffixes:
                    rel = f"Textures/Things/{stem}/{stem}{suffix}.png"
                    raw = archive.read(rel)
                    with Image.open(io.BytesIO(raw)) as image:
                        assert image.format == "PNG" and image.mode == "RGBA", rel
                        info = {"path": rel, "sha256": hashlib.sha256(raw).hexdigest(),
                                "size": list(image.size), "mode": image.mode,
                                "corner_rgba": list(image.getpixel((0, 0))),
                                "alpha_range": list(image.getchannel("A").getextrema())}
                    dest = args.output / rel
                    dest.parent.mkdir(parents=True, exist_ok=True)
                    dest.write_bytes(raw)
                    manifest["files"].append(info)
    (args.output / "source-manifest.json").write_text(
        json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    print(f"Extracted {len(manifest['files'])} original files, unchanged. No new artwork generated.")


if __name__ == "__main__":
    main()
