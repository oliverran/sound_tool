# Mic Return Tools

两个小工具：

- `MicReturnTrayWin/`：Windows 托盘常驻版，麦克风阈值触发 Enter
- `MicReturnBar/`：macOS 菜单栏常驻版（参考实现），麦克风阈值触发 Return

## Windows（MicReturnTrayWin）

进入目录运行：

```powershell
dotnet restore
dotnet run
```

打包：

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

更多说明见：`MicReturnTrayWin/README.md`

## macOS（MicReturnBar）

macOS 版本需要在 Mac + Xcode 构建，按 `MicReturnBar/README.md` 的步骤新建 SwiftUI macOS App 并拷贝 `Sources/` 文件即可运行。

