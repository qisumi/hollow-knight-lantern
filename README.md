# 寻路手札 · Lantern

《空洞骑士》中文收集导航 Mod。**选中还没拿到的物品，手札就会标出当前房间该走的出口。** 换房后自动更新路线，走错了也能接着找。

**[下载 Windows x64 版](https://github.com/qisumi/hollow-knight-lantern/releases/download/v1.3.2/Lantern-1.3.2-Windows-x64-Steam.zip)**　·　**[下载 macOS 版](https://github.com/qisumi/hollow-knight-lantern/releases/download/v1.3.2/Lantern-1.3.2-macOS-Steam.zip)**　·　[Windows 图文说明](https://github.com/qisumi/hollow-knight-lantern/releases/download/v1.3.2/Lantern-1.3.2-Windows-Guide.pdf)　·　[版本说明与校验值](https://github.com/qisumi/hollow-knight-lantern/releases/tag/v1.3.2)

**v1.3.2**　仅适配 Steam 版 **1.5.12620**，支持键盘和手柄。手札会显示未探索区域和物品位置，含剧透。

![圣巢舆图在小镇广场与大黄蜂的战场之间画出金色路线，下方显示第一步和蛾翼披风的获取提示](docs/screenshots/map.png)

*想拿到冲刺能力？选中「蛾翼披风」，从德特茅斯下井，跟着金线去苍绿之径。*

## 安装与启动

完全退出游戏，下载上方对应平台的 ZIP 并**完整解压**。安装一次，以后从 Steam 照常启动。

| 平台 | 安装 | 卸载 |
| --- | --- | --- |
| Windows x64 | 双击 `Lantern.exe`，确认游戏目录。未自动找到时，选择原游戏的 `hollow_knight.exe`。支持从 1.3.1 直接升级。 | 再次运行安装器并确认卸载。请保留游戏目录里的 `Lantern-1.5.12620.backup.json`。 |
| macOS | 使用 Steam 默认安装路径，双击 `重新安装.command`。脚本调用 `/usr/bin/python3`。 | 在同一解压目录运行 `还原原版.command`。保留整个目录以便回退。 |

Windows 安装器未签名，尚未在 Windows 实机验证。游戏版本不符或已安装其他加载器时，请先停止安装。[Windows 安装与修复](docs/windows/先读我.txt) · [Mac 回退方法](docs/使用说明.md#切回旧地图或卸载)

## 第一次找收集品

1. **打开手札**　读档后按 `G` 或短按左摇杆，游戏会暂停。也可以从「暂停 → 选项 → 寻路手札」进入。
2. **选定目标**　左右切分类，上下选物品，选中即追踪。按 `V` 或手柄 `A` 可在房间地形和整条路线之间切换。
3. **跟着菱形走**　按 `Esc` 或手柄 `B` 返回。白点是你，空心菱形是下一步，画面边缘的箭头指向视野外的目标。

| 在手札里看遗漏和获取条件 | 合上手札，看右上角小地图和左侧路标 |
| --- | --- |
| ![井底的房间地形与蛾翼披风获取提示](docs/screenshots/journal.png) | ![井底实景，左侧金色路标指向十字路竖井](docs/screenshots/waypoint.png) |

**想冲 112%？** 从「全部拾遗」向左翻一页，查看还差哪些计分条件。「全部拾遗」列出 326 个目标，另有 207 个吉欧矿单独列出。完成度按 105 条条件独立计算，例如集齐 4 块面具碎片才加 1%。

### 走不通，或者不想跑回头路

遇到暂时过不去的门，在手札里按 `B` 或手柄 `RT` 避开这个出口。也可以按 `T` 或按下右摇杆打开长椅页，让手札比较从当前位置和各张长椅出发要经过多少个房间。

![寻找温泉下方的面具碎片时，从十字路温泉出发约需 2 室，比小镇广场少走 3 室](docs/screenshots/bench.png)

*同一块面具碎片，从小镇广场出发要走约 5 室，从十字路温泉出发只要 2 室。到达后仍需满足获取条件。*

- **旧档里长椅很少？** 主动坐下休息一次，手札就会把长椅记进当前存档。路过不会解锁。旧档里没有记录的长椅需要重新坐一次。
- **确认再出发**　选中长椅后按两次回车或手柄 `A`。传送会改变重生点、恢复体力并清空灵魂，已有暗影留在原处。战斗中、携带完好的娇嫩的花时以及钢魂模式下无法传送。

### 旅途设置

在长椅页按左右切到「旅途设置」，上下选择项目，按回车或手柄 `A` 切换。四项均默认开启，设置保存在本机，各存档共用。

| 首领血条 | 首领快速重试 |
| --- | --- |
| ![躁郁的毛里克战斗画面底部的首领血条](docs/screenshots/boss.png) | ![长椅复活后，画面下方提示起身返回首领房间或暂停取消](docs/screenshots/retry.png) |
| 在支持的战斗中，画面下方显示首领名称和当前阶段的剩余血量。 | 看到提示后，在 15 秒内从长椅起身即可返回战场入口。按暂停取消。 |

- **自动拾取吉欧**　无需装备「蜂群集结」。刚掉落的吉欧仍需要飞行时间，立刻换房可能漏捡。
- **死亡保留吉欧**　1.3.2 新增。普通冒险中死亡会保留已入账的吉欧，仍要击败暗影修复灵魂容器。升级前留在旧暗影里的吉欧需要在下次死亡前取回。

截图来自早期版本的 macOS 实机测试。1.3.2 的死亡保留功能已通过模拟事件测试，尚未实机验证。[查看验证范围](docs/使用说明.md#验证范围)

## 操作速查

手柄按 Xbox 布局标注。探索时长按左摇杆也能切换指引。如果摇杆按键已绑定游戏动作，请从暂停菜单进入手札。

| 操作 | 键盘 | 手柄 |
| --- | --- | --- |
| 打开手札 / 合上手札 | `G` / `Esc` | 短按左摇杆 / `B` |
| 切换类别 / 选择目标 | 左右 / 上下 | 十字键或摇杆 |
| 切换本室图与舆图 | `V` | `A` |
| 筛选未收集、本区遗漏、可尝试、已收集 | `/` | `X` |
| 避开出口 / 清除绕行 | `B` / `R` | `RT` / `Y` |
| 切换小地图、仅路标、隐藏指引 | `H` | `LT` |
| 打开长椅页 | `T` | 按下右摇杆 |

[完整操作与收集范围](docs/使用说明.md) · [长椅记录核验](docs/长椅记录核验.md) · [数据来源与许可](docs/来源与许可)

## 开发与构建

<details>
<summary>展开查看环境配置、代码入口和发布流程</summary>

### 开始开发

打开 `Lantern.sln` 可以同时查看 Mod 和独立寻路测试。只改 Mod 时也可打开 `Lantern.csproj`。项目用 .NET SDK 8.0.428 编译 C#，运行时由游戏的 Unity/Mono 提供。无需安装 Unity 编辑器或下载 NuGet 包。

```bash
make build
make test
```

以下命令在 macOS 上运行。若缺少指定版本，运行 `make sdk`，脚本从微软下载并校验 SHA-512，只安装到当前项目的 `.tools/dotnet/`。IDE 若找不到 SDK，将 .NET CLI 可执行文件指向该目录下的 `dotnet`。

| 命令 | 作用 |
| --- | --- |
| `make build` | 编译到 `artifacts/Release/Lantern.dll`，不修改游戏 |
| `make test` | 在本机运行数据、安装器、长椅和路线测试，使用合成数据，无需游戏或存档 |
| `make verify` | 编译、测试，并与 1.3.2 已发布 DLL 的 SHA-256 比对 |
| `make windows` | 使用 Go 1.22 或更高版本交叉构建 Windows x64 安装包，输出到 `artifacts/` |
| `make package` | 通过发布校验后生成 `artifacts/Lantern-1.3.2.zip`，含回退工具 |
| `./tools/dotnet.sh build Lantern.sln -c Release -m:1` | 从命令行编译整个解决方案 |

默认从下列 Steam 安装目录读取引用。游戏位于其他位置时，可运行 `HK_MANAGED="/实际路径/Managed" make build`。此选项只调整编译依赖，安装脚本仍按本机 Steam 路径和版本检查。

```text
~/Library/Application Support/Steam/steamapps/common/Hollow Knight/hollow_knight.app/Contents/Resources/Data/Managed
```

### 代码入口

| 文件 | 负责内容 |
| --- | --- |
| [Survey.cs](src/Survey.cs)、[Atlas.cs](src/Atlas.cs) | 启动、场景更新、收集判定与路线搜索 |
| [Chart.cs](src/Chart.cs)、[Folio.cs](src/Folio.cs)、[Terrain.cs](src/Terrain.cs)、[Landmarks.cs](src/Landmarks.cs)、[Ink.cs](src/Ink.cs) | 地图布局、房间轮廓、图标与绘制 |
| [Journal.cs](src/Journal.cs)、[Pages.cs](src/Pages.cs)、[Controller.cs](src/Controller.cs) | 暂停菜单入口、手札内容、键盘和手柄操作 |
| [SeatHistory.cs](src/SeatHistory.cs)、[Seats.cs](src/Seats.cs)、[Travel.cs](src/Travel.cs)、[RestPage.cs](src/RestPage.cs) | 主动休息记录、长椅排序、传送与设置页 |
| [Encounter.cs](src/Encounter.cs)、[Rematch.cs](src/Rematch.cs)、[Assists.cs](src/Assists.cs) | 首领识别、血条、快速重试与自动拾取 |
| [KeepGeo.cs](src/KeepGeo.cs)、[Settings.cs](src/Settings.cs) | 死亡结算与旅途设置 |
| [src/data](src/data) | 11 张 TSV，按文件名嵌入 DLL。表头顺序和空列需与加载代码对应 |

[寻路测试](tests/routing/Program.cs) 直接编译生产版的 Atlas、Seats 与 SeatHistory，模拟游戏事件，并用独立的正向搜索核对长椅推荐。测试覆盖静态逻辑。修改菜单、原版存档事件或场景切换后，仍需用隔离副本验证真实的 Unity 行为。

### 发布和回退

`make build` 和 `make test` 适合日常修改。发布校验绑定 1.3.2，改动 DLL 后校验失败属于预期行为。发布新版时同步更新 [加载版本](src/Survey.cs)、[安装器中的版本与摘要](installer/manage.py)、[打包清单](tools/package.py)、回退命令和文档。保留上一版的摘要，确保安装器能识别旧版本。

`make package` 从本机忽略目录 `.local/` 取用四份手札旧 DLL 和两份原版加载清单。新克隆可将 1.3.2 发布目录中的 `组件/Lantern-1.1.dll`、`组件/Lantern-1.2.dll`、`组件/Lantern-1.3.dll`、`组件/Lantern-1.3.1.dll` 和 `本机备份/*.json` 按原目录结构放在 `.local/`，也可在 `make verify` 后运行 `/usr/bin/python3 -IB tools/package.py --inputs "/已有的发布目录"`。文件会逐项校验。单独编译和测试不需要这些文件。

安装或回退前先退出游戏，解压后使用发布目录中的 `.command` 工具。仓库里的 `installer/commands` 仅供打包。游戏程序集、个人存档、旧版二进制和构建缓存均不进入 Git。路网与长椅数据的来源和许可见 [路网说明](docs/来源与许可/房间与通路.txt) 和 [长椅说明](docs/来源与许可/长椅.txt)。

</details>
