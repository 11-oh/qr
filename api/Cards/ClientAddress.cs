using System.Net;
using System.Net.Sockets;

/// <summary>
/// The key the rate limiter uses for a caller. An IPv6 user normally controls a whole /64, so the key is the /64
/// (otherwise rotating addresses would dodge the limits); IPv4-mapped addresses count as the IPv4 address.
/// </summary>
public static class ClientAddress
{
    public static string Key(IPAddress? ip)
    {
        if (ip is null) return "unknown";
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (ip.AddressFamily != AddressFamily.InterNetworkV6) return ip.ToString();

        var bytes = ip.GetAddressBytes();
        Array.Clear(bytes, 8, 8);
        return new IPAddress(bytes) + "/64";
    }
}
