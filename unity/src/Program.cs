using FifineTools;

namespace FifineTools.UnityControls
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            return StreamDockConnection.Run(args, connection => UnityPlugin.RunAsync(
                connection, "local.fifine.unitycontrols.", connection.ReceiveAsync));
        }
    }
}
