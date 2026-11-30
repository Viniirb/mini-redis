using System.Net;
using System.Net.Sockets;

namespace MiniRedis.Server;

public class Server(int port)
{
        public async Task RunAsync(CancellationToken cancellationToken)
        {
                var listener = new TcpListener(IPAddress.Loopback, port);
                listener.Start();
                Console.WriteLine($"Escutando na porta:{port}");

                try
                {
                        while (!cancellationToken.IsCancellationRequested)
                        {
                                var client = await listener.AcceptTcpClientAsync(cancellationToken);
                                client.NoDelay = true;
                                _ = ProvideServiceSafalyAsync(client, cancellationToken);
                        }
                }
                catch (OperationCanceledException ex)
                {
                        Console.WriteLine(ex);
                }
                finally
                {
                        listener.Stop();
                }
        }

        #region Private methods
        private async Task ProvideServiceSafalyAsync(TcpClient client, CancellationToken cancellationToken)
        {
                try
                {
                        using (client)
                                await AnswerAsync(client, cancellationToken);
                }
                catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException)
                {
                        Console.WriteLine(ex);
                }
                catch (Exception e)
                {
                        Console.Error.WriteLine($"Erro na conexão:{e.Message}");
                }
        }

        private static async Task AnswerAsync(TcpClient client, CancellationToken cancellationToken)
        {
                var stream = client.GetStream();
                var buffer = new byte[4096];
                var pong = "+PONG\r\n"u8.ToArray();

                while (true)
                {
                        var read = await stream.ReadAsync(buffer, cancellationToken);
                        if (read == 0) return;
                        await stream.WriteAsync(pong, cancellationToken);
                }
        }
        
        #endregion
}
