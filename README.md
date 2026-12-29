森林疗愈 VR Demo

基于 Unity 2022.3 LTS、URP 与 XR Interaction Toolkit 制作的低多边形森林疗愈 VR 体验。玩家在森林中依次探访 5 处疗愈点，沿途可拾取花朵、向湖中投掷石头、观赏游鱼与飞鸟；既支持 PCVR 头显，也内置了无需头显的电脑端 VR 手柄模拟，方便直接预览与调试。

## 核心功能

- **五处疗愈点流程**：靠近疗愈点触发空间音效、柔和光环与萤火粒子，逐字显示治愈短句；漂浮光点自动引导前往下一个点，全部走完后弹出收尾文案。
- **电脑端 VR 手柄模拟**：点击 Play 后自动装配 rig，接管主相机并生成左右手柄与红色交互射线；真实 VR 头显激活时自动让位给 XRI 流程，不改动原场景。
- **可交互自然元素**：花朵拾取反馈、抓起并投掷石头、石头入水涟漪与水声、流动水面着色器、游动锦鲤、盘旋与停栖的低模飞鸟、边界警示牌。
- **声音系统**：`GameAudioManager` 统一管理总音量 / 主题曲 / 环境音 / 交互音效四组音量（PlayerPrefs 持久化）；内置三首国风主题曲循环播放，可在暂停界面随时切换；疗愈点、拾花、完成体验、抛石、落水等交互均配有音效，森林环境风声常驻。
- **天空与云**：主场景接入 SimpleSky 天空穹顶与多朵低模云，替换默认天空盒。
- **体验流程 UI**：黑场淡入 → 开场引导卡片（按 `P` / `Enter` 或点击「开始漫步」开始）→ 暂停设置面板（4 条音量滑条 + 3 首主题曲切换 + 继续漫步 / 退出体验）。
- **中文字体**：使用静态烘焙的 TMP 字体资源 `Assets/_Project/Fonts/SimHei SDF Atlas.asset`（黑体，548 个常用字符，2048×2048 SDF 图集随资源一起保存），避免动态字体图集丢失导致的缺字与错位。
- **可重复执行的编辑器装配工具**：通过顶部菜单一键生成或重建疗愈点、引导 UI、飞鸟、游鱼、流水与路边标识。

## 运行环境

| 项目 | 版本 |
| --- | --- |
| Unity Editor | 2022.3.62f3c1（LTS） |
| 渲染管线 | Universal Render Pipeline 14.0.12（URP） |
| XR | XR Interaction Toolkit 3.1.2、XR Management 4.5.4、OpenXR 1.12.0 |
| 输入 | Input System 1.14.0 |
| 其他 | TextMesh Pro 3.0.7、Timeline 1.7.7、Burst 1.8.9 |

## 快速开始

1. 克隆仓库，或直接下载 ZIP 解压。
2. 用 Unity Hub 打开项目根目录 `VR_2222`（首次打开会自动导入资源并编译，可能需要几分钟）。
3. 打开主场景：**`Assets/Pure Poly/Free Low Poly Nature Pack/Scenes/Demo_01.unity`**。
4. 点击 Play，按 **`P`**（或 `Enter` / 点击「开始漫步」）开始体验。

> **Unity MCP 依赖说明**：`Packages/manifest.json` 通过 OpenUPM 源（`https://package.openupm.com`，作用域 `com.coplaydev`）引入 `com.coplaydev.unity-mcp@10.4.0`，不含任何指向开发机本地磁盘的路径，在其他电脑上打开项目时会由 Unity Package Manager 自动解析。它是用于 AI 辅助开发的编辑器插件，不影响 VR 体验本身；如不需要，可在 `Packages/manifest.json` 中删除该依赖与 `scopedRegistries` 条目。

## 操作说明

### 电脑端（无头显，默认启用）

| 按键 | 功能 |
| --- | --- |
| `W / A / S / D` | 行走（方向键上下也可前后移动） |
| 鼠标移动 | 转动视角（点击画面锁定鼠标） |
| `Left Shift` | 加速跑 |
| `Space` | 跳跃；飞行模式下上升 |
| `F` | 切换飞行模式；`Q / E` 下降 / 上升 |
| `鼠标左键` | 左手红色射线：抓取/投掷石头、拾取花朵、触发交互 |
| `鼠标右键` | 右手红色射线：同上 |
| `Enter` | 开场引导界面开始体验（也可按 `P` 或点击「开始漫步」） |
| `P` | 开始体验 / 打开或关闭暂停设置面板（`pauseKey` 可在 Inspector 中修改） |
| `Q` | 暂停面板中退出体验 |

> 暂停键刻意避开了 `Esc`：在 Unity 编辑器中 `Esc` 会直接停止 Play 模式。

### VR 头显（OpenXR）

戴好头显并启动 OpenXR 运行时后进入 Play，使用官方 XRI 手柄射线与射线抓取交互；电脑端模拟 rig 会自动禁用。靠近疗愈点即可触发对应音效与文案。

## 项目结构

```text
Assets/
├─ _Project/              # 本项目核心内容
│  ├─ Fonts/              # 中文字体：simhei.ttf、静态烘焙字体 SimHei SDF Atlas.asset、疗愈短句文本
│  ├─ Scripts/            # 疗愈点、引导光点、短句 UI、体验流程、声音管理、水面/鱼/鸟动画
│  └─ Scripts/Editor/     # Tools/Forest Healing 菜单下的场景装配脚本
├─ PCVRController/        # 电脑端 VR 手柄模拟 rig、可抓取物体、石头生成器
├─ ForestDecor/           # 边界警示牌、停栖小鸟与装饰生成工具
├─ SimpleSky/             # 卡通天空穹顶与云朵（SkyDome、Cloud_01~06）
├─ Free Pack/             # 免费音效包（51 个 OGG，环境/交互音效）
├─ Xiaoyi_Traditional_Music_Pack/  # 国风音乐包（三首主题曲 OGG）
├─ Pure Poly/             # Free Low Poly Nature Pack（场景、模型、地形、贴图）
├─ VRTemplateAssets/      # Unity VR 模板资源与示例脚本
├─ Scenes/                # BasicScene.unity、SampleScene.unity
├─ Samples/               # XRI Starter Assets（含 DemoScene 与设备模拟器）
└─ Settings/              # URP 管线与渲染器配置
```

### Build Settings 中的场景

1. `Assets/Pure Poly/Free Low Poly Nature Pack/Scenes/Demo_01.unity` — 森林疗愈主场景
2. `Assets/Scenes/BasicScene.unity`
3. `Assets/Scenes/SampleScene.unity`
4. `Assets/Samples/XR Interaction Toolkit/3.1.2/Starter Assets/DemoScene.unity`

## 编辑器工具菜单

需要重建或调整场景元素时，可在 Unity 顶部菜单执行（均支持重复执行）：

- `Tools > Forest Healing > Setup Healing Interaction System` — 搭建疗愈点与空间音效
- `Tools > Forest Healing > Enhance Demo Scene` — 补齐光环、花草散布、可拾取花朵、引导光点与湖面涟漪
- `Tools > Forest Healing > Setup Flow UI` / `Style Healing UI` — 开场、暂停与短句 UI
- `Tools > Forest Decor > Apply Flowing Water` / `Apply Water Sink` — 流水与落水效果
- `Tools > Forest Decor > Add Swimming Fish` / `Add Birds` / `Place Two Edge-Road Signs` — 游鱼、飞鸟与边界标识

## 资源致谢

- [Pure Poly — Free Low Poly Nature Pack](https://assetstore.unity.com/)：森林低模场景、植被、地形与部分音频
- [Synty Studios — Simple Sky](https://assetstore.unity.com/)：卡通天空穹顶与云朵
- OGSoundFX — Free Pack：环境与交互音效
- 新春年华音乐包（Xiaoyi）：三首国风主题曲
- Unity Official：XR Interaction Toolkit Starter Assets、VR Template Assets

## Git 说明

- `.gitignore` 已忽略 Unity 自动生成的 `Library/`、`Temp/`、`Logs/`、`UserSettings/`、`.vs/`、`*.csproj`、`*.sln` 等，仅提交源码与项目资源。
- 所有音频均已转换为 OGG Vorbis 格式随仓库一起提交（共约 24 MB，保留原 `.meta` GUID，场景引用不变）；原始 96kHz / 48kHz WAV 不入库，可在本地另行备份。
- 仓库中最大的单个文件是 `Assets/Pure Poly/Free Low Poly Nature Pack/Terrain/Terrain.asset`（约 64.5 MB），低于 GitHub 100 MB 单文件上限；若后续加入更大的地图贴图或模型，建议提前接入 Git LFS。
- 中文字体 `Assets/_Project/Fonts/SimHei SDF Atlas.asset` 为静态烘焙的 TMP 字体（字体 + 材质 + 2048×2048 图集纹理三个子资源），请勿在运行时切回 Dynamic 模式，否则图集不会持久化，会出现缺字或错位。
