## MicReturnBar（最小 MVP）

一个 macOS 菜单栏常驻小工具：监听麦克风输入的瞬时音量峰值，超过阈值时模拟按下 Return（回车）。

### 功能

- 菜单栏常驻（不显示 Dock 图标）
- 开启/关闭监听
- 灵敏度（阈值 dB）可调：越低越灵敏，越高越不容易触发
- 冷却时间可调：避免连续触发
- 实时音量指示条，帮助校准阈值
- 权限引导：麦克风权限、辅助功能（Accessibility）权限

### 在 Xcode 里跑起来（推荐方式）

1. 打开 Xcode → File → New → Project…
2. 选择 **macOS** → **App**
3. 配置：
   - Product Name：MicReturnBar
   - Interface：SwiftUI
   - Language：Swift
4. 创建好工程后，把本目录下 `Sources/` 里的所有 `.swift` 文件拖到你的工程里（勾选 Copy items if needed）。
5. 配置 Info.plist（两种方式任选其一）：
   - 在 Target → Info → Custom macOS Target Properties 添加：
     - `NSMicrophoneUsageDescription`：例如 “用于检测敲击/动作声强以触发回车”
   - 然后在 Target → Build Settings 搜索 `LSUIElement`，设置为 `YES`（或在 Info 里添加 `Application is agent (UIElement)` = YES）
6. 运行（Run）。首次开启监听时系统会弹出麦克风权限请求。
7. 如果提示没有辅助功能权限：打开系统设置 → 隐私与安全性 → 辅助功能，把 MicReturnBar 勾上。

### 目录结构（需要拷贝到工程）

- `Sources/MicReturnBarApp.swift`：App 入口，挂载 AppDelegate
- `Sources/AppDelegate.swift`：菜单栏 Status Item + Popover
- `Sources/ContentView.swift`：弹出面板 UI（开关/滑条/状态）
- `Sources/AppModel.swift`：状态管理（设置、权限状态、触发逻辑）
- `Sources/AudioTriggerEngine.swift`：AVAudioEngine 采样 + 峰值计算 + 防抖触发
- `Sources/KeyInjector.swift`：CGEvent 注入 Return
- `Sources/Permissions.swift`：麦克风/辅助功能权限检测与引导

### 触发逻辑说明（便于你理解/后续改）

- 每次从麦克风取一段 buffer，计算峰值 `peak`（0~1）
- 转为分贝：`db = 20 * log10(peak)`
- 当 `db > thresholdDb` 且距离上次触发超过 `cooldownMs` 时触发一次回车

