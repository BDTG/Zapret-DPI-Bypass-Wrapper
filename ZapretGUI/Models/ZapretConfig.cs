using System.Collections.Generic;
using System.Text;

namespace ZapretGUI.Models;

public class ZapretConfig
{
    public string ExecutablePath { get; set; } = "winws.exe";
    public string UdpPorts { get; set; } = "443,50000-65535";
    public string TcpPorts { get; set; } = "80,443";
    public bool FilterIpv4 { get; set; } = true;
    public bool FilterIpv6 { get; set; } = false;
    
    // DPI bypass options
    public bool EnableFakeUdp { get; set; } = true;
    public bool EnableAutoHostlist { get; set; } = true;
    
    public string GenerateArguments()
    {
        var args = new List<string>();

        // L3 Filters
        var l3Filters = new List<string>();
        if (FilterIpv4) l3Filters.Add("ipv4");
        if (FilterIpv6) l3Filters.Add("ipv6");
        
        if (l3Filters.Count > 0)
        {
            args.Add($"--wf-l3={string.Join(",", l3Filters)}");
        }

        // UDP Ports
        if (!string.IsNullOrWhiteSpace(UdpPorts))
        {
            args.Add($"--wf-udp={UdpPorts}");
        }

        // TCP Ports
        if (!string.IsNullOrWhiteSpace(TcpPorts))
        {
            args.Add($"--wf-tcp={TcpPorts}");
        }

        // DPI desync args
        if (EnableFakeUdp)
        {
            args.Add("--dpi-desync=fake");
        }

        if (EnableAutoHostlist)
        {
            args.Add("--hostlist-auto=hostlist.txt");
        }

        return string.Join(" ", args);
    }
}
