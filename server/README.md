# 末班巡检服务端

独立 TCP 服务端，使用 .NET 10 SDK，无第三方依赖。一个监听地址对应一个 2–8 人大厅，Unity 客户端通过 IP 和端口加入。

## 0.4.2 · 配套版本

本次更新客户端主界面，专服版本号同步至 0.4.2。沿用 0.4.1 的协议 v4、启动参数和房间规则。

## 0.4.1 · 连续移动和楼层事件

同时更新专服和 Windows 客户端，启动参数沿用 0.4.0。新服务端通过 welcome.canStride 协商连续移动，校验相邻通道、楼梯、影子占用和通过边界的位置。人物可以停在任意可走的位置。普通房间仍由客户端内置的服务端启动。旧专服不调度每层初次出场，旧客户端也不会隐藏尚未出场的异客。详见[协议说明](../ShiftInspection/Docs/StationTcpProtocol.md)。

## 0.4.0 · 联机协议 v4

C# 独立服使用 .NET 10。Unity、服务端、测试工具须整套更新。一个进程可同时运行 1–32 个独立大厅，每厅 2–8 人。客户端用端口选房。不同房间的进度、语音、重连票据、地图和席位隔离。暂无匹配服务或持久化存档。

### 启动和部署

在发布包的 Server 目录下可用 Windows 自带包中的 `./Runtime/dotnet.exe` 替代下列命令中的 `dotnet`。独立的跨平台服务端压缩包需要安装 .NET 10 运行时。

```sh
dotnet LastShift.Server.dll --bind 127.0.0.1 --port 7777 --rooms 3
```

在 7777、7778、7779 分别创建房间。默认只监听本机一个端口。可信局域网可指定局域网网卡地址。默认开启同端口 UDP 语音，`--udp off` 强制 TCP。普通房间和客户端内置建房均为明文，勿直接暴露公网。

### 使用 TLS 专服

1. 管理员准备带私钥的有效 PFX 证书，将密码放入服务进程环境变量 `LASTSHIFT_PFX_PASSWORD`，另设随机的 `LASTSHIFT_ACCESS`（16–128 字符）。证书、私钥和口令都不随项目分发。多个房间共用此访问码。
2. 在独立服目录执行 `dotnet LastShift.Server.dll --bind 0.0.0.0 --port 7777 --rooms 2 --tls /path/to/server.pfx`。控制台输出证书 SHA256 指纹和监听端口。TLS 模式禁用 UDP，游戏与 Opus 音频都走同一条 TLS 流。只需允许目标 TCP 端口。
3. 通过可信渠道单独告知队友证书指纹和访问码。玩家启动游戏前为该进程设置 `LASTSHIFT_PIN`（64 位十六进制 SHA256）和 `LASTSHIFT_ACCESS`，再从“加入房间”输入地址与端口。不把口令拼在邀请或命令行中。证书过期、指纹错误或访问码错误时拒绝连接，不降级。更新证书需要重新分发指纹。返回普通房间前清除这两个变量并重启客户端。
4. 这是证书固定和共享访问码，仅用于熟人专服。尚无个人账号、每人授权、抗拒绝服务验证或公网压测。服务端负责语音中继，语音没有端到端加密。

实现参考 [SslStream](https://learn.microsoft.com/en-us/dotnet/core/extensions/sslstream-best-practices)。详细帧格式见[协议说明](../ShiftInspection/Docs/StationTcpProtocol.md)。

## 大厅分工与交班

已接通楼层机位的值守员可标记一处建议绕开的通道。服务端广播到期节拍，保留玩家通行权，详见[手动避让](../ShiftInspection/Docs/StationTcpProtocol.md#手动避让--2026-12-16)。联机请使用配套客户端。

大厅可用 `volunteer` 公开值守意愿，结算快照的 `ledger` 保留谁回收、谁对表和末次失神的来源。交班时有任何保留席位，服务端拒绝全部 `submit` 形式，包括未传 `together` 的早期 v3 客户端。详见[交班协议](../ShiftInspection/Docs/StationTcpProtocol.md#交班簿和自愿值守)。

## 无声求援

使用同版服务端与客户端。TCP v4 的玩家对象增加 `signal` 和 `signalUntil`，后者为服务端 `watch.tick` 计时的失效时刻。0 表示空闲。设备开启且站在安全区外、没有操作面板时，位置和朝向正确的 `probe` 发出 1 号求援，维持 25 tick。只有直射异客才进入原有强光判定，求援本身不会惊动或压制异客。已有信号时重复闪光不续期。

值守员发送 `{"type":"cue","floor":0,"action":2}`，其中楼层为 0 至 6，动作 2 表示停、3 表示走。收到 `welcome.canRetreat=true` 后还可发动作 4 表示回撤。必须位于值班台并正在观察对应楼层。信号替换同层安全区外清醒玩家的原信号，维持 15 tick，每层至少间隔 2 tick。重复同一回信不续期。移动和异客规则独立运行。换楼、进入安全区、失神、结算和再开清除信号。

## 队内语音

每班默认关闭。listen.mode 为 0 退出、1 只听、2 可发言。listeners 是订阅者徽章位掩码。按 B 发言的声音由客户端编码为 16 kHz 单声道、40 ms、12 kbit/s 的 Opus 数据，服务端限速后转给同房其他订阅者。失神者只能接听。客户端逐人解码，丢弃过时包。拾音档位 speech 单独参与异客规则，举对讲机不触发通话。

客户端包含 [Concentus 2.2.3](https://www.nuget.org/packages/Concentus/2.2.3) 的 netstandard2.0 托管 DLL，[许可文件](../ShiftInspection/ThirdParty/Concentus-LICENSE.txt) 随 Windows 包分发。DLL SHA256 为 `BB8FF16FC3E6E3EBFB393E512B343203ECC3F2B28895F627A9D024C67F994559`。专服不加载编解码器。

## 监控与报时

TCP v4 的 lobby 消息附带 nextSeed，供客户端提前准备下一班的楼层。它在同一个大厅内保持不变，取消准备、成员进出都不会重选。服务端仅在正式开局时创建异客、计时器和玩家状态。中途加入直接接收 start。新客户端遇到没有 nextSeed 的大厅会等 start，再按实际种子生成。

同一进程连续随机开局，RoundSelection 过滤掉与前一局通道布局相同或更换少于两个检修位置的种子。始终按接受的种子完整生成，固定种子模式跳过筛选。

TCP v4 的 start 和 state 顶层增加 coverage。低七位从一楼到七楼表示当前有人选择的专用机位。多人看同层按位合并，切镜、离台、移动或断开即更新，结算时清零。客户端不可写入该值。异客危害判定只读取现场状态、种子和 watch.tick。每秒五个时刻，双方共用 NightWatch.Beat 计算一、四、七层的动作。旧客户端的固定节拍与本版本不一致，请整包更新。

## 启动

在仓库根目录运行下列命令。默认监听 `127.0.0.1:7777`。

```powershell
dotnet run --project server/LastShift.Server.csproj -c Release
```

局域网联机时绑定所有 IPv4 网卡，其他玩家在 Unity 里填写服务器电脑的局域网 IP 和端口。

```powershell
dotnet run --project server/LastShift.Server.csproj -c Release -- --bind 0.0.0.0 --port 7777
```

- `--bind ::` 同时接受 IPv6 和 IPv4。也可绑定一张网卡的具体 IP。
- `--port` 可自选端口。开发时可用 `0` 分配端口，实际端口显示在 `LISTENING` 日志中。
- `--seed 317493` 用于复现实测地图。常规开服省略此参数，每局都会生成新的七层平面。
- 按 Ctrl+C 停止监听并关闭客户端连接。

## 房间行为

- 至少两人且全员准备后开局。服务端与 Unity 引用同一个地图生成器，以同一个种子确定走廊和任务位置。
- 服务端校验移动来源、相邻通路、记录盒所在格和安保室提交条件。记录盒由队伍共享，重复回收只计一次。
- `submit.together=true` 还要求全员清醒并回到入口安全区。提前交班沿用原有提交。交班时锁定归队人数和首位未归者，详见 [TCP 协议](../ShiftInspection/Docs/StationTcpProtocol.md)。
- 影子由服务端巡游，行进时短暂封锁起点和目标格。被玩家困在狭窄通道时会隐去并释放通路。入口和安保室附近的安全格可正常通行。
- 服务端与客户端都调用 StationLayout.ShadowReach 计算影子在两步内是否可达。返回负数表示超过两步或没有影子，此时服务端还要检查本层异客。站位、避难格、出生保护和接应保护仍由服务端处理。用 `dotnet run --project Tools/LayoutCheck -c Release -- --shadow-cost` 对照整图寻路结果并测量距离判断的托管内存分配。
- 服务端计算每名玩家的体力与 SAN，确认成功的冲刺后才扣除体力。体力不足时请求降为步行，离开影子或进入安全区后可恢复 SAN。
- 巡检中途加入会收到当前地图和进度。支持重连的客户端在巡检中意外断开时保留席位 20 秒。在线人数不足两人且能恢复时暂停，禁止新队员占位。至少两人在线则继续，缺席者的席位释放前不能交班。主动离队用 leave。结算展示约 8 秒，再回到大厅等待重新准备。详见[恢复协议](../ShiftInspection/Docs/StationTcpProtocol.md#巡检中恢复连接)。
- 小游戏由客户端执行，服务端按当前位置和队伍进度确认回收。协议同步对讲机动作。
- 对表同步 panel、reading、link，服务端校验任务格、控制台、仪表范围和清醒状态。现场收起仪表或离开后自动清除无目标的连接。使用同版本客户端与服务端。

七层居民楼使用和 Unity 工程共享的地图生成代码。楼层坐标和协议示例见 [TCP 协议 v4](../ShiftInspection/Docs/StationTcpProtocol.md)。

## 测试

从仓库根目录运行。测试会在本机临时端口启动服务端。

```powershell
dotnet build server/LastShift.Server.csproj -c Release
python -m unittest discover -s server/tests -v
```

可选运行 `python server/tests/traffic.py` 复现 4 人、8 人应用层下行汇总。安装 psutil 后会附带内存和 CPU 采样。TLS 用例需要 OpenSSL。测试默认在回环随机端口启动，不使用公网服务。
