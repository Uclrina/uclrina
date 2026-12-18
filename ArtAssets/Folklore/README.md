# 七层异客与建筑陈设

## 七层人影 · 当前版本

2026-12-17 加入[两副面具](masques.py)。三楼是带朱纹和双系带的白瓷狐面，保留嘴部。四楼是缀着铆钉和断栅的泵井全脸面罩。两者都有内衬、厚度和贯通眼孔。局部尺寸用毫米，位置、角度与缩放复用 residents.py 中各自的 head 参数。面具附在已有角色的根骨上，保留原人物网格，不增加运行时材质、碰撞体或动作。

在 Blender 源文件内，Fox 和 Kappa 各自的点域布尔属性 `WornMask` 标记面具与附件，便于单独编辑。可在对象模式选中角色网格，在 Blender Python 控制台运行以下代码，再按 Tab 进入编辑模式查看选区。Unity 只接收几何和现有骨骼权重。

```python
m = bpy.context.active_object.data
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_mode(type='VERT')
bpy.ops.mesh.select_all(action='DESELECT')
bpy.ops.object.mode_set(mode='OBJECT')
m.vertices.foreach_set("select", [v.value for v in m.attributes["WornMask"].data])
m.update()
```

2026-12-17 更新三楼、四楼、七楼的脸与头发。三楼和四楼分别调整眼裂、瞳孔、唇角和下颌线。七楼红盖头下保留五道封线。脸侧的细发用有厚度的曲线发束，修改时同时检查正面、斜侧、侧面及 Unity 原始分辨率，防止发尾断成点。

三张脸的 Patina 兼作材质区分。皮肤和眉眼轮廓使用 0.66–0.68，虹膜与眼白使用 0.245，唇部使用 0.395。若调整这些值，需要同时核对 [surface.py](surface.py) 的遮蔽烘焙和 [FolkloreSkin.shader](../../ShiftInspection/Assets/Resources/FolkloreSkin.shader) 的材质区间。StationResidents 只为这三位及狐影开启 _Portrait。肤色避开衣料磨损和金属高光，强光下平缓压低亮部。

在 Blender 4.5.3 打开 [Residents.blend](Residents.blend)。横向排列为 Clerk、Spout、Fox、Kappa、Hollow、Veil、Parasol。按 Z 切换材质预览查看 Patina，工作台也可以显示顶点色。每只一个网格，一个独立骨架。楼层、摄像机、预警时序和声音仍由 Unity 与服务端控制。

从 uclrina 运行，最后一个参数为尚未创建的输出目录。

```powershell
blender -b --factory-startup --python-exit-code 1 -P ArtAssets/Folklore/residents.py -- ../ResidentsReview
```

[portrait.py](portrait.py) 用于一、二、五、六楼。[camellia.py](camellia.py) 单独塑造三、四、七楼的脸部。两套截面都以毫米计，眼线是局部高度零点，变换到角色位置时转为米。新脸的眼睑、虹膜、眉毛与上下唇沿面部曲率铺设，颜色与粗糙度经 meshkit.pigment 写入 Patina。生成下个角色前清空顶点映射。

[residents.py](residents.py) 组织手、衣服、头发和七只独立角色。二楼的 Optic 绕颈部转动，Iris 的轴心在单眼。四楼每条手臂独立抬起。六楼悬挂的颌骨跟随头部，七楼嘴和红盖头都跟随 Hood。

妆造参考来自 [Hanfu Story 簪花与垂珠](https://thehanfustory.com/collections/hanfu-hair-pins)、[Identity Models 湿发人像](https://www.identitymodelsnewyork.com/development/1752-tian-zhang/) 和 [IMALLURE 红底金绣](https://imallure.com/products/red-phoenix-chinese-wedding-bridal-mesh-veil)。照片仅供参考，未用作贴图。游戏中的盖头保持不透光，遮住眼鼻。

核对后把输出的 Residents.blend 放回这里，七份 FBX 放入 ShiftInspection/Assets/Resources/Folklore，保留 Unity 的 .meta。旧版 build.py 仅用于回看历史造型，直接运行会覆盖现有场景。旧版单独导出新娘的参数不适用于当前模型。

## 单独重建末场小丑和叩门鹿

从 uclrina 运行以下命令。输出目录须为新目录。它会读取现有的 Residents.blend，保留另外五只和陈列位置，生成待核对的 Residents.blend、Hollow.fbx 与 Veil.fbx。确认后只替换对应三份文件，保留 Unity 的 .meta。

```powershell
blender -b --factory-startup --python-exit-code 1 -P ArtAssets/Folklore/pair.py -- ../PairReview
```

小丑在 encore.py，鹿在 lodge.py，两个独立随机流只用于造型。motion.py 为每只绑定九个活动关节和固定的 Anchor。小丑三根线的转动中心都在 GloveR 的握点，前臂跟随上臂。鹿的下颌跟随头骨，胸背带动两侧肩、肘和爪。关节只做局部旋转。修改握点时同时检查气球和腕部。

pair.py 单独运行时使用当前的人脸版本。由旧版 build.py 调用时保留原有的面具和鹿头。局部重建已对照七只模型的顶点、拓扑索引、颜色、权重组、关键帧和陈列位置。

## 楼里的旧物

Blender 4.5.3 打开 `Reveals.blend`。七个独立网格依次为剪叉梯门、百叶窗、竹影窗、分水总管、售票窗、封板窗和红绸。每个楼层只放一件。负 Y 朝室内，Z 为楼层相对高度。场景横向间距只供查看，导出前各自回到原点。修改时保持原点和墙面法线方向。

运行 `blender -b --factory-startup --python-exit-code 1 -P reveals.py` 会覆盖这份场景和 Unity 的 Reveal1–7.fbx。手工修改过场景后请另存。脚本通过 meshkit 生成模型、烘焙顶点色并导出。Patina 的 Alpha 为 0.16 时，FolkloreSkin 只为窗纸和玻璃增加背光，其余表面保留原分类。墙脚阴影由 StationResidence 根据本局墙体生成，不烘焙进物件。

「报时」的 Clerk、Kappa 和 Parasol 只更新刚性部件旋转关键帧，源动作见 motion.py。第一个姿势对应开始预警，起跳与扑击在动作的 6/13 处开始，回头在 6/14 处开始。Unity 根据服务端节拍采样完整动作，空档保持首帧。不要按原片秒数单独循环这三条动作。

Blender 4.5.3，以米建模，正面朝 −Y。源场景保留独立模型，Unity 每只怪物使用一个网格和共用着色器。巡检员保留独立的装备零件与蒙皮。下列命令从 uclrina 运行，会覆盖对应的生成文件，手工改过的场景应先另存。

```powershell
blender -b --factory-startup --python-exit-code 1 -P ArtAssets/Folklore/residents.py -- ../ResidentsReview
blender -b --python-exit-code 1 -P ArtAssets/Folklore/floors.py
blender -b --python-exit-code 1 -P ArtAssets/Folklore/landings.py
blender -b --python-exit-code 1 -P ArtAssets/Folklore/stair_signs.py
blender -b --python-exit-code 1 -P ArtAssets/Folklore/shadow.py
blender -b ArtAssets/Inspector/Inspector-Aid.blend --python-exit-code 1 -P ArtAssets/Inspector/export_field.py
```

- `Residents.blend` 包含七只怪物。绣线和滚边使用网格射线投射。按部件在原始坐标中建立站姿，避免导出前整体弯折网格。气球和握绳共用原始握点。
- `Duty.blend` 由 landings.py 生成，导出 PanelDuty.fbx。CRT 玻璃和实时图像在 StationDesk.cs 中装配，改动外壳时需同时检查玻璃与镜头位置。
- `Landings.blend` 由 stair_signs.py 生成。Landing12 指从一楼上二楼，Landing21 指从二楼下一楼。两侧楼梯共用十二套双面牌，正面标去向，背面标所在层。
- `FloorKits.blend` 包含 Gate1–7 与 Panel1–7。floors.py 负责整体结构，joinery.py 负责五金、木作、仪表等细部。保持原点、通道和相机站位。
- `Silhouette.blend` 导出到 B2Preview/Corridor-Silhouette.fbx。Unity 使用已有的纯暗材质及监控层。
- surface.py 给硬边倒角并用局部射线烘焙接触阴影。Patina 顶点色的 RGB 为底色，Alpha 为表面类别，0 表示发光，0.31 为金属，0.56 为骨质等半光泽表面，0.87 为布料等粗糙表面。Unity 的 FolkloreSkin.shader 读取同一属性，保留警示与监控特效。Blender 中可切换到材质预览。
- Inspector/finish_assets.py 为一次性的原版升级工具，已对装备独立文件及 Inspector-FieldActions.blend 执行。日常只需 export_field.py。基础网格、动作、原手掌比例保留。导出时逐个求值 Basis 和八个手部校正形态，保留手套坐标并校验权重，不要直接应用细分覆盖基础网格。

本轮未重制历史素材包、备用旧角色或程序生成的通道基础墙地。

## 巡检背包 · 2026-12-16

用 `blender -b --factory-startup --python ArtAssets/Folklore/field_pack.py` 导出 FieldPack.blend 和 FieldPack.fbx。包体、皮边、扣件和识别灯保留顶点色，识别灯的分段和颜色由 FolkloreSkin 根据队伍编号生成。背包在队友胸骨初始采样后挂接，保留原始人物网格及手掌比例。

## 回响 · 异客动作 · 2026-12-16

`motion.py` 记录网格部件对应的旋转中心和顶点范围。每个顶点完整跟随一个关节，未标记区域跟随 Anchor。修改部件时同时检查分组起点和枢轴。气球与各自的握绳围绕手心转动，新娘的盖头、滚边和封口随头部一起转。模型摆到展示位置之前分别导出，避免将横向陈列偏移写进 FBX。

每秒 24 帧。4F 泵井八足播放 1–121，1F、2F、3F 和 7F 播放 1–97。5F、6F 的 1–97 为四秒待机，97–121 探身，121–145 回位。Unity 的 PlantedPose 在创建时缓存第 121 帧，只循环前四秒，按实际信号混合局部旋转。不要把后两秒当作周期攻击。七个独立 FBX 使用 Legacy 动画导入，禁用自动播放，按联机时钟显式采样。切回 Generic 时务必在 Windows Player 复测，编辑器能播的片段在独立版可能采样失败。

## 接应灯和失神动作 · 2026-12-16

当前灯体使用 [ContactLamp.blend](ContactLamp.blend)。从仓库根目录用 `blender -b --factory-startup --python-exit-code 1 -P ArtAssets/Folklore/contact_lamp.py` 同时生成源文件和客户端 ContactLamp.fbx。三段灯罩从 0.13 米高开始，间距 0.10 米。调整尺寸时需要同步 FolkloreSkin.shader 里的灯罩分段与顶灯分界。旧的 Recall.blend 和 beacon.py 留作对照。

巡检员使用 [Inspector-Aid.blend](../Inspector/Inspector-Aid.blend)。380–441 帧为失神段，448–476 帧为检修，484–556 帧为接应。动作重建时用 `blender -b ArtAssets/Inspector/Inspector-FieldActions.blend --python-exit-code 1 -P ArtAssets/Inspector/append_aid.py -- 新文件.blend` 从 476 帧母版另存。直接编辑时用 556 帧的接应版本，按上文 export_field.py 命令导出。右手腕、拇指和下肢保持原姿态，右臂与四指末两节按 Blender 关键帧混合。对讲机和检修动作优先。
