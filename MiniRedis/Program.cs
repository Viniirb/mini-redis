using MiniRedis.Server;

using var cts = new CancellationTokenSource();
Console.CancelKeyPress +=(_, e) =>
{
    e.Cancel = true; cts.Cancel();
    
};

await new Server(6379).RunAsync(cts.Token);