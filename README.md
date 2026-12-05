# Clean Display | 深空当铺陈列规划

Clean Display 是《深空当铺》（Probably Stolen）的 C# Mod。它在游戏原有的「顾客群体」窗口里加入陈列规划：开门前勾选你想吸引的具体买家，Mod 会根据当前展示柜和后舱库存，建议哪些物品该摆上或取下。**它只给建议，不会替你搬货，也不保证某个买家一定出现。**

> **English:** Clean Display is a native C# mod for *Probably Stolen*. Select your target shoppers in the game's existing customer panel and get actionable display suggestions based on your inventory and available space. It never moves items for you.

## 怎么用

1. 开门前，打开展示柜旁的「顾客群体」窗口。
2. 在「想让谁来购物？」中勾选一个或多个买家，再点「查看建议」。
3. 按提示手动调整陈列。更换库存或贴好标签后，再计算一次。

- 买家可以多选：普通商品买家按购物类别折叠，奢侈品买家和枪械订购者也在列表里。
- 建议会考虑留用物品、剩余格位及新增物品的形状和方向。招客效果相同时，优先少占格，再减少搬动。
- 规划会检查仍带赃物标记的物品以及受限枪械的有效许可；如检测到标签机，可提示手动给水贴上纯水标签，再重新计算。
- 自有提示支持简体中文和英语，其他语言回退到英语。商品类别和买家名称使用游戏词条。

招客规则、概率估算和共享名额见 [原版展示柜招客机制](./原版展示柜招客机制.md)。摆放搜索有上限，不保证找出所有可行摆法。

## Windows 构建与安装

当前清单版本为 **0.4.0**。规划规则对照 Steam Build `26525552`；游戏更新后可能需要适配。此项目使用游戏原生 Mod 加载器，不需要 BepInEx，也不附带游戏 DLL。

1. 安装 .NET 8 SDK。从 Steam 库打开游戏的「管理 → 浏览本地文件」，找到含 `Probably Stolen.exe` 的目录。
2. 在仓库根目录打开 PowerShell，将下方路径换成你的游戏目录后构建：

```powershell
$gameDir = 'D:\SteamLibrary\steamapps\common\Probably Stolen'
dotnet build .\CleanDisplay.csproj -c Release "-p:GameDir=$gameDir"
```

3. 把 `bin\Release\netstandard2.1` 中的 `CleanDisplay.dll` 和 `manifest.xml` 复制到游戏目录下的 `Mods\CleanDisplay`。
4. 在游戏主菜单的「改装件」里启用 Clean Display，再重启游戏。卸载时，停用后移除 `Mods\CleanDisplay` 即可。

仓库源码和 Steam 创意工坊分别发布，版本不一定同步。游戏内按钮、焦点与绘制仍需在目标版本实测。

## 开发与测试

可运行不依赖游戏程序集的规划器测试：

```powershell
dotnet run --project .\PlannerChecks\PlannerChecks.csproj -c Release
```

开发时可用 `Publish-Dev.ps1` 热更新。首次退出游戏后执行 `./Publish-Dev.ps1 -Install -GameDir $gameDir`；改动规划器后，游戏运行时执行 `./Publish-Dev.ps1 -GameDir $gameDir`。热重载会清除当前勾选和折叠状态；加载器、清单或游戏依赖变更仍需重装并重启。恢复普通版时，请用正常 Release 构建覆盖开发版，移除游戏根目录的 `CleanDisplayDev.txt`。

遇到问题时，可在 GitHub Issues 附上游戏 Build、Mod 版本和复现步骤。原生接口参考：[Probably Stolen Modding](https://github.com/dragonpan2/probably-stolen-modding)。
