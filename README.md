# Clean Display | 深空当铺陈列规划

Clean Display 是《深空当铺》（Probably Stolen）的 C# Mod。它在原版「顾客群体」窗口里加入陈列规划。勾选想吸引的买家后，可以预览建议或自动调整展柜。实际来访仍取决于原版的名额与概率。

> **English** — Clean Display is a native C# mod for *Probably Stolen*. Select target shoppers in the game's customer panel to preview a display plan, stock the case automatically, or return display items to rear storage.

## 怎么用

1. 开门前，打开展示柜旁的「顾客群体」窗口。
2. 在「想让谁来购物？」中勾选一个或多个买家。「查看建议」会预览方案和上次搬运记录。
3. 点「自动上架」，按当前库存从后舱仓库、台面和可取用容器搬入展品，需要让位的物品会退回后舱仓库。更换库存或贴好标签后，可以重新计算。
4. 点「清空展柜」，把可搬动的自有展品退回后舱仓库。固定物品留在原位。搬运按整件或整叠执行，若空间不足或游戏拒绝搬运，模组会停止并尝试恢复已移动的物品。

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

遇到问题时，可在 GitHub Issues 附上游戏 Build、Mod 版本和复现步骤。原生接口参考：[Probably Stolen Modding](https://github.com/dragonpan2/probably-stolen-modding)。
