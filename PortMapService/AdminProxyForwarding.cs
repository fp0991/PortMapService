using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.Extensions.Primitives;

namespace PortMapService;

internal sealed class AdminProxyForwarding
{
    private readonly HashSet<IPAddress> _trustedProxies;

    private AdminProxyForwarding(HashSet<IPAddress> trustedProxies) => _trustedProxies = trustedProxies;

    public static AdminProxyForwarding Parse(JsonElement value, string path)
    {
        HashSet<IPAddress> proxies = [];
        if (value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            return new(proxies);

        if (value.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in value.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.String || !IPAddress.TryParse(item.GetString(), out var address))
                    throw InvalidProxies(path);

                address = IpRange.Normalize(address);
                if (!IsPrivatePeer(address))
                    throw InvalidProxies(path);

                proxies.Add(address);
            }
            return new(proxies);
        }

        throw InvalidProxies(path);
    }

    public IPAddress? GetVisitorAddress(HttpContext context)
    {
        if (context.Connection.RemoteIpAddress is not { } peer)
            return null;

        peer = IpRange.Normalize(peer);
        if (!_trustedProxies.Contains(peer))
            return peer;

        var forwarded = Rightmost(context.Request.Headers["X-Forwarded-For"]);
        if (!IPAddress.TryParse(forwarded, out var address))
            return null;

        address = IpRange.Normalize(address);
        return address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any) ? null : address;
    }

    public Uri? GetPublicOrigin(HttpContext context)
    {
        if (context.Connection.RemoteIpAddress is not { } peer || !_trustedProxies.Contains(IpRange.Normalize(peer)))
            return null;

        var scheme = Rightmost(context.Request.Headers["X-Forwarded-Proto"]);
        var host = Rightmost(context.Request.Headers["X-Forwarded-Host"]);
        if (!IsHttpScheme(scheme) || host.IsEmpty || host.ContainsAny(" \t\r\n\\/#?@"))
            return null;

        return TryReadOrigin($"{scheme.ToString()}://{host.ToString()}", out var origin) ? origin : null;
    }

    public static bool MatchesOrigin(HttpRequest request, Uri publicOrigin)
    {
        if (!request.Headers.TryGetValue("Origin", out var origins))
            return true;

        return origins.Count == 1 && TryReadOrigin(origins[0], out var origin)
            && string.Equals(origin.Scheme, publicOrigin.Scheme, StringComparison.OrdinalIgnoreCase)
            && string.Equals(origin.Host, publicOrigin.Host, StringComparison.OrdinalIgnoreCase)
            && origin.Port == publicOrigin.Port;
    }

    private static bool TryReadOrigin(string? value, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Uri? origin)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out origin)
            && IsHttpScheme(origin.Scheme) && origin.Port > 0 && origin.HostNameType != UriHostNameType.Unknown
            && origin.UserInfo.Length == 0 && origin.AbsolutePath == "/"
            && origin.Query.Length == 0 && origin.Fragment.Length == 0;
    }

    private static bool IsHttpScheme(ReadOnlySpan<char> scheme) =>
        scheme.Equals("http", StringComparison.OrdinalIgnoreCase) || scheme.Equals("https", StringComparison.OrdinalIgnoreCase);

    private static ReadOnlySpan<char> Rightmost(StringValues values)
    {
        if (values.Count == 0)
            return default;

        var value = values[^1].AsSpan();
        return value[(value.LastIndexOf(',') + 1)..].Trim();
    }

    private static bool IsPrivatePeer(IPAddress address)
    {
        if (IPAddress.IsLoopback(address) || address.IsIPv6LinkLocal)
            return true;

        Span<byte> bytes = stackalloc byte[16];
        address.TryWriteBytes(bytes, out _);
        if (address.AddressFamily == AddressFamily.InterNetworkV6)
            return (bytes[0] & 0xfe) == 0xfc;

        return bytes[0] == 10 || (bytes[0] == 172 && bytes[1] is >= 16 and <= 31)
            || (bytes[0] == 192 && bytes[1] == 168) || (bytes[0] == 169 && bytes[1] == 254)
            || (bytes[0] == 100 && bytes[1] is >= 64 and <= 127);
    }

    private static InvalidDataException InvalidProxies(string path) =>
        new($"Admin authentication file '{path}': trustedAdminProxies must be an array of private or loopback IP addresses.");
}
