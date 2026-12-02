using System.Net;
using System.Net.NetworkInformation;

namespace PortMapService;

internal sealed class HostListenAddresses
{
    private readonly object _gate = new();
    private string[] _addresses = [IPAddress.Any.ToString(), IPAddress.Loopback.ToString()];
    private long _nextRefresh = long.MinValue;

    public string[] Read()
    {
        lock (_gate)
        {
            if (Environment.TickCount64 < _nextRefresh)
                return _addresses;

            _nextRefresh = Environment.TickCount64 + 15_000;
            try
            {
                var addresses = new SortedSet<string>(StringComparer.Ordinal) { IPAddress.Loopback.ToString() };
                foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
                {
                    try
                    {
                        foreach (var item in adapter.GetIPProperties().UnicastAddresses)
                        {
                            var address = IpRange.Normalize(item.Address);
                            if (!address.Equals(IPAddress.Any) && !address.Equals(IPAddress.IPv6Any))
                                addresses.Add(address.ToString());
                        }
                    }
                    catch (NetworkInformationException)
                    {
                        // An adapter can disappear while its addresses are being read.
                    }
                }

                _addresses = [IPAddress.Any.ToString(), .. addresses];
            }
            catch (Exception error) when (error is NetworkInformationException or PlatformNotSupportedException)
            {
                // Keep the last inventory when the platform cannot enumerate interfaces.
            }

            return _addresses;
        }
    }
}
