# 寻路手札 · Lantern

《空洞骑士》中文收集导航 Mod。**选中还没拿到的物品，手札就会标出当前房间该走的出口。** 换房后自动更新路线，走错了也能接着找。想回镇买东西、找温泉或练首领，可以翻开全境图，直接选地点。

**[下载 Windows x64 安装包](https://github.com/qisumi/hollow-knight-lantern/releases/download/v1.4.1/Lantern-1.4.1-Windows-x64-Steam.zip)**　·　**[下载 macOS 安装包](https://github.com/qisumi/hollow-knight-lantern/releases/download/v1.4.1/Lantern-1.4.1-macOS-Steam.zip)**　·　**[下载 Steam Deck 安装包](https://github.com/qisumi/hollow-knight-lantern/releases/download/v1.4.1/Lantern-1.4.1-SteamDeck.tar.gz)**

[Steam Deck 安装与手柄操作](#steam-deck-快速安装)　·　[Windows 图文说明](https://github.com/qisumi/hollow-knight-lantern/releases/download/v1.4.1/Lantern-1.4.1-Windows-Guide.pdf)　·　[SHA-256 校验值](https://github.com/qisumi/hollow-knight-lantern/releases/download/v1.4.1/SHA256SUMS.txt)

**[1.4.1 正式版](https://github.com/qisumi/hollow-knight-lantern/releases/tag/v1.4.1)** 加入了[商店清单](#商店清单)和[骨钉与跳跃辅助](#旅途设置)。自动锁定、骨钉延伸、攻击间隔缩短、辅助下劈默认开启，可在旅途设置分别关闭。

适配 Steam 版 **1.5.12620**，支持键盘和手柄。手札会显示未探索区域和物品位置，含剧透。

![全境图选中幼虫之家，显示预览路线、幼虫数量和剩余房间](docs/screenshots/overview.png)

*选「幼虫之家」，右侧会显示这个档救了多少只、离虫爷爷还有几间房。只看路线不用确认。*

## 从哪里开始

| 想做的事 | 打开手札后这样走 |
| --- | --- |
| 看身上的钱能买几件 | 选中商店，按回车或 `A` 展开清单，再按一次看路线。 |
| 轻松跳过连续尖刺 | 合上手札，按住跳跃，左右控制落点。松手停止辅助下劈。 |
| 找骨钉匠、地图店、车站或温泉 | 按 `M`，手柄依次按 `A → X`。左右换图层，上下选地点，回车或 `A` 开始引路。 |
| 卡在紫色蘑菇或尖刺前 | 按 `F` 或轻按 `Y` 看「此地」。笔记优先列出本室技巧、当前目标和附近线索。 |
| 想知道首领怎么躲 | 进入可暂停的已识别战斗后，按 `G` 或短按左摇杆，直接看「辨招、应对、留意」。 |
| 绕去补给后接着全收集 | 在手札内按 `F → R`，手柄按 `Y → X`。原目标仍在当前筛选范围时会恢复追踪。 |

| 常去地点 · 下次强化要带什么 | 此地 · 蘑菇怎么跳得更高 |
| --- | --- |
| ![在常去地点中查看骨钉匠的费用、用途和通路条件](docs/screenshots/places.png) | ![进入紫色蘑菇洞穴后，笔记优先提示下劈反弹](docs/screenshots/trails.png) |
| 小镇 · 店门、车站和井口 | 战斗 · 暂停时直接看当前对手 |
| ![德特茅斯各店的图针与门口一一相连](docs/screenshots/town.png) | ![毛里克战斗笔记，分辨招、应对和留意三个小节](docs/screenshots/battle-guide.png) |

**5 个图层，166 条笔记。** 常去地点 28 处、交通 16 站、长椅 47 张、探索技巧 28 条、首领打法 47 篇。16 个区域配有独立风景线稿。全境图显示的是简化的房间关系，进房后请看本室地形和出口。攻略与图标随 Mod 本地加载。[查看骨钉匠图针](docs/screenshots/smith.png) · [查看螳螂领主打法](docs/screenshots/tactics.png)

## 安装与启动

完全退出游戏，下载上方对应平台的安装包并**完整解压**。安装一次，以后从 Steam 照常启动。

| 平台 | 安装 | 回退与卸载 |
| --- | --- | --- |
| Windows x64 | 双击 `Lantern.exe`，确认游戏目录。未自动找到时，选择原游戏的 `hollow_knight.exe`。 | 再次运行同版安装器，选「是」卸载，「否」查看回退选项，「取消」保持现状。请保留游戏目录里的 `Lantern-1.5.12620.backup.json`。 |
| macOS | 使用 Steam 默认安装路径，双击 `重新安装.command`。脚本调用 `/usr/bin/python3`。 | 在解压目录双击对应版本的回退工具，或双击 `还原原版.command` 卸载。请保留整个解压目录。 |
| Steam Deck | [切换到桌面](#steam-deck-快速安装)，解压 `tar.gz`，打开 `Lantern`。可识别 Linux 原生版与 Proton 下的 Windows 版。 | 重新打开 `Lantern`，选择「回退到 1.4.0」或「卸载手札，恢复原版」。 |

**从旧版升级**　1.3.1、1.3.2、1.4.0、1.4.1-aim.1 和 1.4.1-preview.2 都能直接升级到 1.4.1，已有设置会保留。三个平台均可回退至 [1.4.0](https://github.com/qisumi/hollow-knight-lantern/releases/tag/v1.4.0)。Mac 也可用 `回退至1.4.1-aim.1.command` 切回早期自动锁定版。

Windows 安装器未签名，尚未在 Windows 实机验证。游戏版本不符或已安装其他加载器时，请先停止安装。[Windows 安装与修复](docs/windows/先读我.txt) · [Mac 回退方法](docs/使用说明.md#切回旧地图或卸载)

### Steam Deck 快速安装

1. 退出游戏，按 **STEAM → 电源 → [切换至桌面](https://help.steampowered.com/zh-cn/faqs/view/69E3-14AF-9764-4C28)**。把 [Steam Deck 包](https://github.com/qisumi/hollow-knight-lantern/releases/download/v1.4.1/Lantern-1.4.1-SteamDeck.tar.gz) 解压到主文件夹。
2. 打开 `Lantern-SteamDeck` 里的 **`Lantern`**。核对游戏路径，选「安装 1.4.1」并确认。无需切换兼容模式或使用 `sudo`。
3. 返回游戏模式，照常从 Steam 启动。读档后短按 **左摇杆** 打开手札。按 **LT** 切换小地图，按 **右摇杆 → 方向键右** 进入旅途设置，按 **B** 返回。

<details>
<summary>查看安装器截图、microSD 找不到游戏和无法执行时的处理方法</summary>

| 第一次运行 | 再次运行 |
| --- | --- |
| ![安装器显示原生版和游戏路径，选择安装 1.4.1](docs/screenshots/steamdeck-install.png) | ![安装后可以检查状态、回退或卸载](docs/screenshots/steamdeck-manage.png) |

- **没有执行选项**　右键 `Lantern`，在「属性 → 权限」允许作为程序执行。也可以在解压目录打开终端，运行 `chmod +x ./Lantern && ./Lantern --terminal`。
- **找不到游戏**　确认 microSD 已挂载，在 Steam 里用「管理 → 浏览本地文件」定位游戏，再在安装器中选择同一个 `Hollow Knight` 文件夹。输入 `./Lantern --status` 可只读检查状态。
- **准备更换兼容模式**　先用手札安装器卸载，等 Steam 下载完成再安装。原生版和 Proton 分别保存原始清单，请保留游戏目录里的备份。

上图来自 1280×800 的隔离 Linux 桌面。已用模拟游戏目录验证安装、修复、回退和卸载，尚未在实体 Steam Deck 上运行游戏。[查看包内说明](docs/steamdeck/先读我.txt)

</details>

## 第一次找收集品

1. **打开手札**　读档后按 `G` 或短按左摇杆，游戏会暂停。也可以从「暂停 → 选项 → 寻路手札」进入。
2. **选定目标**　左右切分类，上下选物品，选中即追踪。按 `V` 或手柄 `A` 查看整条路线。选中合并的店铺时，手柄先按 `A` 看清单，再按一次看路线。
3. **跟着菱形走**　按 `Esc` 或手柄 `B` 返回。白点是你，空心菱形是下一步，画面边缘的箭头指向视野外的目标。

![从十字路鹿角虫站前往苍绿之径的大黄蜂战场，金线给出途经房间](docs/screenshots/map.png)

*选「能力 → 蛾翼披风」，看下方第一步和获取提示。金线表示可尝试，灰线旁会提示还缺什么，点线表示乘车。*

| 在手札里看遗漏和获取条件 | 合上手札，看右上角小地图和右侧路标 |
| --- | --- |
| ![十字路车站的房间地形与蛾翼披风获取提示](docs/screenshots/journal.png) | ![车站实景，右侧路标指向站外竖井](docs/screenshots/waypoint.png) |

**想冲 112%？** 从「全部拾遗」向左翻一页，查看还差哪些计分条件。「全部拾遗」列出 326 个目标，另有 207 个吉欧矿单独列出。完成度按 105 条条件独立计算，例如集齐 4 块面具碎片才加 1%。

### 商店清单

同一家店有多件符合筛选的商品时，右栏只留一行。比如斯莱店内还有 14 件没买，选中这一行就能看出手头的吉欧能买几件、买齐现货还差多少。只剩一件时直接显示物品。左栏统计仍按件计算。

| 同一家店只占一行 | 按回车或手柄 `A` 展开清单 |
| --- | --- |
| ![斯莱商店的 14 件商品合并展示，归还钥匙单列](docs/screenshots/shop-list.png) | ![清单按解锁情况和价格排列，显示单件条件与合计预算](docs/screenshots/shop-detail.png) |

上下翻看价格和解锁条件，再按回车或 `A` 看去商店的路线，`Esc` 或手柄 `B` 返回。只想赶路可直接按 `V`。预算按当前筛选，从便宜的现货算起，尚未解锁的下一档暂不计入。手札不会代购。

### 走不通，或者不想跑回头路

遇到暂时过不去的门，在手札里按 `B` 或手柄 `RT` 避开这个出口。也可以按 `T` 或按下右摇杆打开长椅页，让手札比较从当前位置和各张长椅出发要经过多少个房间。

| 长椅传送 | 旅途设置 |
| --- | --- |
| ![以蛾翼披风为目标时，小镇广场排在推荐列表首位](docs/screenshots/bench.png) | ![八项旅途设置均可独立切换](docs/screenshots/settings.png) |

在全境图的长椅图层选中已记录且当前可用的椅子，按 `T` 或按下右摇杆，可直接在传送页选中它。普通图针引路依旧是步行导航。

- **旧档里长椅很少？** 主动坐下休息一次，手札就会把长椅记进当前存档。路过不会解锁。旧档里没有记录的长椅需要重新坐一次。
- **确认再出发**　选中长椅后按两次回车或手柄 `A`。传送会改变重生点、恢复体力并清空灵魂，已有暗影留在原处。战斗中、携带完好的娇嫩的花时以及钢魂模式下无法传送。

### 旅途设置

按 `G → T → 右` 或依次按下左摇杆、右摇杆、方向键右，进入「旅途设置」。上下选择，按回车或手柄 `A` 切换。八项默认开启，升级保留已经保存的选择。设置保存在本机，各存档共用。

**四项辅助可以分别调整。**

| 功能 | 操作与效果 |
| --- | --- |
| 骨钉自动锁定 | 边退边打时，普通挥击朝向最近的可攻击敌人。可选上下左右，空中才能向下，手动上劈、下劈优先。 |
| 骨钉延伸 | 普通挥击的刀光和判定同步放大 **12%**，可叠加修长之钉和骄傲印记。 |
| 攻击间隔缩短 | 连续普通挥击的间隔缩短 **15%**，可叠加快速劈砍。仍需逐次按攻击，单次伤害和蓄力时间保持原样。 |
| 辅助下劈 | 起跳后**按住跳跃**，在落向可反弹的尖刺、锯片或紫蘑菇时自动下劈。自己控制左右和落点，松手停止下一次出刀。 |

| 尖刺走廊 · 按住跳跃，调整方向 | 紫蘑菇 · 弹起后对准下一处落点 |
| --- | --- |
| ![下落时自动向尖刺出刀](docs/screenshots/pogo.png) | ![在紫蘑菇上自动下劈后弹起](docs/screenshots/pogo-shroom.png) |

下劈要实际命中才能反弹。普通敌人、酸液和荆棘不会触发辅助。遇到窄平台时可以提前松手，自己接管下一刀。

| 首领血条 | 首领快速重试 |
| --- | --- |
| ![躁郁的毛里克战斗画面底部的首领血条](docs/screenshots/boss.png) | ![长椅复活后，画面下方提示起身返回首领房间或暂停取消](docs/screenshots/retry.png) |
| 在支持的战斗中，画面下方显示首领名称和当前阶段的剩余血量。 | 看到提示后，在 15 秒内从长椅起身即可返回战场入口。按暂停取消。 |

- **自动拾取吉欧**　无需装备「蜂群集结」。刚掉落的吉欧仍需要飞行时间，立刻换房可能漏捡。
- **死亡保留吉欧**　普通冒险中死亡会保留已入账的吉欧，仍要击败暗影修复灵魂容器。升级前留在旧暗影里的吉欧需要在下次死亡前取回。

新版界面截自隔离的 macOS 游戏副本，部分截图在测试档里临时解锁了复仇之魂，用于展示可通行的路线。首领血条与快速重试沿用此前实机截图。未逐场实测所有打法。[查看验证范围](docs/使用说明.md#验证范围)

## 操作速查

手柄按 Xbox 布局标注。探索时长按左摇杆也能切换指引。如果摇杆按键已绑定游戏动作，请从暂停菜单进入手札。

| 操作 | 键盘 | 手柄 |
| --- | --- | --- |
| 打开手札 / 合上手札 | `G` / `Esc` | 短按左摇杆 / `B` |
| 切换类别 / 选择目标 | 左右 / 上下 | 十字键或摇杆 |
| 切换本室图与舆图 | `V` | `A`，合并店铺时按两次 |
| 展开商店清单 / 返回 | 回车 / `Esc` | `A` / `B` |
| 本室图筛选未收集、本区遗漏、可尝试、已收集 | `/` | `X` |
| 展开全境图 / 返回舆图 | `M` | 舆图页按 `X` |
| 打开旅人笔记 | `F` | 轻按 `Y` |
| 全境或笔记中确认引路 | 回车 | `A` |
| 笔记中恢复原收集目标 | `R` | `X` |
| 一次翻 8 项 | `PgUp` / `PgDn` | `LB` / `RB` |
| 本室图或舆图中避开出口，再按恢复 | `B` | `RT` |
| 清除绕行并重新推荐最近目标 | `R` | 长按 `Y` |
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
| `make test` | 在本机运行数据、商店、挥击、安装器、长椅和路线测试，使用合成数据，无需游戏或存档 |
| `make verify` | 编译、测试，并与正式版 DLL 的 SHA-256 比对 |
| `make windows` | 使用 Go 1.22 或更高版本交叉构建 Windows x64 安装包，输出到 `artifacts/` |
| `make steamdeck` | 运行安装器测试，交叉构建 Linux x86-64 安装器及 `artifacts/Lantern-1.4.1-SteamDeck.tar.gz` |
| `make package` | 通过发布校验后生成 `artifacts/Lantern-1.4.1.zip`，含回退工具 |
| `make dist` | 构建三平台安装包，核对回退组件和内嵌资源，在 `artifacts/1.4.1/github/` 生成五个发布文件，不推送 |
| `./tools/dotnet.sh build Lantern.sln -c Release -m:1` | 从命令行编译整个解决方案 |

默认从下列 Steam 安装目录读取引用。游戏位于其他位置时，可运行 `HK_MANAGED="/实际路径/Managed" make build`。此选项只调整编译依赖，安装脚本仍按本机 Steam 路径和版本检查。

```text
~/Library/Application Support/Steam/steamapps/common/Hollow Knight/hollow_knight.app/Contents/Resources/Data/Managed
```

### 代码入口

| 文件 | 负责内容 |
| --- | --- |
| [Survey.cs](src/Survey.cs)、[Atlas.cs](src/Atlas.cs) | 启动、场景更新、收集判定与路线搜索 |
| [ShopList.cs](src/ShopList.cs)、[ShopPage.cs](src/ShopPage.cs) | 筛选后合并店铺、解锁条件、预算与清单翻页 |
| [Chart.cs](src/Chart.cs)、[Folio.cs](src/Folio.cs)、[Terrain.cs](src/Terrain.cs)、[Landmarks.cs](src/Landmarks.cs)、[Ink.cs](src/Ink.cs) | 地图布局、房间轮廓、图标与绘制 |
| [MapLayers.cs](src/MapLayers.cs)、[Kingdom.cs](src/Kingdom.cs)、[LocalPins.cs](src/LocalPins.cs) | 五层地图、图针避让与预览路线 |
| [FieldGuide.cs](src/FieldGuide.cs)、[NotesPage.cs](src/NotesPage.cs)、[BattleNotes.cs](src/BattleNotes.cs) | 地标导航、分区攻略与战斗笔记 |
| [Engraving.cs](src/Engraving.cs)、[engrave.cjs](tools/engrave.cjs) | 原创图标与区域小景的加载和生成 |
| [Journal.cs](src/Journal.cs)、[Pages.cs](src/Pages.cs)、[Controller.cs](src/Controller.cs) | 暂停菜单入口、手札内容、键盘和手柄操作 |
| [SeatHistory.cs](src/SeatHistory.cs)、[Seats.cs](src/Seats.cs)、[Travel.cs](src/Travel.cs)、[RestPage.cs](src/RestPage.cs) | 主动休息记录、长椅排序、传送与设置页 |
| [Encounter.cs](src/Encounter.cs)、[Rematch.cs](src/Rematch.cs)、[Assists.cs](src/Assists.cs) | 首领识别、血条、快速重试与自动拾取 |
| [NailAim.cs](src/NailAim.cs)、[AimChoice.cs](src/AimChoice.cs) | 普通挥击的四向选敌、手动输入优先和收招朝向恢复 |
| [NailReach.cs](src/NailReach.cs)、[NailTempo.cs](src/NailTempo.cs)、[PogoAssist.cs](src/PogoAssist.cs) | 挥击范围、连续攻击间隔和跳跃时的落点检测 |
| [KeepGeo.cs](src/KeepGeo.cs)、[Settings.cs](src/Settings.cs) | 死亡结算与旅途设置 |
| [steamdeck](steamdeck)、[共享安装逻辑](windows/install.go)、[打包脚本](tools/package_deck.py) | Steam 游戏库发现、原生版与 Proton 识别、图形与终端界面、备份和恢复 |
| [src/data](src/data) | 14 张 TSV，按文件名嵌入 DLL。表头顺序和空列需与加载代码对应 |

[寻路测试](tests/routing/Program.cs) 直接编译生产版的 Atlas、FieldGuide、Seats 与 SeatHistory，模拟游戏事件，并用独立的正向搜索核对长椅推荐。测试覆盖静态逻辑。修改菜单、原版存档事件或场景切换后，仍需用隔离副本验证真实的 Unity 行为。

`src/art` 的图已随仓库提供，普通构建无需 Node。要修改线稿，先运行 `npm install --prefix .tools/render --ignore-scripts --no-audit --no-fund @resvg/resvg-js@2.6.2`，修改 `tools/engrave.cjs` 后运行 `node tools/engrave.cjs`。Windows 说明的排版源文件为 `tools/windows_guide.py`，使用 macOS 自带字体和 ReportLab。图针和笔记的资料见[地图来源说明](docs/来源与许可/地图图针与旅人笔记.md)。

### 发布和回退

`make build` 和 `make test` 适合日常修改。构建校验绑定 1.4.1，改动 DLL 后校验失败属于预期行为。发布新版时同步更新 [加载版本](src/Survey.cs)、[安装器中的版本与摘要](installer/manage.py)、[打包清单](tools/package.py)、回退命令和文档。保留上一版的摘要，确保安装器能识别旧版本。

`make package` 从本机忽略目录 `.local/` 取用七份手札旧 DLL 和两份原版加载清单。新克隆可从上方 1.4.1 的 macOS 安装包中取出 `组件/Lantern-*.dll` 和 `本机备份/*.json`，保持目录结构放入 `.local/`。文件会逐项校验。`make windows` 和 `make steamdeck` 均使用 Go 1.22 或更高版本，从 `.local/组件/` 取用 `Lantern-1.4.0.dll` 并执行安装器回归测试。单独运行 `make build` 和 `make test` 不需要这些文件。

macOS 安装或回退前先退出游戏，解压后使用发布目录中的 `.command` 工具。仓库里的 `installer/commands` 仅供打包。游戏程序集、个人存档、旧版二进制和构建缓存均不进入 Git。路网与长椅数据的来源和许可见 [路网说明](docs/来源与许可/房间与通路.txt) 和 [长椅说明](docs/来源与许可/长椅.txt)。

</details>
