# Toeha-NoMosaic

> 18+ / NSFW。本项目仅包含 BepInEx 插件源代码，**不含任何游戏文件、素材或反编译产物**，使用前请自备正版游戏。

《淫穴調伏トエハ ～退魔巫女3Dおさわりシミュレーション～》（I'm moralist，DLsite 独占）的运行时去码插件（BepInEx 5 / Unity Mono）。

- 只在内存里拦截游戏的马赛克开关、关闭马赛克网格渲染器，**不修改任何游戏文件**，删除 DLL 即完全还原
- 不涉及破解、不绕过任何 DRM
- 适配 Unity 2022.3.62f2（Mono）+ BepInEx 5.4.23.6 x64，游戏版本 **v1.2.1**

---

## 原理

Toeha 的马赛克不是烘焙在贴图或视频里的，而是两个独立的网格对象：

| 对象 | 说明 |
|---|---|
| `mesh011_Toeha_MosaicAnus` | 后庭马赛克网格 |
| `mesh012_Toeha_MosaicVagina` | 前庭马赛克网格 |

运行时由 `HeroineClothingController.SetActiveMosaic(bool)` 统一开关（`ActivateVaginaMosaic` 等也转调它），开关对象存在该类的私有字段 `mosaic` 里。

插件做了三重保险：

1. **Harmony 前缀拦截** `HeroineClothingController.SetActiveMosaic`：永远不执行原方法（返回 `false`），并直接关掉 `mosaic` 字段指向物体下所有 `Renderer`
2. **按名称扫描**：`Resources.FindObjectsOfTypeAll<Renderer>()` 里名字或 `sharedMesh.name` 含 `Mosaic` 的渲染器全部记录并关闭（`mesh011_Toeha_MosaicAnus`、`mesh012_Toeha_MosaicVagina`）
3. **每帧复关**：`Update()` 里持续把记录中的渲染器 `enabled = false`；列表为空时最多每 2 秒重扫一次，切场景时也会重扫

不需要任何无码素材，也不改游戏资源文件。

---

## 环境要求

- 游戏：淫穴調伏トエハ ～退魔巫女3Dおさわりシミュレーション～ **v1.2.1**（Unity 2022.3.62f2，Mono x64）
- [BepInEx 5.4.23.6 x64](https://github.com/BepInEx/BepInEx)（BepInEx 5 稳定版即可）
- 编译：Windows 自带的 .NET Framework 4.x `csc.exe`（无需额外安装 SDK）

## 安装

1. 下载 BepInEx 5 x64，解压到游戏根目录（`winhttp.dll`、`doorstop_config.ini`、`BepInEx\` 与 `toeha.exe` 同级）
2. 先启动一次游戏再退出，确认 `BepInEx\LogOutput.log` 正常生成
3. 把 `ToehaMosaicOff.dll` 放进 `BepInEx\plugins\`
4. 启动游戏

## 编译

```powershell
git clone https://github.com/scrimpsherlaher644-boop/Toeha-NoMosaic.git
cd Toeha-NoMosaic
.\build.ps1 -GameDir "D:\Games\Toeha 1.2.1\Game"
```

`build.ps1` 会用 Windows 自带的 csc 编译 `src\Plugin.cs`，引用 `$(GameDir)\toeha_Data\Managed` 与 `$(GameDir)\BepInEx\core` 里的程序集（只读引用，不会复制进仓库或产物），并把编译好的 DLL 复制到 `BepInEx\plugins\`。

## 验证是否生效

启动游戏，看 `BepInEx\LogOutput.log`：

```
[Info   :   BepInEx] Loading [Toeha Mosaic Off 1.1.0]
[Info   :Toeha Mosaic Off] [MosaicOff] 已挂钩 HeroineClothingController.SetActiveMosaic
[Info   :Toeha Mosaic Off] [MosaicOff] 初始化完成
```

进入有女主角的场景后应出现：

```
[Info   :Toeha Mosaic Off] [MosaicOff] 命中: mesh011_Toeha_MosaicAnus
[Info   :Toeha Mosaic Off] [MosaicOff] 命中: mesh012_Toeha_MosaicVagina
[Info   :Toeha Mosaic Off] [MosaicOff] 拦截 SetActiveMosaic(true) 第 1 次
[Info   :Toeha Mosaic Off] [MosaicOff] 扫描：马赛克渲染器 2 个
```

- `已挂钩 HeroineClothingController.SetActiveMosaic` → 反射挂钩成功
- `命中: mesh011_Toeha_MosaicAnus` / `mesh012_Toeha_MosaicVagina` → 两个马赛克网格都找到了
- 标题画面扫描为 `0 个` 是正常的（标题画面不加载女主角）

## 排错

| 现象 | 原因 | 处理 |
|---|---|---|
| 日志没有 `Loading [Toeha Mosaic Off ...]` | BepInEx 没装好，或 DLL 不在 `BepInEx\plugins\` | 确认 `winhttp.dll`、`doorstop_config.ini`、`BepInEx\` 与 `toeha.exe` 同级 |
| 有 `找不到 HeroineClothingController` | 游戏版本不匹配（类名被改） | 本项目只适配 v1.2.1 |
| 标题画面一直是 `0 个` | 正常，标题画面不加载女主角 | 进游戏场景后再看日志 |
| 进场景还是看到马赛克 | 游戏更新改了对象名，或走了未覆盖的路径 | 把日志贴到 Issue |
| 想恢复原样 | — | 删除 `BepInEx\plugins\ToehaMosaicOff.dll` 即可 |

## 卸载

删除 `BepInEx\plugins\ToehaMosaicOff.dll`。游戏文件与存档均不受影响。

## 免责声明

- 本项目仅供个人学习与本地使用，请勿用于传播修改后的游戏内容。
- 不提供、不包含、不链接任何游戏本体或素材。请通过正规渠道（DLsite）购买。
- 使用者需自行承担所在地区法律法规带来的风险。

## License

MIT，见 [LICENSE](LICENSE)。

---

## 日本語

『淫穴調伏トエハ ～退魔巫女3Dおさわりシミュレーション～』v1.2.1 向けの BepInEx 5 プラグインです。

ゲーム本体・素材・逆コンパイル成果物は一切含みません。正規版をご用意ください。

`HeroineClothingController.SetActiveMosaic(bool)` を Harmony でブロックし、`mosaic` フィールド配下の Renderer と、名前やメッシュ名に `Mosaic` を含む Renderer（`mesh011_Toeha_MosaicAnus` / `mesh012_Toeha_MosaicVagina`）を無効化します。ゲームファイルは一切変更しません。`BepInEx\plugins\ToehaMosaicOff.dll` を削除すれば元に戻ります。

## English

A BepInEx 5 plugin that removes the runtime mosaic in *Toeha* v1.2.1 without touching any game files.

It Harmony-patches `HeroineClothingController.SetActiveMosaic(bool)` so the original method never runs, disables every `Renderer` under the controller's private `mosaic` field, and also disables any `Renderer` whose name or shared mesh name contains `Mosaic` (`mesh011_Toeha_MosaicAnus`, `mesh012_Toeha_MosaicVagina`). Delete `BepInEx\plugins\ToehaMosaicOff.dll` to uninstall.