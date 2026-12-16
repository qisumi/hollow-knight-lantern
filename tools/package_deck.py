"""Build the SteamOS installer and a reproducible tarball with executable permissions."""
import gzip
from io import BytesIO
import os
from pathlib import Path
import shutil
from struct import unpack_from
import subprocess
import sys
import tarfile
import tempfile

sys.path.insert(0, str(Path(__file__).resolve().parent))
from package import DLL, ROOT, check, manage

ARCHIVE = ROOT / f"artifacts/Lantern-{manage.version}-SteamDeck.tar.gz"
OLD = ROOT / ".local/组件/Lantern-1.4.0.dll"
FOLDER = "Lantern-SteamDeck"
SHARED = ("go.mod", "compatibility.go", "discovery.go", "install.go", "install_test.go")


def sources():
    # Build in an empty module. Never pick up another GOOS entry point,
    # stale embedded DLLs, local Steam data, or a Windows manifest backup.
    files = {name: ROOT / "windows" / name for name in SHARED}
    for path in sorted((ROOT / "steamdeck").glob("*.go")):
        if path.name in files:
            raise SystemExit(f"安装器源码重名 {path.name}")
        files[path.name] = path
    return files


def documents():
    files = {"先读我.txt": ROOT / "docs/steamdeck/先读我.txt"}
    for path in sorted((ROOT / "docs/来源与许可").iterdir()):
        if path.suffix in (".txt", ".md", ".tsv"):
            files["资料/来源与许可/" + path.name] = path
    for pattern in ("src/*.cs", "src/data/*.tsv", "src/art/*.png", "Lantern.csproj", "NuGet.Config"):
        for path in sorted(ROOT.glob(pattern)):
            files["资料/源码/" + path.relative_to(ROOT).as_posix()] = path
    for name, path in sources().items():
        files["资料/源码/steamsetup/" + name] = path
    return files


def check_inputs():
    check(DLL, manage.dll_hash)
    check(OLD, manage.atlas_hash)
    if f'const deckVersion = "{manage.version}"' not in (ROOT / "steamdeck/main.go").read_text(encoding="utf-8"):
        raise SystemExit("Steam Deck 版本号与手札不一致")


def build(module):
    for name, path in sources().items():
        shutil.copyfile(path, module / name)
    for path in (DLL, OLD):
        shutil.copyfile(path, module / path.name)
    env = dict(os.environ, GOWORK="off", CGO_ENABLED="0")
    subprocess.run(["go", "test", "-count=1", "./..."], cwd=module, env=env, check=True)
    env.update(GOOS="linux", GOARCH="amd64", GOAMD64="v1")
    subprocess.run(["go", "vet", "./..."], cwd=module, env=env, check=True)
    subprocess.run(["go", "build", "-trimpath", "-buildvcs=false", "-ldflags=-s -w",
                    "-o", "Lantern", "."], cwd=module, env=env, check=True)
    return (module / "Lantern").read_bytes()


def write_archive(path, binary):
    with path.open("wb") as dest, gzip.GzipFile(filename="", fileobj=dest, mode="wb", mtime=0) as gz:
        with tarfile.open(fileobj=gz, mode="w", format=tarfile.GNU_FORMAT, encoding="utf-8") as tar:
            folder = tarfile.TarInfo(FOLDER)
            folder.type, folder.mode = tarfile.DIRTYPE, 0o755
            tar.addfile(folder)

            def add(name, data, mode=0o644):
                info = tarfile.TarInfo(FOLDER + "/" + name)
                info.size, info.mode = len(data), mode
                tar.addfile(info, BytesIO(data))

            add("Lantern", binary, 0o755)
            for name, file in documents().items():
                if file.is_symlink() or not file.is_file():
                    raise SystemExit(f"无效的安装包资料 {file}")
                add(name, file.read_bytes())


def verify(path=ARCHIVE):
    check_inputs()
    docs = documents()
    with tarfile.open(path, "r:gz", encoding="utf-8") as tar:
        expected = [FOLDER] + [FOLDER + "/" + key for key in ("Lantern", *docs)]
        if tar.getnames() != expected or not tar.getmember(FOLDER).isdir():
            raise SystemExit("Steam Deck 包内出现缺失、重复或意外路径")
        for item in tar.getmembers()[1:]:
            name = item.name.split("/", 1)[1]
            if not item.isfile() or item.mode != (0o755 if name == "Lantern" else 0o644):
                raise SystemExit(f"Steam Deck 文件权限或类型异常 {name}")
            data = tar.extractfile(item).read()
            if name == "Lantern":
                if data[:6] != b"\x7fELF\x02\x01" or unpack_from("<H", data, 18)[0] != 62:
                    raise SystemExit("需要 Linux x86-64 安装器")
                offset, = unpack_from("<Q", data, 32)
                size, count = unpack_from("<HH", data, 54)
                if any(unpack_from("<I", data, offset + i * size)[0] == 3 for i in range(count)):
                    raise SystemExit("安装器依赖动态加载器")
                if DLL.read_bytes() not in data or OLD.read_bytes() not in data:
                    raise SystemExit("安装器缺少已验证的 1.4.1 或 1.4.0 组件")
            elif data != docs[name].read_bytes():
                raise SystemExit(f"安装包与源码或说明不一致 {name}")


if __name__ == "__main__":
    check_inputs()
    with tempfile.TemporaryDirectory(dir=ARCHIVE.parent) as temp:
        work = Path(temp)
        out = work / ARCHIVE.name
        write_archive(out, build(work))
        verify(out)
        out.replace(ARCHIVE)
    print(ARCHIVE)
