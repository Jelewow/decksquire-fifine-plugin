using System;
using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using FifineMicMute;
using FifineTools.Battery;
using FifineTools.UnityControls;

namespace FifineTools.DeckSquire
{
    internal static class Program
    {
        private const string BatteryPrefix = "local.fifine.micmute.battery.";
        private const string UnityPrefix = "local.fifine.micmute.unity.";

        private static int Main(string[] args)
        {
            return StreamDockConnection.Run(args, RunAsync);
        }

        private static async Task RunAsync(StreamDockConnection connection)
        {
            using (var shutdown = new CancellationTokenSource())
            {
                var windowsEvents = new ActionInbox(shutdown.Token);
                var batteryEvents = new ActionInbox(shutdown.Token);
                var unityEvents = new ActionInbox(shutdown.Token);
                var windows = new DockPlugin(connection, new WindowsMicrophone(), new WindowsPlayback(),
                    AppDomain.CurrentDomain.BaseDirectory);
                var battery = new BatteryPlugin(connection, BatteryPrefix);

                // Keep battery reads and Unity replies from delaying the Windows keys.
                var workers = new[]
                {
                    windows.RunAsync(windowsEvents.ReceiveAsync),
                    battery.RunAsync(batteryEvents.ReceiveAsync),
                    UnityPlugin.RunAsync(connection, UnityPrefix, unityEvents.ReceiveAsync)
                };
                Task finishedWorker = Task.WhenAny(workers);
                ExceptionDispatchInfo connectionError = null;
                try
                {
                    Task<DockEvent> incoming = connection.ReceiveAsync();
                    while (await Task.WhenAny(incoming, finishedWorker) == incoming)
                    {
                        DockEvent message = await incoming;
                        if (message == null)
                        {
                            break;
                        }
                        if (message.Action != null)
                        {
                            if (message.Action.StartsWith(BatteryPrefix, StringComparison.Ordinal))
                            {
                                batteryEvents.Post(message);
                            }
                            else if (message.Action.StartsWith(UnityPrefix, StringComparison.Ordinal))
                            {
                                unityEvents.Post(message);
                            }
                            else
                            {
                                windowsEvents.Post(message);
                            }
                        }
                        incoming = connection.ReceiveAsync();
                    }
                }
                catch (Exception error)
                {
                    connectionError = ExceptionDispatchInfo.Capture(error);
                }
                finally
                {
                    shutdown.Cancel();
                }
                await Task.WhenAll(workers);
                if (connectionError != null)
                {
                    connectionError.Throw();
                }
            }
        }

        private sealed class ActionInbox
        {
            private readonly ConcurrentQueue<DockEvent> pending = new ConcurrentQueue<DockEvent>();
            private readonly SemaphoreSlim available = new SemaphoreSlim(0);
            private readonly CancellationToken shutdown;

            internal ActionInbox(CancellationToken shutdown)
            {
                this.shutdown = shutdown;
            }

            internal void Post(DockEvent message)
            {
                pending.Enqueue(message);
                available.Release();
            }

            internal async Task<DockEvent> ReceiveAsync()
            {
                try
                {
                    await available.WaitAsync(shutdown);
                    DockEvent message;
                    return !shutdown.IsCancellationRequested && pending.TryDequeue(out message) ? message : null;
                }
                catch (OperationCanceledException)
                {
                    return null;
                }
            }
        }
    }
}
