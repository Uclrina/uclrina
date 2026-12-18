using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace ShiftInspection {
internal static class StationAddress {
    internal const string Local="127.0.0.1";

    // Explicit invitations must include a port. A bare IPv6 literal remains
    // a host, even when its final group looks like a port number.
    internal static bool TryRead(string input,string fallback,out IPEndPoint endpoint,out string error) {
        endpoint=null;
        error="请输入完整的 IPv4 或 IPv6 地址。";
        string literal=input?.Trim();
        if(string.IsNullOrEmpty(literal) || literal.Length>96)return false;
        string port=fallback?.Trim();
        bool brackets=literal[0]=='[';
        if(brackets) {
            int end=literal.IndexOf(']');
            if(end<=1)return false;
            if(end+1<literal.Length) {
                if(literal[end+1]!=':')return false;
                port=literal.Substring(end+2);
            }
            literal=literal.Substring(1,end-1);
        } else {
            int colon=literal.IndexOf(':');
            if(colon>=0 && colon==literal.LastIndexOf(':')) {
                port=literal.Substring(colon+1);
                literal=literal.Substring(0,colon);
            }
        }
        if(!IPAddress.TryParse(literal,out var ip))return false;
        if(ip.AddressFamily==AddressFamily.InterNetwork && (brackets || ip.ToString()!=literal))return false;
        if(ip.IsIPv4MappedToIPv6)ip=ip.MapToIPv4();
        if(ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any) || ip.IsIPv6Multicast ||
            (ip.AddressFamily==AddressFamily.InterNetwork && (ip.GetAddressBytes()[0]>=224 || ip.GetAddressBytes()[0]==0))) {
            error="请使用具体的房间地址。";
            return false;
        }
        if(!ushort.TryParse(port,NumberStyles.None,CultureInfo.InvariantCulture,out var number) || number==0) {
            error=port==null?"请连同端口一起复制，例如 192.168.1.8:7777。":"TCP 端口须在 1 到 65535 之间。";
            return false;
        }
        endpoint=new IPEndPoint(ip,number);
        error="";
        return true;
    }

    internal static bool PrivateV4(IPAddress address) {
        if(address.AddressFamily!=AddressFamily.InterNetwork)return false;
        byte[] n=address.GetAddressBytes();
        return n[0]==10 || n[0]==172 && n[1]>=16 && n[1]<=31 || n[0]==192 && n[1]==168;
    }

    // Read local interface properties only. Never contact peers or open a listener here.
    internal static string[] Candidates() {
        var list=new List<string>();
        int preferred=0;
        try {
            foreach(var adapter in NetworkInterface.GetAllNetworkInterfaces()) {
                try {
                    if(adapter.OperationalStatus!=OperationalStatus.Up ||
                       adapter.NetworkInterfaceType==NetworkInterfaceType.Loopback)continue;
                    var info=adapter.GetIPProperties();
                    foreach(var entry in info.UnicastAddresses) {
                        if(!PrivateV4(entry.Address))continue;
                        string value=entry.Address.ToString();
                        if(list.Contains(value))continue;
                        if(info.GatewayAddresses.Count!=0)list.Insert(preferred++,value);
                        else list.Add(value);
                    }
                } catch(NetworkInformationException) {} catch(NotSupportedException) {}
            }
        } catch(NetworkInformationException) {} catch(NotSupportedException) {}
        return list.ToArray();
    }
}
}
