using System.Globalization;
using System.Net;

namespace PortMapService;

internal sealed class ClientEndpointLookup(ClientEndpointRegistry registry)
{
    public const string Path = "/api/clientendpoint";

    public Task Handle(HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!HttpMethods.IsGet(context.Request.Method) || context.Request.Path != Path)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return Task.CompletedTask;
        }

        var query = context.Request.Query;
        if (!query.TryGetValue("ip", out var ip) || ip.Count != 1 || !IPAddress.TryParse(ip[0], out var address)
            || !query.TryGetValue("port", out var portValue) || portValue.Count != 1
            || !int.TryParse(portValue[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var port)
            || port is < 1 or > 65535)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return context.Response.WriteAsJsonAsync(new ApiError("ip must be a valid address and port must be 1-65535"),
                PortMapJsonContext.Default.ApiError, contentType: null, cancellationToken: context.RequestAborted);
        }

        var result = registry.TryGet(address, port, out var client) && client is not null
            ? new ClientEndpointResponse(true, IpRange.Normalize(client.Address).ToString(), client.Port)
            : new ClientEndpointResponse(false, null, 0);
        return context.Response.WriteAsJsonAsync(result, PortMapJsonContext.Default.ClientEndpointResponse,
            contentType: null, cancellationToken: context.RequestAborted);
    }
}

internal sealed record ClientEndpointResponse(bool Found, string? Ip, int Port);
