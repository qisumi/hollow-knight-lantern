"""Rebuild the local macOS release without opening or updating Steam."""
import argparse
from pathlib import Path
import shutil
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "installer"))
import manage

DLL = ROOT / "artifacts/Release/Lantern.dll"
PREVIOUS = {"1.1": manage.legacy_hash, "1.2": manage.map_hash, "1.3": manage.prior_hash, "1.3.1": manage.bench_hash, "1.3.2": manage.geo_hash,
            "1.4.0": manage.atlas_hash, "1.4.1-aim.1": manage.aim_hash}


def check(file, digest):
    if not file.is_file() or file.is_symlink() or manage.digest(file.read_bytes()) != digest:
        raise SystemExit(f"缺少文件或 SHA-256 与发布记录不符，已停止。{file}")


def assemble(inputs, out):
    files = {Path("组件/Lantern-" + ver + ".dll"): sha for ver, sha in PREVIOUS.items()}
    for name, digest in manage.manifests.items():
        files[Path("本机备份", name)] = digest
    for path, digest in files.items():
        check(inputs / path, digest)
        (out / path.parent).mkdir(exist_ok=True)
        shutil.copy2(inputs / path, out / path)
        check(out / path, digest)

    shutil.copy2(DLL, out / "组件")
    check(out / "组件/Lantern.dll", manage.dll_hash)
    shutil.copy2(ROOT / "installer/manage.py", out / "组件")
    for command in (ROOT / "installer/commands").glob("*.command"):
        shutil.copy2(command, out)
    (out / "源码/data").mkdir(parents=True)
    (out / "源码/art").mkdir()
    for pattern in ("*.cs", "data/*.tsv", "art/*.png"):
        for source in (ROOT / "src").glob(pattern):
            shutil.copy2(source, out / "源码" / source.relative_to(ROOT / "src"))
    shutil.copy2(ROOT / "installer/build.sh", out / "源码")
    shutil.copytree(ROOT / "docs/来源与许可", out / "来源与许可")
    for doc in (ROOT / "docs").glob("*.md"):
        text = doc.read_text(encoding="utf-8").replace("](../src/", "](源码/")
        text = text.replace("工程源码在 `src/`，用 `make build` 编译。",
                            "源码在「源码」下，安装 .NET SDK 8.0.428 后运行 `bash build.sh` 编译。")
        (out / doc.name).write_text(text, encoding="utf-8")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--inputs", type=Path, default=ROOT / ".local")
    cli.add_argument("--verify", action="store_true")
    args = cli.parse_args()
    check(DLL, manage.dll_hash)
    print(manage.version, "组件校验通过", manage.dll_hash)
    if not args.verify:
        with tempfile.TemporaryDirectory(dir=ROOT / "artifacts") as tmp:
            out = Path(tmp) / "寻路手札"
            out.mkdir()
            assemble(args.inputs, out)
            archive = ROOT / f"artifacts/Lantern-{manage.version}.zip"
            # make_archive preserves executable bits on the Finder launchers.
            zipped = shutil.make_archive(str(Path(tmp) / "release"), "zip", tmp, out.name)
            Path(zipped).replace(archive)
            print(archive)
