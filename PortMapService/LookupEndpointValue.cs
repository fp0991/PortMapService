using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net;

namespace PortMapService;

internal static class LookupEndpointValue
{
    public static bool TryParse(string? value, [NotNullWhen(true)] out IPEndPoint? endpoint)
    {
        endpoint = null;
        var text = value.AsSpan().Trim();
        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var port))
        {
            if (port is < 1 or > 65535)
                return false;
            endpoint = new IPEndPoint(IPAddress.Any, port);
            return true;
        }

        if (!IPEndPoint.TryParse(text, out var parsed) || parsed.Port is < 1 or > 65535)
            return false;
        endpoint = new IPEndPoint(IpRange.Normalize(parsed.Address), parsed.Port);
        return true;
    }
}
