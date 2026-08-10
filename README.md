# Chill with AI

为《Chill with You: Lo-Fi Story》提供独立 AI 对话窗口的 BepInEx 插件。

项目由两部分组成：

- `ChillAI.Plugin`：运行在游戏中的 BepInEx 插件，负责 UI、游戏状态和本地通信。
- `ChillAI.Bridge`：运行在本机的 HTTP 服务，负责模型调用、密钥和会话管理。

## 当前阶段

基础工程框架已经建立。当前插件仅包含加载入口，Bridge 仅提供健康检查接口。

## 开发要求

- Windows 10/11 x64
- .NET 8 SDK
- 已安装 BepInEx 5 的游戏
- 不需要 Unity Editor

默认游戏路径：

```text
E:\SteamLibrary\steamapps\common\Chill with You Lo-Fi Story
```

如果游戏安装在其他位置，构建前设置：

```powershell
$env:CHILL_WITH_YOU_DIR = "D:\Games\Chill with You Lo-Fi Story"
```

## 构建

```powershell
dotnet build .\src\ChillAI.Plugin\ChillAI.Plugin.csproj -c Release
dotnet build .\src\ChillAI.Bridge\ChillAI.Bridge.csproj -c Release
```

## 安装

执行部署脚本：

```powershell
.\scripts\deploy.ps1
```

也可以手动复制插件 DLL：

```text
BepInEx\plugins\ChillAI\ChillAI.Plugin.dll
```

启动 Bridge：

```powershell
dotnet run --project .\src\ChillAI.Bridge\ChillAI.Bridge.csproj
```

然后启动游戏。插件加载结果位于：

```text
BepInEx\LogOutput.log
```

卸载时删除 `BepInEx\plugins\ChillAI`，不会修改游戏本体文件。

## 路线

1. 基础仓库与加载入口。
2. 独立 Unity uGUI 窗口。
3. Bridge 通信与错误处理。
4. OpenAI/Ollama Provider。
5. 番茄钟状态读取。
6. 发布打包与运行验证。
