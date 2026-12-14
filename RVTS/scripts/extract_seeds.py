"""Extract verified reference candidates from user-owned archives, not a positive gallery."""
import argparse, hashlib, io, json, zipfile
from pathlib import Path
from PIL import Image

def main():
    p=argparse.ArgumentParser()
    p.add_argument("--vanilla",type=Path,required=True)
    p.add_argument("--mo",type=Path,required=True)
    p.add_argument("--output",type=Path,required=True)
    args=p.parse_args()
    root=Path(__file__).resolve().parents[1]
    dest=args.output.resolve()
    if dest.is_relative_to(root.parent) and not dest.is_relative_to(root/".runtime"):
        raise ValueError("Use an external private directory or RVTS/.runtime; do not commit references.")
    seeds=json.loads((root/"data/seeds.json").read_text(encoding="utf-8"))["items"]
    dest.mkdir(parents=True,exist_ok=True)
    result=[]
    with zipfile.ZipFile(args.vanilla) as vanilla, zipfile.ZipFile(args.mo) as mo, zipfile.ZipFile(io.BytesIO(mo.read("Textures.zip"))) as textures:
        for s in seeds:
            archive=vanilla if s["source"]=="vanilla" else textures
            member=s["path"] if s["source"]=="vanilla" else "Textures/"+s["path"]
            raw=archive.read(member)
            if hashlib.sha256(raw).hexdigest()!=s["sha256"]:
                raise ValueError("Source hash mismatch: "+member)
            out=dest/(s["source"]+"-"+Path(s["path"]).name.removesuffix(".dds").removesuffix(".png").removesuffix(".psd")+".png")
            with Image.open(io.BytesIO(raw)) as im:
                rgba=im.convert("RGBA")
                if out.exists(): raise FileExistsError(out)
                rgba.save(out)
            result.append({**s,"png":out.name,"png_sha256":hashlib.sha256(out.read_bytes()).hexdigest(),"status":"candidate_only"})
    (dest/"manifest.json").write_text(json.dumps(result,indent=2)+"\n",encoding="utf-8")
    print(f"{len(result)} verified candidates; review images and Defs before add_reference_group")
if __name__=="__main__": main()
