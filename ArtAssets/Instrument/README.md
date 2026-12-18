# 检修仪表 · 对表

`Switchboard.blend` 中的 Load、Pressure、Sequence 三个集合分别对应配电间、泵房、屋顶继电间。场景保存时并排陈列，脚本在移开每块仪表之前使用正交相机单独渲染。原始螺丝、按钮、仪表圈、外壳和材质都可编辑。

从 uclrina 根目录执行以下命令会重新生成源场景及三张透明底图，手改场景请先另存。

```powershell
blender -b -t 6 --python-exit-code 1 -P ArtAssets/Instrument/switchboard.py
```

底图位于 ShiftInspection/Assets/Resources/StationHud，1800×1080。Unity 中 StationDials 使用 900×540 坐标绘制活动部件，现场原点为 (190, 90)，监控小窗缩放为 0.42 倍。转动围绕仪表局部坐标进行。若改变面板尺寸，请同步检查 StationTaskPanel 中的压力按钮区域，以及鼠标相对 1280×720 画布的映射。
