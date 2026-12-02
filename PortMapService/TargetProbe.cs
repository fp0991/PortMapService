using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json.Serialization;

namespace PortMapService;

internal static class TargetProbe
{
    public const int BatchSize = 8;

    public static Task<TargetProbeResult[]> RunAsync(MappingRule[] rules, PendingSocketOperations socketOperations,
        CancellationToken requestAborted) =>
        Task.WhenAll(rules.Select(rule => ProbeAsync(rule, socketOperations, requestAborted)));

    private static async Task<TargetProbeResult> ProbeAsync(MappingRule rule, PendingSocketOperations socketOperations,
        CancellationToken requestAborted)
    {
        requestAborted.ThrowIfCancellationRequested();
        var started = Stopwatch.GetTimestamp();
        using var deadline = TargetConnection.StartDeadline(requestAborted);

        string status;
        string? reason = null;
        string? remoteEndpoint = null;
        try
        {
            if (rule.TargetPort is < 1 or > 65535)
                throw new ArgumentOutOfRangeException(nameof(rule.TargetPort));
            var host = rule.TargetHost?.Trim();
            ArgumentException.ThrowIfNullOrWhiteSpace(host);
            if (IPAddress.TryParse(host, out var address))
                host = IpRange.Normalize(address).ToString();
            else if (Uri.CheckHostName(host) != UriHostNameType.Dns)
                throw new ArgumentException("The target must be an IP address or DNS name.");

            using var connection = new Socket(SocketType.Stream, ProtocolType.Tcp);
            var connect = connection.ConnectAsync(host, rule.TargetPort, deadline.Token);
            using (socketOperations.Track(!connect.IsCompleted))
                await connect.ConfigureAwait(false);
            if (connection.RemoteEndPoint is IPEndPoint peer)
                remoteEndpoint = new IPEndPoint(IpRange.Normalize(peer.Address), peer.Port).ToString();
            status = "reachable";
        }
        catch (OperationCanceledException)
        {
            requestAborted.ThrowIfCancellationRequested();
            (status, reason) = deadline.IsCancellationRequested ? ("timeout", "deadlineElapsed") : ("error", "other");
        }
        catch (SocketException error)
        {
            requestAborted.ThrowIfCancellationRequested();
            (status, reason) = error.SocketErrorCode switch
            {
                SocketError.OperationAborted when deadline.IsCancellationRequested => ("timeout", "deadlineElapsed"),
                SocketError.TimedOut => ("timeout", "socketTimeout"),
                SocketError.HostNotFound or SocketError.TryAgain or SocketError.NoRecovery or SocketError.NoData
                    => ("error", "dns"),
                SocketError.ConnectionRefused => ("unreachable", "refused"),
                SocketError.HostUnreachable or SocketError.HostDown or SocketError.NetworkUnreachable
                    or SocketError.NetworkDown => ("unreachable", "noRoute"),
                SocketError.ConnectionAborted or SocketError.ConnectionReset or SocketError.NetworkReset
                    => ("unreachable", "other"),
                _ => ("error", "other")
            };
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or NotSupportedException)
        {
            (status, reason) = ("error", "invalid");
        }

        requestAborted.ThrowIfCancellationRequested();
        return new TargetProbeResult(rule.Id, status, (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds,
            reason, remoteEndpoint, TargetConnection.TimeoutMs);
    }
}

internal sealed class TargetProbeRequest
{
    [JsonRequired]
    public long Revision { get; init; }

    [JsonRequired]
    public int Offset { get; init; }
}

internal sealed record TargetProbeResponse(long Revision, int? NextOffset, int Total, TargetProbeResult[] Results);

internal sealed record TargetProbeResult(string Id, string Status, long ElapsedMs, string? Reason,
    string? RemoteEndpoint, int TimeoutMs);
