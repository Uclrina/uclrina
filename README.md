# 末班巡检 · Last Shift

2–8 人合作巡检。七层居民楼每局重新布局，现场人员带手电和对讲机，值守员通过监控引路。影子仅在监控里可见。

**0.4.0 · 联机协议 v4**　[下载 Windows 试玩包与独立服务端](https://github.com/Uclrina/uclrina/releases/tag/v0.4.0)

解压 Windows 整包，运行 LastShift.exe。可先点「班前试机」。局域网开房后复制地址，其他玩家使用同版客户端加入。普通房间限可信网络。TLS 专服与多房间部署见[服务端说明](server/README.md)。

- [Unity 6 项目与搭建说明](ShiftInspection/README.md)
- [玩家手册](ShiftInspection/Docs/PlayerGuide.md)
- [Blender 工程与导出](ArtAssets/README.md)
- [通信协议](ShiftInspection/Docs/StationTcpProtocol.md)
- [开发进度与测试记录](ShiftInspection/Docs/DevelopmentProgress.md)

使用 Unity 6000.0.62f1 和 .NET 10 SDK，在 Windows 的 PowerShell 7 运行 `./BuildPlaytest.ps1 -OutputDirectory F:/LastShift/MyBuild`，指定一个尚不存在的输出目录。脚本在临时副本中构建，保留编辑工程。
