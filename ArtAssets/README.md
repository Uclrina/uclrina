# 《末班巡检》美术素材

## 镜头亮了

在 Blender 4.5 打开 `Folklore/CeilingEye.blend`。光学中心在原点，镜头朝 -Y，单位为米。外壳、待机灯和接通灯分别使用 Weatherproof、Pilot、Tally 三个网格。支架按运行时楼层高度安装，天台使用伸臂。导出时不要合并这三件，镜头前方需留空。

从仓库根运行 `blender -b --factory-startup --python-exit-code 1 -P ArtAssets/Folklore/ceiling_eye.py` 可重新生成该源文件和 `ShiftInspection/Assets/Resources/Folklore/CeilingEye.fbx`。重建会覆盖同名文件，手工调整过的版本请先另存。附加 `-- --proof 输出图片绝对路径.png` 可渲染工作台视图。Blender 展示三块灯罩的原色，Unity 根据服务器状态换材质。摄像头的朝向、支架和声音见 StationCameras.cs。

| 目录 | 内容 |
| --- | --- |
| [Folklore](Folklore/README.md) | 当前七层怪物、无脸影子、建筑主景与陈设的 Blender 源文件和导出步骤。 |
| [Inspector](Inspector/) | 当前巡检员从 [Inspector-Recovery.blend](Inspector/Inspector-Recovery.blend) 导出。保留上一版 [接应动作](Inspector/Inspector-Aid.blend) 和 476 帧的 [检修母版](Inspector/Inspector-FieldActions.blend)。早期的 [Inspector-Rigged.blend](Inspector/Inspector-Rigged.blend) 包含原网格的骨骼、蒙皮、握持与按键动作，原素材包包含静态 FBX 和四张 2K 贴图。 |
| [Radio](Radio/) | [Inspector-Radio.blend](Radio/Inspector-Radio.blend) 是独立对讲机模型，机身高 128 mm、宽 72 mm、厚 29 mm，正面按键是独立零件。 |
| [Monster](Monster/) | 历史无脸剪影静态 FBX/GLB，以及早期 CCTV 角色的原始 Blender 包。 |
| [B2Map](B2Map/) | 现有 B2 布局的独立地图网格，包含 Blender、FBX、平面图、剖视图及布局数据。 |
| [Corridor](Corridor/) | 单段走廊美术，含 Blender、FBX、双视角预览和 Unity 材质/滤镜。 |
| [Archive](Archive/) | 旧巡检员版本、氛围参考和人物三视图；不是当前模型。 |

## 在 Unity／Codex 中打开

- [ShiftInspection](../ShiftInspection/) 是主工程。关卡预览请打开 `Assets/Scenes/StationArt.unity`。
- [UnityTrials/B2-Unity-Trial](../UnityTrials/B2-Unity-Trial/) 是独立的 Built-in 管线测试工程。用 Unity 6000.0.62f1 打开该目录，再打开 `Assets/Scenes/B2CorridorTrial.unity` 并按 Play。也可以下载 [测试 ZIP](../UnityTrials/LastShift-B2-Unity-Trial.zip)。
- 独立走廊是美术样段，双视角图来自 Blender。提亮后的巡检员和静态剪影怪物已导入主工程，用于 StationArt 运行时预览。
