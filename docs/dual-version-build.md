# 长门双版本构建

两个游戏版本共用 `NagatoSpire2.sln` 和玩法源码。只在原版 API 有差异时使用 `STS2_111` 条件编译。模组版本只改 `mod_manifest.json`，构建时会校验引导 DLL 和两份实现的程序集版本。

## 构建与安装

在 Rider 中打开根目录的 `NagatoSpire2.sln`，项目入口为 `NagatoSpire2.csproj`。使用 .NET 9 SDK、Godot 4.5.1 Mono 及 Windows 导出模板。在项目根目录执行下面的命令可以只生成发布包。

```powershell
dotnet build NagatoSpire2.csproj -c Release -p:DeployBundle=false
```

默认构建会把整包安装至游戏的 `mods/NagatoSpire2`。安装时迁移旧清单 `NagatoSpire2.json`，保留工坊上传配置。游戏运行时跳过安装。使用 `-p:BuildBundle=false` 可单独编译 0.115，使用 `-p:NagatoStableBuild=true` 可单独编译 0.111。

| 游戏 | 引用目录参数 | RitsuLib 编译依赖 | 游戏加载的实现 |
| --- | --- | --- | --- |
| 0.111.x | `StableSts2DataDir` | 0.6.10 | `NagatoSpire2.111.dll` |
| 0.115.x | `Sts2DataDir` | 0.6.18 | `NagatoSpire2.Impl.dll` |

若未自动找到引用，分别用 `-p:StableSts2DataDir=...` 和 `-p:Sts2DataDir=...` 指定包含相应版本 `sts2.dll` 的目录。项目可以读取本机游戏、`temp/references/g0.111.0` 和 `temp/references/g0.115.0`。同级塔什干与雅努斯的对应引用缓存也可用于首次构建。编译依赖与游戏内前置分开管理。游戏内使用含对应兼容模块的 RitsuLib，已验证工坊版 0.6.28。

## 发布目录

将 `temp/bundle/Release/NagatoSpire2/content` 中的六个文件一起发布。上一级的 `workshop.json` 供上传工具使用。构建不会上传工坊。`.godot/mono/temp/bin/Debug/NagatoSpire2.dll` 仅供 Godot 编辑器加载，与发布目录中同名的引导 DLL 分开构建。

- `NagatoSpire2.dll` 是唯一的游戏初始化入口。0.111 通过它加载旧版实现并登记到原版模组的程序集列表，0.115 使用游戏已加载的 `extra_dlls`。
- `NagatoSpire2.pck` 存放共用资源。`NagatoSpire2.115.pck` 通过 `extra_pcks` 提供恐惧模式的两份支配脚本条目和四语文本。新增 0.115 独有资源时，同时更新 `tools/Finalize-ModPack.ps1` 的分包规则。
- 联机双方需使用相同游戏版本和模组版本。0.111 的地图存档、选择同步、生命商店结算及首领伤害钩子均使用该版本接口。易伤的首次衰减时点沿用各自游戏版本的规则。
