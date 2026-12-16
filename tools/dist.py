"""Check local release contents and stage all public assets. No network calls."""
from hashlib import sha256
from pathlib import Path, PurePosixPath
import shutil
import sys
from zipfile import ZipFile

sys.path.insert(0, str(Path(__file__).resolve().parent))
from package import DLL, PREVIOUS, ROOT, check, manage
import package_deck

VERSION = manage.version
BUILD = ROOT / "artifacts"
OUT = BUILD / VERSION / "github"
MAC = BUILD / f"Lantern-{VERSION}.zip"
WIN = BUILD / f"寻路手札-{VERSION}-Windows-x64-Steam.zip"
GUIDE = ROOT / "docs/windows/安装与使用说明.pdf"
PREFIX = "寻路手札/"


def require(ok, message):
    if not ok:
        raise SystemExit(message)


def verify_contents(archive, source):
    require(archive.testzip() is None, "压缩包损坏")
    names = archive.namelist()
    require(len(names) == len(set(names)), "压缩包有重复路径")
    for name in names:
        p = PurePosixPath(name)
        require(name.startswith(PREFIX) and "\\" not in name
                and not any(part.startswith(".") for part in p.parts)
                and p.suffix.lower() not in (".dat", ".log", ".app", ".pdb"),
                "发布包包含意外路径 " + name)
    for ext in ("*.cs", "art/*.png", "data/*.tsv"):
        for file in (ROOT / "src").glob(ext):
            key = PREFIX + source + file.relative_to(ROOT / "src").as_posix()
            require(archive.read(key) == file.read_bytes(), "打包内容与源码不符 " + key)


def stage():
    check(DLL, manage.dll_hash)
    artifact = DLL.read_bytes()
    with ZipFile(MAC) as mac:
        verify_contents(mac, "源码/")
        require(mac.read(PREFIX + "组件/Lantern.dll") == artifact, "Mac 组件不匹配")
        for version, digest in PREVIOUS.items():
            data = mac.read(PREFIX + f"组件/Lantern-{version}.dll")
            require(sha256(data).hexdigest() == digest, "回退组件不匹配 " + version)
        prior = mac.read(PREFIX + "组件/Lantern-1.4.0.dll")
        for name, digest in manage.manifests.items():
            require(sha256(mac.read(PREFIX + "本机备份/" + name)).hexdigest() == digest, name)
        for launcher in (ROOT / "installer/commands").glob("*.command"):
            info = mac.getinfo(PREFIX + launcher.name)
            require(info.external_attr >> 16 & 0o111 and mac.read(info) == launcher.read_bytes(),
                    "启动命令缺失或不可执行 " + launcher.name)
        require(mac.read(PREFIX + "组件/manage.py") == (ROOT / "installer/manage.py").read_bytes(),
                "Mac 安装工具不匹配")

    with ZipFile(WIN) as win:
        verify_contents(win, "资料/源码/src/")
        setup = win.read(PREFIX + "Lantern.exe")
        offset = int.from_bytes(setup[60:64], "little")
        require(setup[:2] == b"MZ" and setup[offset:offset+6] == b"PE\x00\x00\x64\x86",
                "需要 Windows x64 安装器")
        require(artifact in setup and prior in setup, "Windows 安装器缺少正式版或回退组件")
        require(win.read(PREFIX + "安装与使用说明.pdf") == GUIDE.read_bytes(), "说明与安装包不匹配")
        require(not any(n.lower().endswith((".dll", ".json")) for n in win.namelist()),
                "Windows 包不应携带独立 DLL 或 Mac 游戏清单")

    package_deck.verify()
    OUT.mkdir(exist_ok=True, parents=True)
    sums = []
    for source, suffix in ((MAC, "macOS-Steam.zip"), (WIN, "Windows-x64-Steam.zip"),
                           (GUIDE, "Windows-Guide.pdf"), (package_deck.ARCHIVE, "SteamDeck.tar.gz")):
        target = OUT / f"Lantern-{VERSION}-{suffix}"
        shutil.copyfile(source, target)
        digest = sha256(source.read_bytes()).hexdigest()
        check(target, digest)
        sums.append(f"{digest}  {target.name}\n")
    (OUT / "SHA256SUMS.txt").write_text("".join(sums), encoding="ascii")
    print(f"{VERSION} 三平台组件与资料校验通过。发布文件已写入 {OUT}")


if __name__ == "__main__":
    stage()
