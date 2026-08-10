# 安装说明

## 用户安装

1. 确认游戏目录内已经存在 `BepInEx`。
2. 将发布包中的 `ChillAI` 文件夹复制到 `BepInEx\plugins`。
3. 启动 `ChillAI.Bridge.exe`。
4. 启动游戏。
5. 检查 `BepInEx\LogOutput.log` 是否包含 `Chill AI loaded`。

正确结构：

```text
Chill with You Lo-Fi Story
└─ BepInEx
   └─ plugins
      └─ ChillAI
         ├─ ChillAI.Plugin.dll
         └─ Bridge
            └─ ChillAI.Bridge.exe
```

## 开发部署

开发环境安装 .NET 8 SDK 后运行：

```powershell
.\scripts\deploy.ps1
```

如游戏不在默认路径：

```powershell
.\scripts\deploy.ps1 -GameDir "D:\SteamLibrary\steamapps\common\Chill with You Lo-Fi Story"
```

## 卸载

关闭游戏和 Bridge，然后删除：

```text
BepInEx\plugins\ChillAI
```

插件不覆盖游戏程序集，也不修改存档。
