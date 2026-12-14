using System.Net;

namespace Fashire.Host.Api.Infrastructure;

/// <summary>Checks payment-provider callback IPs. Entries may be single addresses or CIDR ranges. Empty list = allow all.</summary>
public static class IpAllowList
{
    public static bool IsAllowed(IPAddress? remote, IReadOnlyCollection<string> allowed)
    {
        if (allowed.Count == 0) return true;
        if (remote is null) return false;
        if (remote.IsIPv4MappedToIPv6) remote = remote.MapToIPv4();
        foreach (var entry in allowed)
        {
            if (entry.Contains('/') && IPNetwork.TryParse(entry, out var net) && net.Contains(remote)) return true;
            if (IPAddress.TryParse(entry, out var ip) && ip.Equals(remote)) return true;
        }
        return false;
    }
}
