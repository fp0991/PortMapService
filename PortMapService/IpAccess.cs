using System.Buffers.Binary;
using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace PortMapService;

internal sealed class IpAccess(IpRange[] globalAllow, IpRange[] globalDeny, IpRange[] allow, IpRange[] deny)
{
    public bool Allows(IPAddress address, out bool trusted)
    {
        address = IpRange.Normalize(address);
        var family = address.AddressFamily;
        var value = IpRange.GetValue(address);
        trusted = false;
        if (Contains(globalDeny, family, value) || Contains(deny, family, value))
            return false;

        trusted = Contains(globalAllow, family, value) || Contains(allow, family, value);
        return trusted || allow.Length == 0;
    }

    private static bool Contains(IpRange[] ranges, AddressFamily family, UInt128 value)
    {
        foreach (var range in ranges)
        {
            if (range.Family == family && value >= range.First && value <= range.Last)
                return true;
        }
        return false;
    }
}

internal readonly record struct IpRange(AddressFamily Family, UInt128 First, UInt128 Last)
{
    public static IpRange[] ParseAll(string[]? entries, string field, string? diagnosticField = null)
    {
        if (entries is null)
            throw new AdminValidationException($"{diagnosticField ?? field} must be an array.", new("errorArray", field));

        var ranges = new IpRange[entries.Length];
        for (var i = 0; i < entries.Length; i++)
        {
            if (!TryParse(entries[i], out ranges[i]))
                throw new AdminValidationException($"{diagnosticField ?? field}[{i}] is not a valid IP address, CIDR or inclusive IP range.",
                    new("errorIpList", FormattableString.Invariant($"{field}[{i}]")));
        }
        return ranges;
    }

    public static IPAddress Normalize(IPAddress address) =>
        address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;

    public static UInt128 GetValue(IPAddress address)
    {
        Span<byte> bytes = stackalloc byte[16];
        address.TryWriteBytes(bytes, out var length);
        return length == 4
            ? BinaryPrimitives.ReadUInt32BigEndian(bytes)
            : BinaryPrimitives.ReadUInt128BigEndian(bytes);
    }

    private static bool TryParse(string? entry, out IpRange range)
    {
        range = default;
        var text = entry.AsSpan().Trim();
        var separator = text.IndexOfAny('/', '-');
        if (!TryParseAddress(separator < 0 ? text : text[..separator], out var address))
            return false;

        var normalized = Normalize(address);
        var family = normalized.AddressFamily;
        var value = GetValue(normalized);
        if (separator < 0)
        {
            range = new(family, value, value);
            return true;
        }

        var rest = text[(separator + 1)..].Trim();
        if (text[separator] == '-')
        {
            if (!TryParseAddress(rest, out var endAddress))
                return false;
            var end = Normalize(endAddress);
            var last = GetValue(end);
            if (end.AddressFamily != family || last < value)
                return false;

            range = new(family, value, last);
            return true;
        }

        if (!int.TryParse(rest, NumberStyles.None, CultureInfo.InvariantCulture, out var prefix))
            return false;
        if (address.IsIPv4MappedToIPv6)
            prefix -= 96;
        var bits = family == AddressFamily.InterNetwork ? 32 : 128;
        if (prefix < 0 || prefix > bits)
            return false;

        var max = bits == 32 ? uint.MaxValue : UInt128.MaxValue;
        var hostMask = prefix == bits ? UInt128.Zero : max >> prefix;
        range = new(family, value & ~hostMask, value | hostMask);
        return true;
    }

    private static bool TryParseAddress(ReadOnlySpan<char> text, out IPAddress address)
    {
        if (IPAddress.TryParse(text.Trim(), out var parsed)
            && (parsed.AddressFamily != AddressFamily.InterNetworkV6 || parsed.ScopeId == 0))
        {
            address = parsed;
            return true;
        }
        address = IPAddress.None;
        return false;
    }
}

internal sealed class ConnectionRate
{
    private const int MaxTrackedAddresses = 4096;
    private const long WindowMilliseconds = 120_000;
    private readonly Dictionary<IPAddress, Entry> _entries = [];
    private long _nextCleanup;

    public bool Allows(IPAddress address, int limit, double banMinutes)
    {
        if (limit == 0)
            return true;

        var now = Environment.TickCount64;
        if (now >= _nextCleanup)
        {
            foreach (var (key, entry) in _entries)
            {
                if (now >= entry.Expires)
                    _entries.Remove(key);
            }
            _nextCleanup = now + 1000;
        }

        if (_entries.TryGetValue(address, out var current) && now < current.Expires)
        {
            if (current.Banned)
                return false;
            if (current.Count >= limit)
            {
                var duration = (long)Math.Ceiling(banMinutes * 60_000);
                _entries[address] = new(0, now + duration, Banned: true);
                return false;
            }

            _entries[address] = current with { Count = current.Count + 1 };
            return true;
        }

        if (!_entries.ContainsKey(address) && _entries.Count >= MaxTrackedAddresses)
            return false;

        _entries[address] = new(1, now + WindowMilliseconds, Banned: false);
        return true;
    }

    private readonly record struct Entry(int Count, long Expires, bool Banned);
}
