# Dust Road · 末世公路

**一辆货车，200 升燃油，1000 元。你愿意为公路尽头的一声求救，绕多远的路？**

Dust Road 是一款用 Unity 和 Blender 制作的 3D 开放世界公路生存游戏，目前处于原型开发阶段。你从西镇出发，沿途搜索废楼、运送物资、护送幸存者。货车是你的移动营地，也是你在荒野里最需要照顾的装备。

![西镇与货车实机画面](Docs/RoadSurface.jpg)

## 玩家 · 下载 Windows 试玩版

[下载 DustRoad-Windows.zip](https://github.com/Biqudaso/DustRoad/releases/latest/download/DustRoad-Windows.zip)（Windows 64 位）。右键压缩包，选择 **全部解压**，打开解压后的文件夹，双击 **DustRoad.exe**。请将同目录的数据文件夹和 DLL 一起保留。

## 开发者 · 获取源码

[下载工程源码 ZIP](https://github.com/Biqudaso/DustRoad/archive/refs/heads/main.zip)，或使用 Git 克隆仓库。用 Unity Hub 添加解压后的工程目录，详细步骤见下方开发者运行说明。

## 第一趟旅程

1. 从西镇沿公路向东开，留意北侧的 **HOTEL / 02**。停车后跟着黄色箭头上二楼，按 **F** 搜查药柜。听到脚步声时，先看清楼梯口。
2. 继续向东，路南侧还有 **PLAZA / 02**。把搜到的物资装进车厢，带回镇上出售。坏引擎也可以留着，自己的车趴窝时能派上用场。
3. 收到求救信号后按 **M** 查看位置。停在求救者附近，清除威胁，空手靠近按 **E**。把人安全送回西镇安置点，可以获得现金、善意和绷带。

![沿途废楼与室内探索](Docs/Wings.png)

## 车上的选择

- **补给**　到加油站拿起油枪，走到车边加油。有些油泵已经空了。
- **改装**　回镇购买武器、升级车防，叠加安装自动武器。机枪消耗弹药，喷火器会烧掉你回程要用的燃油。
- **战斗**　可以从驾驶室窗口射击，也可以打开车厢后门掩护同伴。关门前记得收枪，车门会挡住射线。

![驾驶视角与乘客](Docs/Riding.png)

## 开发者运行说明

仓库提供工程源码和美术资源。请使用 **Unity 6000.7.1f1**，当前构建目标为 Windows x64。

1. 克隆仓库或下载并解压 ZIP。在 Unity Hub 中添加包含 Assets、Packages 和 ProjectSettings 的根目录。
2. 等待首次资源导入完成，打开 [Assets/Road.unity](Assets/Road.unity)，点击 Play。
3. 如需生成 Windows 程序，安装对应的 Windows 构建支持，关闭编辑器，在工程根目录用 PowerShell 执行以下命令。按本机安装位置修改 Unity.exe 路径。

~~~powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe" -batchmode -nographics -quit -projectPath "$PWD" -executeMethod RoadBuild.Build -logFile "$PWD\build.log"
~~~

构建成功后运行 **Build/DustRoad.exe**。详见 [构建脚本](Assets/Editor/RoadBuild.cs)。

## 常用操作

| 操作 | 按键 |
| --- | --- |
| 互动、拾取或搜查 | E 互动，F 拾取或搜查 |
| 地图、切换视角 | M、V |
| 瞄准、射击、换弹 | 鼠标右键、左键、R |
| 切换装备、收枪 | 滚轮或 Tab、数字 1 |
| 徒步止血 | B |

[荒野手册](荒野手册.md) 收录了驾驶、救援、战斗和存档的详细说明。

![公路沿线民房](Docs/Cottages.png)

## 美术与音效

[Art](Art/) 中保留了 Blender 工程和制作脚本。Unity 运行时使用已经导入的资源。第三方素材的作者、来源与许可见 [Poly Haven 素材记录](Art/HavenCredits.md) 和 [Freesound 录音记录](Art/Calls.md)。
