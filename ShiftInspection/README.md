# 末班巡检 / Last Shift
Unity 6 微恐合作原型 · 同一台电脑 · 无联网和外部美术素材

## 运行
1. 解压。在 Unity Hub 中点「Add / 从磁盘添加」，选带有 Assets、Packages、ProjectSettings 的 ShiftInspection 文件夹。
2. 推荐 Unity 6000.0.62f1（Unity 6.0 LTS）。等待导入后双击 Assets/Scenes/LastShift.unity。
3. 点击编辑器上方 Play，再点游戏里的「开始巡检」。如需键盘操作，先点一下 Game 窗口；也可全程点击屏幕按钮。推荐 Game 窗口使用横屏或 Maximize on Play。
4. 这是 Unity 工程源码，不是 APK、EXE 或联机游戏。需要发布电脑版时，在 File > Build Profiles 中选已安装支持模块的桌面平台；LastShift 已加入场景列表。

## 规则
- 巡检员看左屏：WASD 或方向键移动，E 回收或撤离，空格等待。墙不会消耗回合；已探索区域会变暗保存。
- 监控员看右屏：1/2/3 选 A/B/C 频道。影子当前或下一格都不安全；F 可预置一次接触保护，每局最多使用两次。
- 任意顺序取回三个记录盒，再回起点闸门按 E；每次移动、等待及成功回收消耗一格备用电。回收会改变影子的巡逻区域。不设现实时间倒计时。
- 两人各看一侧并口头报点。单人也可控制两侧。声音默认关闭，可在右上开启；无血腥画面。
- 可在 Tools > Last Shift > Run Rule Checks 运行随包附带的规则自检。

## 继续改
- Assets/Scripts/ShiftRules.cs：地图、巡逻路线、电量、互动、结局。
- Assets/Scripts/NightShift.cs：画面、对讲机文案、输入、可选合成音效。
- Assets/Editor/SmokeCheck.cs：规则冒烟检查，包括不使用干扰的成功路线。
- Assets/Resources/ShiftConsole.otf：UI 简中字体子集，为保证包体只含本版需要的字。添加新文案时请改用完整、具有相应授权的字体。
- ThirdParty/OFL.txt：字体来源与许可证。

## 可做的小试玩
让同一对玩家先约定「只报方向」，再试「报方向＋危险出现的回合」，记录是否能撤离、用了几次干扰、最紧张的一次沟通。原型落地和玩法分析可以分开记录；报名时如实说明 AI 辅助及本人测试、改动的部分。
