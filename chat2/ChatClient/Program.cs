using System.Net.Sockets;
using System.Text;

Console.Write("Server IP (default 127.0.0.1): ");
var ip = Console.ReadLine();
if (string.IsNullOrWhiteSpace(ip)) ip = "127.0.0.1";

using var client = new TcpClient();
await client.ConnectAsync(ip, 5000);
Console.WriteLine("Connected. Type messages and press Enter. Ctrl+C to exit.");

var cts = new CancellationTokenSource();
var receiveTask = Task.Run(() => ReceiveLoop(client, cts.Token));

while (true)
{
	var line = Console.ReadLine();
	if (line is null) break;
	var bytes = Encoding.UTF8.GetBytes(line + "\n");
	await client.GetStream().WriteAsync(bytes, 0, bytes.Length);
}

cts.Cancel();
await receiveTask;

static async Task ReceiveLoop(TcpClient client, CancellationToken cancellationToken)
{
	var buffer = new byte[4096];
	var stream = client.GetStream();
	try
	{
		while (!cancellationToken.IsCancellationRequested)
		{
			if (!client.Connected) break;
			if (!stream.DataAvailable)
			{
				await Task.Delay(50, cancellationToken);
				continue;
			}
			int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
			if (bytesRead == 0) break;
			var message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
			Console.Write(message);
		}
	}
	catch (OperationCanceledException)
	{
		// expected on shutdown
	}
}
