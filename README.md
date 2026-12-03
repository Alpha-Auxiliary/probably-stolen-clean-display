# Clean Display 0.2.0 · 展示柜陈列规划

开门前，从展示柜左侧打开顾客群体。展示商品吸引的买家和预期的普通顾客下面是陈列规划。买家阵营与商品类别均可多选，留空表示不限。点“查看建议”读取展示柜和后仓的当前库存。结果会列出这套摆法还没有覆盖的选择。同名且同来源的货物按数量汇总。移动或贴标后请重新计算。灯牌占用的普通客位不在本次规划内。

依据本机 Steam Build 26525552。地区按客户工厂的 clientFaction 映射，烟酒类对应 SUBSTANCE，基础水客均属下层，中层区护士按实际阵营归下层。空间搜索保留柜内留用物品的位置，按原生旋转、翻转及形状检查新增物品，核对相互占位。每次装箱搜索都有上限，不能保证找全所有摆法。搜索最多五次增删、每层保留十二个候选、最多评估一千八百个新状态。招客效果相同时优先少占格，再减少搬动。

在项目目录运行 `dotnet run --project PlannerChecks -c Release` 可执行独立测试。Release 生成的 Mod 程序集与清单位于 bin/Release/netstandard2.1。游戏内按钮、焦点和描画尚未运行验证。

## 早期加载骨架的构建与安装记录

# 深空当铺 · Clean Display

这是原生 C# Mod 起步项目。现在只用游戏的 IMod 和 ModLog 验证加载；不改界面、存档或游戏原文件，不联网。项目可与游戏装在不同磁盘。

## 在 Windows 上构建

1. 解压后保留顶层 ProbablyStolen-CleanDisplay 目录，例如 D:\ProbablyStolen-CleanDisplay。
2. 安装 .NET SDK。在 Steam 库中右键《深空当铺》→ 管理 → 浏览本地文件，复制含 Probably Stolen.exe 的目录路径。
3. 打开 PowerShell，把下面示例中的游戏路径换成实际路径，再运行：

    cd 'D:\ProbablyStolen-CleanDisplay'
    $gameDir = 'D:\SteamLibrary\steamapps\common\Probably Stolen'
    dotnet build .\CleanDisplay.csproj -c Release "-p:GameDir=$gameDir"

输出目录：bin\Release\netstandard2.1。只有 CleanDisplay.dll 和 manifest.xml 需要安装。

## 在游戏里验证

1. 在游戏目录的 Mods 下建 CleanDisplay 文件夹，把上述两个文件复制进去。不要复制游戏 DLL。
2. 在游戏主菜单的改装件中启用 Clean Display，然后重启游戏。
3. 如需查看控制台，在游戏 exe 旁放空的 dev.txt，再次启动游戏并按 F8。看到 “CleanDisplay 0.1.0 loaded” 就说明 Mod 入口加载了。
4. 测完可在游戏中停用并重启；不必删除或覆盖任何原版文件。

下一步：确定要精简的窗口，加载存档后才绑定对应界面。优先使用游戏提供的扩展点，本骨架不依赖 Harmony。

参考：https://github.com/dragonpan2/probably-stolen-modding

## 本地开发和版本管理

每完成并验证一版，单独提交源码和测试。推送远程仓库按用户当次要求执行。

规划器随游戏语言刷新。自有提示提供简体中文和英语，其他语言的提示回退至英语。商品类别和买家名取自游戏词条。每次计算重新读取展示柜和后仓，排除仍带赃物或违禁标记的物品，核对受限枪械的有效许可。招客效果相同时优先腾出格位，再减少搬动。新增摆放为候选，实际摆放仍需在游戏内确认。

水的展示标签参与招客判断。规划器能提示可贴纯水标签的水，贴好后重新计算；未贴标前不推算新议价值和陈列价值。

0.3.1 对照 Build 26525552 的 ShowcaseHelper.CreateClientByStockType、静态买家池和对应工厂：普通陈列的 30 个买家预设实际归上层或下层。StoreClientFactionSetup 另有治安、游客、革命、黑市、教会、卡特尔。中层区护士归下层；奢侈品挑剔买家另走上层特殊路径。标签机另外读取自有后舱工具箱的已解锁槽位，箱中工具不作为待搬商品。
