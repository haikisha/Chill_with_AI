# Chill with AI

《Chill with You: Lo-Fi Story》的 AI 对话扩展。

插件计划在游戏内提供一个独立聊天窗口，让玩家在专注过程中与 AI 交流，并允许 AI 根据番茄钟状态给出简短建议。模型请求由本地 Bridge 服务处理，API 密钥不会写入游戏插件。

> 项目仍处于早期开发阶段。插件和 Bridge 已通过基础运行验证，尚未提供完整聊天功能。

## Codex 工作状态通道（已完成）

通过 Codex 官方 Hooks 机制，把 Codex（ChatGPT 桌面应用 / CLI）的真实工作状态实时转发到本地 Bridge，供游戏角色行为同步使用——事件驱动、零轮询、App/CLI 双通道。

**使用文档（从安装到钩子信任，面向普通用户）：[docs/USAGE.md](docs/USAGE.md)**
**技术架构与 API：[docs/CODEX_STATUS.md](docs/CODEX_STATUS.md)**

快速起步：

```powershell
# 1. 把 ChillAI 文件夹复制到游戏目录
copy ChillAI "<游戏目录>\BepInEx\plugins\"
# 2. Codex 设置里打开 Hooks 开关 + 首次运行批准钩子信任
# 3. 启动游戏（Bridge 会被插件静默自动启动，无需手动开 PowerShell）
```

## 运行要求

- Windows 10/11 x64
- 《Chill with You: Lo-Fi Story》
- BepInEx 5
- 项目发布包

普通用户不需要安装 Unity Editor 或 .NET SDK。

## 安装

1. 下载 Releases 页面中的最新发布包。
2. 解压发布包。
3. 将 `ChillAI` 文件夹复制到游戏目录下的 `BepInEx\plugins`。
4. 启动 `ChillAI.Bridge.exe`。
5. 启动游戏。

安装后的目录结构：

```text
游戏目录
└─ BepInEx
   └─ plugins
      └─ ChillAI
         ├─ ChillAI.Plugin.dll
         └─ Bridge
            └─ ChillAI.Bridge.exe
```

插件成功加载后，`BepInEx\LogOutput.log` 中会出现：

```text
Chill AI loaded
```

当前开发版本尚未发布可直接使用的安装包。

## 卸载

关闭游戏和 Bridge，然后删除：

```text
BepInEx\plugins\ChillAI
```

## 从源码构建

开发者需要安装 .NET 8 SDK，并确保游戏已安装 BepInEx 5：

```powershell
dotnet build .\src\ChillAI.Plugin\ChillAI.Plugin.csproj -c Release -p:GameDir="<游戏目录>"
dotnet build .\src\ChillAI.Bridge\ChillAI.Bridge.csproj -c Release
```

构建并安装插件：

```powershell
.\scripts\deploy.ps1 -GameDir "<游戏目录>"
```

更完整的说明见 [安装文档](docs/INSTALL.md)。

## 开发进度

- [x] BepInEx 插件入口
- [x] Bridge 基础服务
- [x] 插件编译、部署与加载验证
- [x] Bridge 健康检查
- [x] Codex 工作状态通道（Hooks → Bridge → /codex/status，App/CLI 双通道）
- [ ] 游戏内聊天窗口
- [ ] 插件与 Bridge 通信
- [ ] AI Provider
- [ ] 游戏插件消费 /codex/status 驱动角色行为
- [ ] 发布打包
