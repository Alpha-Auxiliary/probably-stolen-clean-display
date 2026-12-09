# Clean Display | 深空当铺陈列规划

Clean Display 是《深空当铺》（Probably Stolen）的原生 C# Mod。它在「顾客群体」窗口里加入陈列规划，可以按目标买家预览摆放建议、自动上架或清空展柜。展柜里的赃物和违禁品会沿物品图标描边提醒玩家。

> **English** — Clean Display is a native C# mod for *Probably Stolen*. Select shoppers to preview stock changes, estimated visit chances, and reasons a plan misses specific buyers. Stock or empty the showcase from the same panel. Stolen items have yellow outlines, and contraband has red outlines.

## 怎么用

1. 开门前，打开展示柜旁的「顾客群体」窗口。
2. 在「想让谁来购物？」中勾选买家，也可以在顶部的「已选买家」里逐个取消。点「查看建议」可预览上架数、退回数和剩余格位。下方会逐位列出来访概率估算或未覆盖原因，并标明共用的买家名额。展开「搬运清单」可查看物品和来源。
3. 点「自动上架」，按当前库存从后舱仓库、台面和可取用容器搬入展品，需要让位的物品会退回后舱。更换库存或贴好标签后，可以重新计算。
4. 点「清空展柜」，把可搬动的自有展品退回后舱。固定物品留在原位。搬运按整件或整叠执行，若空间不足或游戏拒绝搬运，模组会停止并尝试恢复已移动的物品。

- 买家可以多选：普通商品买家按购物类别折叠，奢侈品买家和枪械订购者也在列表里。
- 建议会考虑留用物品、剩余格位及新增物品的形状和方向。招客效果相同时，优先少占格，再减少搬动。
- 赃物沿图标显示黄色细描边，违禁品显示红色细描边。两种标记同时存在时使用红色。物品被移出展柜或相关标记解除后，提醒会随之更新。
- 规划会检查受限枪械的有效许可，并在条件满足时提示用标签机给水贴上纯水标签。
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
