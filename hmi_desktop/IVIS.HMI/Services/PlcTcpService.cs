using System.Globalization;
using System.IO;
using System.Net.Sockets;
using System.Text;

namespace IVIS.HMI.Services;

public sealed class PlcTcpService
{
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 9000;
    public bool Enabled { get; set; } = true;

    public async Task<(bool Sent, string Payload)> SendResultAsync(
        string status,
        double xMm,
        double yMm,
        double angleDeg,
        CancellationToken ct = default)
    {
        var payload = string.Format(
            CultureInfo.InvariantCulture,
            "RESULT,{0},{1:F2},{2:F2},{3:F2}",
            status, xMm, yMm, angleDeg);

        if (!Enabled) return (false, payload);

        try
        {
            using var client = new TcpClient();
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromMilliseconds(400));
            await client.ConnectAsync(Host, Port, timeoutCts.Token);

            await using var stream = client.GetStream();
            var bytes = Encoding.ASCII.GetBytes(payload + "\r\n");
            await stream.WriteAsync(bytes, timeoutCts.Token);
            return (true, payload);
        }
        catch
        {
            // PLC simulator offline; never block vision inspection
            return (false, payload);
        }
    }
}
