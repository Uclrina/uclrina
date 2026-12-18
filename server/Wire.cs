using System.Net.Sockets;
using System.Buffers;
using ShiftInspection;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;

namespace LastShift.Server;

internal static class Wire {
    internal const int Version=StationFrames.Version, MaxFrameBytes=StationFrames.Limit;

    [ThreadStatic] static ArrayBufferWriter<byte>? scratch;
    internal static byte[] Encode<T>(T message) {
        var output=scratch??=new ArrayBufferWriter<byte>(4096);
        output.Clear();
        using var writer=new Utf8JsonWriter(output);
        JsonSerializer.Serialize(writer,message);
        writer.Flush();
        byte[] frame=new byte[output.WrittenCount+1];
        output.WrittenSpan.CopyTo(frame);
        frame[^1]=(byte)'\n';
        return frame;
    }

    internal static bool Integer(JsonElement message,string key,out int value) {
        value=0;
        return message.TryGetProperty(key,out var field) && field.ValueKind==JsonValueKind.Number &&
            field.TryGetInt32(out value);
    }

    internal static bool Boolean(JsonElement message,string key,out bool value) {
        value=false;
        if(!message.TryGetProperty(key,out var field) ||
            field.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) return false;
        value=field.GetBoolean();
        return true;
    }

    internal static string? Text(JsonElement message,string key) {
        if(!message.TryGetProperty(key,out var field) || field.ValueKind!=JsonValueKind.String) return null;
        try {
            return field.GetString();
        } catch(InvalidOperationException) {
            throw new ProtocolException("消息含有无效的 Unicode 字符。");
        }
    }
}

internal sealed class ProtocolException(string message) : Exception(message);

internal sealed class FrameReader(Stream stream) {
    internal byte[]? Sound { get; private set; }
    static readonly UTF8Encoding Utf8=new(false,true);
    readonly byte[] incoming=new byte[4096], frame=new byte[Wire.MaxFrameBytes-1];
    int offset, available;

    async ValueTask Fill(byte[] buffer,int start,int count,CancellationToken token) {
        int take=Math.Min(available-offset,count);
        Buffer.BlockCopy(incoming,offset,buffer,start,take);
        offset+=take;
        if(take<count) await stream.ReadExactlyAsync(buffer.AsMemory(start+take,count-take),token);
    }

    internal async ValueTask<JsonDocument?> ReadAsync(CancellationToken cancellation) {
        Sound=null;
        int length=0;
        while(true) {
            if(offset==available) {
                available=await stream.ReadAsync(incoming.AsMemory(),cancellation);
                offset=0;
                if(available==0) {
                    if(length!=0) throw new ProtocolException("连接在消息发送完毕前关闭。");
                    return null;
                }
            }
            if(length==0 && incoming[offset]==StationFrames.Prefix) {
                var prefix=new byte[3];
                await Fill(prefix,0,3,cancellation);
                int size=StationFrames.U16(prefix,1);
                if(size<5 || size>4+StationFrames.MaxOpus) throw new ProtocolException("语音长度错误。");
                var data=new byte[size+3];
                prefix.CopyTo(data,0);
                await Fill(data,3,size,cancellation);
                if(data[3]!=StationFrames.Voice) throw new ProtocolException("无效的二进制消息。");
                Sound=data;
                return null;
            }
            int stop=Array.IndexOf(incoming,(byte)'\n',offset,available-offset);
            int count=(stop<0?available:stop)-offset;
            if(count>frame.Length-length) throw new ProtocolException("消息超过大小限制。");
            Array.Copy(incoming,offset,frame,length,count);
            length+=count;
            offset+=count;
            if(stop<0) continue;
            offset++;
            if(length>0 && frame[length-1]==(byte)'\r') length--;
            if(length==0) continue;

            try {
                var message=JsonDocument.Parse(Utf8.GetString(frame,0,length),new JsonDocumentOptions { MaxDepth=12 });
                if(message.RootElement.ValueKind==JsonValueKind.Object) return message;
                message.Dispose();
            } catch(Exception ex) when(ex is JsonException or DecoderFallbackException) {
                throw new ProtocolException("消息必须是有效的 UTF-8 JSON。");
            }
            throw new ProtocolException("消息必须是 JSON 对象。");
        }
    }
}

internal sealed class Peer : IDisposable {
    readonly TcpClient client;
    readonly CancellationTokenSource stop;
    readonly Channel<byte[]> outgoing=Channel.CreateBounded<byte[]>(new BoundedChannelOptions(64) {
        SingleReader=true,
        FullMode=BoundedChannelFullMode.Wait
    });

    internal Peer(TcpClient client,Stream stream,CancellationToken stopping) {
        this.client=client;
        client.NoDelay=true;
        stop=CancellationTokenSource.CreateLinkedTokenSource(stopping);
        Stream=stream;
    }

    internal Stream Stream { get; }
    internal bool Compact;
    internal int Received=-1;
    internal LanVoice.Route? Route;
    internal CancellationToken Cancellation => stop.Token;
    internal void Send(byte[] frame) {
        if(!outgoing.Writer.TryWrite(frame)) _=stop.CancelAsync();
    }
    // Voice is disposable. Reserve most of the queue for gameplay and liveness.
    internal void TryVoice(byte[] frame) {
        if(outgoing.Reader.Count<12) outgoing.Writer.TryWrite(frame);
    }
    internal void Error(string message) => Send(Wire.Encode(new {type="error",message}));

    internal async Task WriteAsync() {
        try {
            await foreach(byte[] frame in outgoing.Reader.ReadAllAsync(Cancellation)) {
                using var timeout=CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
                timeout.CancelAfter(TimeSpan.FromSeconds(5));
                await Stream.WriteAsync(frame.AsMemory(),timeout.Token);
            }
        } catch(Exception ex) when(ex is IOException or SocketException or OperationCanceledException) {
            stop.Cancel();
        }
    }

    internal void Complete() => outgoing.Writer.TryComplete();
    internal void Retire() => _=stop.CancelAsync();

    public void Dispose() {
        Route?.Dispose();
        client.Dispose();
        stop.Dispose();
    }
}
