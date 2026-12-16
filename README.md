# 寻路手札 · Lantern

Steam Windows x64 和 macOS 版《空洞骑士》1.5.12620 的中文收集与导航 Mod。当前版本为 **1.3.2**。支持实时地图、收集清单、112% 计分、手柄操作、长椅传送与推荐、首领重试、血条、自动拾取吉欧和死亡保留吉欧。

[游戏内使用说明](docs/使用说明.md) · [长椅记录核验](docs/长椅记录核验.md) · [数据来源与许可](docs/来源与许可)

## 1.3.2

在长椅页按左右进入旅途设置。第二项「死亡保留吉欧」默认开启，独立保存。实现见 [KeepGeo.cs](src/KeepGeo.cs) 和 [Settings.cs](src/Settings.cs)。Windows 安装器支持从 1.3.1 升级。运行 `make windows` 可用 Go 和本地游戏引用生成 Windows x64 包，输出在 artifacts 下。Mac 版使用 `make package`。

## 开始开发

打开 `Lantern.sln` 可以同时查看 Mod 和独立寻路测试。只改 Mod 时也可打开 `Lantern.csproj`。项目用 .NET SDK 8.0.428 编译 C#，运行时由游戏的 Unity/Mono 提供。无需安装 Unity 编辑器或下载 NuGet 包。

```bash
make build
make test
```

这台 Mac 的仓库已配好本地 SDK。新克隆若缺少指定版本，运行 `make sdk`，脚本从微软下载并校验 SHA-512，只安装到当前项目的 `.tools/dotnet/`。IDE 若找不到 SDK，将 .NET CLI 可执行文件指向该目录下的 `dotnet`。

| 命令 | 作用 |
| --- | --- |
| `make build` | 编译到 `artifacts/Release/Lantern.dll`，不修改游戏 |
| `make test` | 在本机运行数据、安装器、长椅和路线测试，使用合成数据，无需游戏或存档 |
| `make verify` | 编译、测试，并与 1.3.2 已发布 DLL 的 SHA-256 比对 |
| `make package` | 通过发布校验后生成 `artifacts/Lantern-1.3.2.zip`，含回退工具 |
| `./tools/dotnet.sh build Lantern.sln -c Release -m:1` | 从命令行编译整个解决方案 |

默认从下列 Steam 安装目录读取引用。游戏位于其他位置时，可运行 `HK_MANAGED="/实际路径/Managed" make build`。此选项只调整编译依赖，安装脚本仍按本机 Steam 路径和版本检查。

```text
~/Library/Application Support/Steam/steamapps/common/Hollow Knight/hollow_knight.app/Contents/Resources/Data/Managed
```

## 代码入口

| 文件 | 负责内容 |
| --- | --- |
| [Survey.cs](src/Survey.cs)、[Atlas.cs](src/Atlas.cs) | 启动、场景更新、收集判定与路线搜索 |
| [Chart.cs](src/Chart.cs)、[Folio.cs](src/Folio.cs)、[Terrain.cs](src/Terrain.cs)、[Landmarks.cs](src/Landmarks.cs)、[Ink.cs](src/Ink.cs) | 地图布局、房间轮廓、图标与绘制 |
| [Journal.cs](src/Journal.cs)、[Pages.cs](src/Pages.cs)、[Controller.cs](src/Controller.cs) | 暂停菜单入口、手札内容、键盘和手柄操作 |
| [SeatHistory.cs](src/SeatHistory.cs)、[Seats.cs](src/Seats.cs)、[Travel.cs](src/Travel.cs)、[RestPage.cs](src/RestPage.cs) | 主动休息记录、长椅排序、传送与设置页 |
| [Encounter.cs](src/Encounter.cs)、[Rematch.cs](src/Rematch.cs)、[Assists.cs](src/Assists.cs) | 首领识别、血条、快速重试、吉欧和偏好设置 |
| [src/data](src/data) | 11 张 TSV，按文件名嵌入 DLL。表头顺序和空列需与加载代码对应 |

[寻路测试](tests/routing/Program.cs) 直接编译生产版的 Atlas、Seats 与 SeatHistory，模拟游戏事件，并用独立的正向搜索核对长椅推荐。测试覆盖静态逻辑。修改菜单、原版存档事件或场景切换后，仍需用隔离副本验证真实的 Unity 行为。

## 发布和回退

`make build` 和 `make test` 适合日常修改。发布校验绑定 1.3.2，改动 DLL 后校验失败属于预期行为。发布新版时同步更新 [加载版本](src/Survey.cs)、[安装器中的版本与摘要](installer/manage.py)、[打包清单](tools/package.py)、回退命令和文档。保留上一版的摘要，确保安装器能识别旧版本。

`make package` 从本机忽略目录 `.local/` 取用四份手札旧 DLL 和两份原版加载清单。新克隆可将 1.3.2 发布目录中的 `组件/Lantern-1.1.dll`、`组件/Lantern-1.2.dll`、`组件/Lantern-1.3.dll`、`组件/Lantern-1.3.1.dll` 和 `本机备份/*.json` 按原目录结构放在 `.local/`，也可在 `make verify` 后运行 `/usr/bin/python3 -IB tools/package.py --inputs "/已有的发布目录"`。文件会逐项校验。单独编译和测试不需要这些文件。

安装或回退前先退出游戏，解压后使用发布目录中的 `.command` 工具。仓库里的 `installer/commands` 仅供打包。游戏程序集、个人存档、旧版二进制和构建缓存均不进入 Git。路网与长椅数据的来源和许可见 [路网说明](docs/来源与许可/房间与通路.txt) 和 [长椅说明](docs/来源与许可/长椅.txt)。
