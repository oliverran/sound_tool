## MicReturnTrayWin（Windows 最小 MVP）

一个 Windows 托盘小工具：监听默认麦克风输入的瞬时音量峰值，超过阈值时模拟按下 Enter。

### 功能

- 托盘常驻（无主窗口常驻）
- 启动默认关闭（需手动开启监听）
- 开启/关闭监听
- 灵敏度（阈值 dB）可调：越低越灵敏，越高越不容易触发
- 冷却时间可调：避免连续触发
- 实时电平显示（便于校准阈值）

### 依赖

- .NET 8 SDK（或你也可以改成 net6.0-windows）
- NuGet：NAudio（用于采集麦克风）

### 运行

在本目录执行：

```powershell
dotnet restore
dotnet run
```

### 打包（生成单文件 exe）

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

输出一般在：
`bin\Release\net8.0-windows\win-x64\publish\MicReturnTrayWin.exe`

### 注意

- Windows 不会像 macOS 那样弹“辅助功能权限”，但如果系统“麦克风隐私设置”禁用了桌面应用访问麦克风，采集会失败。
- 触发的是“向系统注入 Enter 键”，会作用于当前前台窗口。
- 如果当前前台窗口是“以管理员身份运行”的程序（例如管理员 PowerShell/管理员软件），普通权限的本工具无法注入按键。此时请切换到普通窗口测试，或以管理员运行本工具。
