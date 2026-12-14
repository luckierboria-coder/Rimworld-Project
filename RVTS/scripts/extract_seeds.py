"""Extract verified reference candidates from user-owned archives, not a positive gallery."""
import argparse, hashlib, io, json, zipfile, struct, zlib, ctypes, ctypes.util
from pathlib import Path
from PIL import Image

def read_vanilla(archive, member):
    try:
        return archive.read(member)
    except NotImplementedError:
        info=archive.getinfo(member)
        if info.compress_type!=93:
            raise
    name=ctypes.util.find_library("zstd")
    if not name:
        raise RuntimeError("ZIP Zstandard: use Python 3.14+ or install libzstd")
    lib=ctypes.CDLL(name)
    lib.ZSTD_decompress.argtypes=[ctypes.c_void_p,ctypes.c_size_t,ctypes.c_void_p,ctypes.c_size_t]
    lib.ZSTD_decompress.restype=ctypes.c_size_t
    lib.ZSTD_isError.argtypes=[ctypes.c_size_t]
    lib.ZSTD_isError.restype=ctypes.c_uint
    with open(archive.filename,"rb") as f:
        f.seek(info.header_offset)
        header=f.read(30)
        if header[:4]!=b"PK\\x03\\x04": raise ValueError("Invalid ZIP header")
        n,e=struct.unpack_from("<HH",header,26)
        f.seek(n+e,1)
        packed=f.read(info.compress_size)
    out=ctypes.create_string_buffer(info.file_size)
    size=lib.ZSTD_decompress(out,info.file_size,packed,len(packed))
    if lib.ZSTD_isError(size) or size!=info.file_size or zlib.crc32(out.raw)!=info.CRC:
        raise ValueError("ZIP decompression validation failed")
    return out.raw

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
            raw=read_vanilla(archive,member) if s["source"]=="vanilla" else archive.read(member)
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
