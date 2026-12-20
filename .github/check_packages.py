"""BrandjuhNL release guard. Never print paths extracted from binaries."""
from pathlib import Path
import hashlib
import re
import subprocess
import sys


def check(data):
    # Reject CodeView and embedded portable symbols even with relative paths.
    if any(tag in data for tag in (b"RSDS", b"NB10", b"MPDB")):
        raise ValueError("debug information present")
    for marker in (".pdb", ":\\", ":/", "/home/", "/Users/", "/mnt/"):
        if any(marker.lower().encode(enc) in data.lower() for enc in ("utf8", "utf-16le")):
            if marker == ":/" and not re.search(rb"[A-Za-z]:/(?!/)", data.replace(b"\0", b"")):
                continue
            raise ValueError("possible build path")


def validate(ref=None):
    def git(*args):
        return subprocess.check_output(["git", *args])

    def read(name):
        return git("show", ref + ":" + name) if ref else Path(name).read_bytes()

    files = (git("ls-tree", "-r", "--name-only", ref, "packages").decode().splitlines()
             if ref else [p.as_posix() for p in Path("packages").rglob("*") if p.is_file()])
    expected = set()
    for row in read("mods.tsv").decode("utf-8-sig").splitlines():
        ident = row.split("\t")[0]
        if not re.fullmatch("[A-Za-z0-9]+", ident):
            raise SystemExit("Invalid mod ID")
        name = f"packages/BrandjuhNL.{ident}.dll"
        expected.add(name)
        data = read(name)
        try:
            check(data)
        except ValueError as exc:
            raise SystemExit(f"{ident}: {exc}. Rebuild with --no-incremental -p:DebugType=None")
        if ref:
            record = row + "\t" + hashlib.sha256(data).hexdigest().upper()
            if record not in catalog:
                raise SystemExit(f"{ident}: stale catalog")
    if set(files) != expected or not expected:
        raise SystemExit("Missing or unexpected package files")
    print(f"Verified {len(expected)} mod packages")


if __name__ == "__main__":
    for sample in (b"RSDS", b"MPDB", b"NB10", b"C:\\test\\plugin.pdb", "/home/build".encode("utf-16le")):
        try:
            check(sample)
        except ValueError:
            continue
        raise SystemExit("Release guard self-test failed")
    if "--pre-push" in sys.argv:
        for line in sys.stdin:
            _, sha, _, _ = line.split()
            if sha.strip("0"):
                catalog = subprocess.check_output(["git", "show", sha + ":catalog.tsv"]).decode("utf-8-sig").splitlines()
                validate(sha)
    else:
        validate()
