# 末班巡检 / Last Shift 3D
Unity 6 低多边形第一人称微恐合作原型 · 同一台电脑 · 无联网和外部美术素材

## 美术漫游（不含剧情和事件）
在 Unity 6 里打开 `Assets/Scenes/StationArt.unity`，点 Play。这个场景可以走遍地下站、切换三个固定监控，并查看巡检员与没有发光眼睛的怪物模型。
- WASD 移动，Q/R 左右转身，1/2/3 切监控，Tab 显示或隐藏地图，M 显示或隐藏固定怪物模型。
- 原地图新增值班室、设备间和绕行通道；立体走廊加入管线、绿灯电箱、警示门框和维护箱。
- 怪物固定在中央通道（地图红格）。不巡逻、不追玩家。没有拾取、撤离倒计时、对讲机事件或跳吓。巡检员模型在监控里可见，第一人称相机不渲染自己的身体。
- 两个角色各自是可编辑的程序化低多边形网格，暂不含骨骼或动画。模型在 `Assets/Scripts/StationModels.cs`，布局在 `Assets/Scripts/StationLayout.cs`。
- 原来带基础玩法的 `LastShift.unity` 仍可单独打开；地图扩展和无事件漫游只应用于 `StationArt.unity`。

## 运行旧玩法原型
1. 解压。在 Unity Hub 中点「Add / 从磁盘添加」，选带有 Assets、Packages、ProjectSettings 的 ShiftInspection 文件夹。
2. 推荐 Unity 6000.0.62f1（Unity 6.0 LTS）。等待导入后双击 Assets/Scenes/LastShift.unity。
3. 点击编辑器上方 Play，再点游戏里的「开始巡检」。如需键盘操作，先点一下 Game 窗口；也可全程点击屏幕按钮。推荐 Game 窗口使用横屏或 Maximize on Play。
4. 这是 Unity 工程源码，不是 APK、EXE 或联机游戏。需要发布电脑版时，在 File > Build Profiles 中选已安装支持模块的桌面平台；LastShift 已加入场景列表。

## 规则
- 巡检员看左屏：WASD 按当前朝向移动一格；Q/R 或左右方向键向左/右转 90°。E 回收或撤离，空格等待。撞墙、转身和错误互动不耗电。右侧地图标出自己的当前位置。
- 监控员看右屏：1/2/3 同时选择 A/B/C 频道及固定摄像头。Tab 或屏幕按钮切换战术地图和大监控。影子当前位置与下一格都不安全；F 可预置一次接触保护，每局最多两次。
- 走廊、墙面、箱子和影子为真实 3D 几何体，左、右画面是独立 Unity Camera。仍是同一台电脑上的本地合作，不是联网。
- 任意顺序取回三个记录盒，再回起点闸门按 E；每次移动、等待及成功回收消耗一格备用电。回收会改变影子的巡逻区域。不设现实时间倒计时。
- 两人各看一侧并口头报点。单人也可控制两侧。声音默认关闭，可在右上开启；无血腥画面。
- 可在 Tools > Last Shift > Run Rule Checks 运行随包附带的规则自检。

## 继续改
- Assets/Scripts/ShiftRules.cs：地图、巡逻路线、电量、互动、结局。
- Assets/Scripts/NightShift.cs：界面、输入、对讲机和合成音效。
- Assets/Scripts/Station3D.cs：用原地图生成地下站几何、平滑移动、第一人称视角和三个固定监控机位。
- Assets/Resources/StationLighting.shader：低照度、手电光锥和指示灯。
- Assets/Editor/SmokeCheck.cs：规则冒烟检查，包括不使用干扰的成功路线。
- Assets/Resources/ShiftConsole.otf：UI 简中字体子集，为保证包体只含本版需要的字。添加新文案时请改用完整、具有相应授权的字体。
- ThirdParty/OFL.txt：字体来源与许可证。

## 可做的小试玩
让同一对玩家先约定「只报方向」，再试「报方向＋危险出现的回合」，记录是否能撤离、用了几次干扰、最紧张的一次沟通。原型落地和玩法分析可以分开记录；报名时如实说明 AI 辅助及本人测试、改动的部分。
