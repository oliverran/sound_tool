## 打包成 macOS 安装包（.app / .zip / .dmg）

说明：我这里无法在当前环境直接编译出可执行的 `.app`（需要在 macOS + Xcode 上构建），但可以把“如何从工程打包出可分发的软件包”的流程与脚本给你。你在 Mac 上按下面步骤跑一遍，就能得到安装包。

本工具有两类分发方式：

- **本地自用（不签名）**：打出 `.app` 或 `.zip`，在自己的 Mac 上使用即可（可能会遇到 Gatekeeper 提示）。
- **发给别人（签名 + 公证）**：Developer ID 签名 + Notarization，别人双击安装更顺畅。

---

## 方式 A：Xcode 图形界面打包（最简单）

### A1. 先配置 Xcode 自动签名（你选择的方式）

1. Xcode → Settings… → Accounts：登录你的 Apple Developer 账号
2. 选中 Target（MicReturnBar）→ Signing & Capabilities：
   - 勾选 Automatically manage signing
   - Team 选择你的团队（需要 Apple Developer 会员才能做 Developer ID 分发）
   - 勾选 Hardened Runtime（用于公证，通常是必需的）

1. 在 Mac 上用 Xcode 打开你的 `MicReturnBar` 工程。
2. Scheme 选择 `MicReturnBar`，Build Configuration 选 `Release`。
3. Product → Archive。
4. 在 Organizer 里选择刚生成的 Archive：
   - 自用：Distribute App → Copy App（会导出 `.app`）
   - 分发：Distribute App → Developer ID → Export
     - 建议勾选 Upload（Notarization），等待公证完成
     - 导出完成后通常会自动 stapling；如未自动，可用命令行手动 stapling（见下方）

然后你可以：
- 把 `.app` 直接压缩成 `.zip` 发给别人
- 或制作 `.dmg`（见下方方式 C）

### A2. （可选）手动 stapling（当你发现导出的包未 stapled）

对 `.app`：

```bash
xcrun stapler staple /path/to/MicReturnBar.app
```

对 `.dmg`：

```bash
xcrun stapler staple /path/to/MicReturnBar.dmg
```

---

## 方式 B：命令行打包（可重复、适合自动化）

前提：
- 你的工程里存在可用的 Scheme（例如 `MicReturnBar`）
- 已安装 Xcode Command Line Tools（`xcode-select --install`）

在工程根目录执行（把路径改成你的 `.xcodeproj` 所在目录）：

```bash
chmod +x Packaging/build_app.sh
./Packaging/build_app.sh /path/to/MicReturnBar.xcodeproj MicReturnBar
```

输出目录默认：
- `./build/App/MicReturnBar.app`
- `./build/Archive/MicReturnBar.xcarchive`

如果你要签名导出，需要先按脚本提示填写 `Packaging/ExportOptions.plist` 里的 TeamID 等。

---

## 方式 C：把 .app 封装成 .dmg（双击安装体验更像“软件包”）

先确保你已经有 `MicReturnBar.app`（来自方式 A 或 B），然后：

```bash
chmod +x Packaging/make_dmg.sh
./Packaging/make_dmg.sh ./build/App/MicReturnBar.app
```

输出：
- `./build/Dist/MicReturnBar.dmg`

---

## 必须的权限点（运行时由系统弹窗/设置）

- 麦克风：需要 `NSMicrophoneUsageDescription`
- 辅助功能：需要用户在 系统设置 → 隐私与安全性 → 辅助功能 勾选你的 App（用于注入回车）

---

## 签名 & 公证（发给别人更顺）

如果你要“别人下载后不折腾就能打开”，建议走：

1. 用 Developer ID Application 证书签名（Xcode Distribute 或 `codesign`）
2. notarization（`xcrun notarytool submit ... --wait`）
3. stapling（`xcrun stapler staple ...`）

这部分跟你的 Apple Developer 账号/证书强相关，最省心的是用 Xcode Organizer 的 Distribute 流程。
