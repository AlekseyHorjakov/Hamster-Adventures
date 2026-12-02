import json, struct, sys, os

ASAR = r"C:\Users\Алексей\AppData\Local\Programs\DeepSeek Harness\resources\app.asar"

with open(ASAR, "rb") as f:
    data = f.read(16)
    # asar: uint32 unpacked?, uint32 headerSize at offset 4? Standard layout:
    # bytes 0..3: uint32 = 4, bytes 4..7: uint32 = header size, bytes 8..11: uint32 = header string size, bytes 12..15: uint32 = size of json payload?
    f.seek(0)
    head = f.read(16)
    f.seek(8)
    hdr_size = struct.unpack("<I", f.read(4))[0]
    f.seek(16)
    hdr = f.read(hdr_size)
    root, _end = json.JSONDecoder().raw_decode(hdr.decode("utf-8", "ignore"))

def walk(node, prefix="", depth=0, maxdepth=2):
    out = []
    for name, val in node.get("files", {}).items():
        path = (prefix + "/" + name) if prefix else name
        if "files" in val:
            out.append((path, "dir", depth))
            if depth + 1 < maxdepth:
                out.extend(walk(val, path, depth + 1, maxdepth))
        else:
            out.append((path, val.get("size"), depth))
    return out

if __name__ == "__main__":
    mode = sys.argv[1] if len(sys.argv) > 1 else "top"
    if mode == "top":
        for path, kind, d in walk(root, maxdepth=2):
            print(kind, path)
    elif mode == "grep":
        import re
        pat = re.compile(sys.argv[2])
        matches = []
        def rec(node, prefix=""):
            for name, val in node.get("files", {}).items():
                path = (prefix + "/" + name) if prefix else name
                if "files" in val:
                    rec(val, path)
                else:
                    if pat.search(path):
                        matches.append((path, val.get("size")))
        rec(root)
        for p, s in matches[:200]:
            print(s, p)
    elif mode == "extract":
        target = sys.argv[2].replace("\\", "/")
        out_path = sys.argv[3]
        base = 16 + hdr_size
        def find(node, prefix=""):
            for name, val in node.get("files", {}).items():
                path = (prefix + "/" + name) if prefix else name
                if "files" in val:
                    r = find(val, path)
                    if r is not None:
                        return r
                elif path == target:
                    return val
            return None
        ent = find(root)
        if ent is None:
            print("NOT FOUND")
            sys.exit(1)
        with open(ASAR, "rb") as f:
            f.seek(base + int(ent["offset"]))
            blob = f.read(int(ent["size"]))
        os.makedirs(os.path.dirname(out_path) or ".", exist_ok=True)
        with open(out_path, "wb") as o:
            o.write(blob)
        print("OK", len(blob), "->", out_path)
