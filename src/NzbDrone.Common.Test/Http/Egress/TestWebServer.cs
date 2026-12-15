using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace NzbDrone.Common.Test.Http.Egress
{
    // A tiny HTTP/1.1 server on 127.0.0.1 for the safe downloader's tests: each request line is
    // recorded, and the handler for its path writes the raw response
    public sealed class TestWebServer : IDisposable
    {
        private readonly TcpListener _listener = new (IPAddress.Loopback, 0);
        private readonly CancellationTokenSource _stop = new ();

        public TestWebServer()
        {
            _listener.Start();
            Task.Run(AcceptAsync);
        }

        public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

        public ConcurrentQueue<string> RequestLines { get; } = new ();

        // Each request's header lines, joined by newlines, in the order of RequestLines
        public ConcurrentQueue<string> RequestHeaders { get; } = new ();

        public Dictionary<string, Func<Stream, Task>> Routes { get; } = new ();

        public static Func<Stream, Task> Respond(string status, string headers, byte[] body = null) => async stream =>
        {
            var head = Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\n{headers}Connection: close\r\n\r\n");
            await stream.WriteAsync(head);

            if (body != null)
            {
                await stream.WriteAsync(body);
            }
        };

        public static Func<Stream, Task> Redirect(string location) => Respond("302 Found", $"Location: {location}\r\nContent-Length: 0\r\n");

        public void Dispose()
        {
            _stop.Cancel();
            _listener.Stop();
        }

        private async Task AcceptAsync()
        {
            while (!_stop.IsCancellationRequested)
            {
                TcpClient client;

                try
                {
                    client = await _listener.AcceptTcpClientAsync();
                }
                catch (Exception)
                {
                    return;
                }

                _ = Task.Run(() => HandleAsync(client));
            }
        }

        private async Task HandleAsync(TcpClient client)
        {
            using (client)
            {
                var stream = client.GetStream();
                var reader = new StreamReader(stream, Encoding.ASCII);
                var requestLine = await reader.ReadLineAsync();

                var headers = new StringBuilder();
                string line;

                while (!string.IsNullOrEmpty(line = await reader.ReadLineAsync()))
                {
                    headers.Append(line).Append('\n');
                }

                if (requestLine == null)
                {
                    return;
                }

                RequestHeaders.Enqueue(headers.ToString());
                RequestLines.Enqueue(requestLine);

                // "GET /path HTTP/1.1", or through a proxy "GET http://host:port/path HTTP/1.1"
                var target = requestLine.Split(' ')[1];
                var path = Uri.TryCreate(target, UriKind.Absolute, out var absolute) ? absolute.AbsolutePath : target;

                try
                {
                    await (Routes.TryGetValue(path, out var route) ? route : Respond("404 Not Found", "Content-Length: 0\r\n"))(stream);
                }
                catch (IOException)
                {
                }
            }
        }
    }
}
