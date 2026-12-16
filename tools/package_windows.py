from pathlib import Path
import sys
from zipfile import ZipFile,ZIP_DEFLATED
base=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(base/'installer'))
import manage
out=base/'artifacts'
guide=base/'docs/windows/安装与使用说明.pdf'
src=base
dst=out/f'寻路手札-{manage.version}-Windows-x64-Steam.zip'
def txt(s): return s.replace('\r\n','\n').replace('\n','\r\n').encode('utf-8-sig')
with ZipFile(dst,'w',compression=ZIP_DEFLATED,compresslevel=8) as z:
    root='寻路手札/'
    z.write(out/'Lantern.exe',root+'Lantern.exe')
    z.writestr(root+'先读我.txt',txt((base/'docs/windows/先读我.txt').read_text()))
    z.write(guide,root+'安装与使用说明.pdf')
    extra=root+'资料/'
    for path in sorted((src/'docs/来源与许可').iterdir()):
        z.write(path,extra+'来源与许可/'+path.name)
    for pat in ('*.cs','data/*.tsv','art/*.png'):
        for path in sorted((src/'src').glob(pat)):
            z.write(path,extra+'源码/src/'+str(path.relative_to(src/'src')))
    for name in ['NuGet.Config','Lantern.csproj']:
        z.write(src/name,extra+'源码/'+name)
    for path in sorted((base/'windows').iterdir()):
        if path.name=='go.mod' or (path.suffix=='.go' and not path.name.endswith('_test.go')):
            z.write(path,extra+'源码/winsetup/'+path.name)
    z.writestr(extra+'说明.txt',txt(f'''寻路手札 {manage.version}  /  Windows Steam 版

普通玩家只需运行压缩包解压后的 Lantern.exe。安装器内置手札组件和 1.4.0 回退版本，不含游戏原件或个人存档。
启动前会识别 Steam 游戏目录、正式版修订号和必要组件。安装时保留本机 Unity 清单的原始内容，追加 Lantern.dll 及 Wayfinder.Loader.Load 入口。
中文字体优先使用游戏资源，缺失时尝试宋体和微软雅黑。手柄沿用游戏输入系统。
配套 PDF 中的实机图来自手札的 Mac 游戏副本，供辨认游戏内入口和按键。

本包附带的源码供开发者阅读。构建手札需要 .NET SDK 8、原版游戏和对应的 Unity 托管程序集，构建安装器需要 Go。
在「源码」目录下用 PowerShell 指定你自己的 Managed 文件夹，例如

$env:HK_MANAGED = 'D:\\SteamLibrary\\steamapps\\common\\Hollow Knight\\hollow_knight_Data\\Managed'
dotnet build Lantern.csproj -c Release
Copy-Item .\\artifacts\\Release\\Lantern.dll .\\winsetup\\Lantern.dll
如需回退按钮，请把已发布的 1.4.0 手札 DLL 放在 winsetup 下，命名为 Lantern-1.4.0.dll。
Set-Location .\\winsetup
$env:GOOS = 'windows'
$env:GOARCH = 'amd64'
$env:CGO_ENABLED = '0'
go build -trimpath -buildvcs=false -ldflags="-H windowsgui" -o Lantern.exe .

游戏公告  https://steamcommunity.com/app/367520/allnews/?l=english
Windows 文件列表  https://steamdb.info/depot/367521/
数据来源与许可见同级文件夹。'''))
print(dst)
