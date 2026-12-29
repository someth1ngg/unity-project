# VR_2222 · 森林疗愈 VR Demo

基于 Unity 2022.3 LTS、URP 与 XR Interaction Toolkit 制作的低多边形森林疗愈 VR 体验。玩家在森林中依次探访 5 处疗愈点，沿途可拾取花朵、向湖中投掷石头、观赏游鱼与飞鸟；既支持 PCVR 头显，也内置了无需头显的电脑端 VR 手柄模拟，方便直接预览与调试。

## 核心功能

- **五处疗愈点流程**：靠近疗愈点触发空间音效、柔和光环与萤火粒子，逐字显示治愈短句；漂浮光点自动引导前往下一个点，全部走完后弹出收尾文案。
- **电脑端 VR 手柄模拟**：点击 Play 后自动装配 rig，接管主相机并生成左右手柄与红色交互射线；真实 VR 头显激活时自动让位给 XRI 流程，不改动原场景。
- **可交互自然元素**：花朵拾取反馈、抓起并投掷石头、石头入水涟漪与水声、流动水面着色器、游动锦鲤、盘旋与停栖的低模飞鸟、边界警示牌。
- **体验流程 UI**：黑场淡入 → 开场引导（Enter / 鼠标左键开始）→ ESC 暂停 / 继续 / 退出。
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
4. 点击 Play，按 **Enter**（或点击鼠标左键）开始体验。

> **本机路径依赖说明**：`Packages/manifest.json` 中有一条本地包依赖
> `"com.coplaydev.unity-mcp": "file:D:/unity/packages/com.coplaydev.unity-mcp"`。
> 这是开发机用于 Unity MCP 的本地包；在其他电脑上如果报找不到该包，删除这一行即可，不影响 VR 体验本身。

## 操作说明

### 电脑端（无头显，默认启用）

| 按键 | 功能 |
| --- | --- |
| `W / A / S / D` | 行走（方向键上下也可前后移动） |
| 鼠标移动 | 转动视角（点击画面锁定鼠标，`Esc` 释放） |
| `Left Shift` | 加速跑 |
| `Space` | 跳跃；飞行模式下上升 |
| `F` | 切换飞行模式；`Q / E` 下降 / 上升 |
| `鼠标左键` | 左手红色射线：抓取/投掷石头、拾取花朵、触发交互 |
| `鼠标右键` | 右手红色射线：同上 |
| `Enter` | 开场引导界面开始体验 |
| `Esc` | 释放鼠标 / 暂停与退出菜单 |

### VR 头显（OpenXR）

戴好头显并启动 OpenXR 运行时后进入 Play，使用官方 XRI 手柄射线与射线抓取交互；电脑端模拟 rig 会自动禁用。靠近疗愈点即可触发对应音效与文案。

## 项目结构

```text
Assets/
├─ _Project/              # 本项目核心内容
│  ├─ Scripts/            # 疗愈点、引导光点、短句 UI、体验流程、水面/鱼/鸟动画
│  └─ Scripts/Editor/     # Tools/Forest Healing 菜单下的场景装配脚本
├─ PCVRController/        # 电脑端 VR 手柄模拟 rig、可抓取物体、石头生成器
├─ ForestDecor/           # 边界警示牌、停栖小鸟与装饰生成工具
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
- Unity Official：XR Interaction Toolkit Starter Assets、VR Template Assets

## Git 说明

- `.gitignore` 已忽略 Unity 自动生成的 `Library/`、`Temp/`、`Logs/`、`UserSettings/`、`.vs/`、`*.csproj`、`*.sln` 等，仅提交源码与项目资源。
- `Assets/Pure Poly/Free Low Poly Nature Pack/Terrain/Terrain.asset` 约 64.5 MB，低于 GitHub 100 MB 单文件硬限制但超过推荐的 50 MB；如需进一步精简仓库历史，可考虑使用 Git LFS 管理该文件。
