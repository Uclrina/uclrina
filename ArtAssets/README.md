# 《末班巡检》美术素材

| 目录 | 内容 |
| --- | --- |
| [Inspector](Inspector/) | 当前巡检员：混元模型去手电筒、底色提亮。包含 Blender、FBX 和四张 2K 贴图。 |
| [Monster](Monster/) | 无脸剪影静态 FBX/GLB，以及早期 CCTV 角色的原始 Blender 包。 |
| [B2Map](B2Map/) | 现有 B2 布局的独立地图网格，包含 Blender、FBX、平面图、剖视图及布局数据。 |
| [Corridor](Corridor/) | 单段走廊美术，含 Blender、FBX、双视角预览和 Unity 材质/滤镜。 |
| [Archive](Archive/) | 旧巡检员版本、氛围参考和人物三视图；不是当前模型。 |

## 在 Unity／Codex 中打开

- [ShiftInspection](../ShiftInspection/) 是主工程。美术漫游请打开 `Assets/Scenes/StationArt.unity`；旧玩法原型是 `LastShift.unity`，不要拿它当新版美术。
- [UnityTrials/B2-Unity-Trial](../UnityTrials/B2-Unity-Trial/) 是独立的 Built-in 管线测试工程。用 Unity 6000.0.62f1 打开该目录，再打开 `Assets/Scenes/B2CorridorTrial.unity` 并按 Play。也可以下载 [测试 ZIP](../UnityTrials/LastShift-B2-Unity-Trial.zip)。
- 独立走廊不覆盖主地图；提亮后的模型也尚未替换主工程的人物。双视角图来自 Blender，并非 Unity 实机截图。FBX 已做 Blender 重导入检查；Unity Editor 的导入和 Play 尚未实测。
