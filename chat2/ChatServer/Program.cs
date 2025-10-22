using System.Net;
using System.Net.Sockets;
using System.Text;

var clients = new List<TcpClient>();
var listener = new TcpListener(IPAddress.Any, 5000);
listener.Start();
Console.WriteLine("Chat server started on port 5000...");

_ = AcceptLoop();

Console.WriteLine("Press Ctrl+C to stop the server.");
await Task.Delay(-1);

async Task AcceptLoop()
{
	while (true)
	{
		var client = await listener.AcceptTcpClientAsync();
		lock (clients)
		{
			clients.Add(client);
		}
		Console.WriteLine($"Client connected: {client.Client.RemoteEndPoint}");
		_ = HandleClientAsync(client);
	}
}

async Task HandleClientAsync(TcpClient client)
{
	var stream = client.GetStream();
	var buffer = new byte[4096];
	try
	{
		while (true)
		{
			int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
			if (bytesRead == 0)
			{
				break; // client disconnected
			}
			var message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
			Console.WriteLine($"[{client.Client.RemoteEndPoint}] {message.TrimEnd()} ");
			await BroadcastAsync(message, client);
		}
	}
	catch (Exception ex)
	{
		Console.WriteLine($"Error with client {client.Client.RemoteEndPoint}: {ex.Message}");
	}
	finally
	{
		lock (clients)
		{
			clients.Remove(client);
		}
		client.Close();
		Console.WriteLine($"Client disconnected: {client.Client.RemoteEndPoint}");
	}
}

async Task BroadcastAsync(string message, TcpClient sender)
{
	byte[] data = Encoding.UTF8.GetBytes(message);
	List<TcpClient> targets;
	lock (clients)
	{
		targets = clients.Where(c => c != sender).ToList();
	}
	foreach (var c in targets)
	{
		try
		{
			await c.GetStream().WriteAsync(data, 0, data.Length);
		}
		catch
		{
			// drop unreachable client
			lock (clients)
			{
				clients.Remove(c);
			}
		}
	}
}
