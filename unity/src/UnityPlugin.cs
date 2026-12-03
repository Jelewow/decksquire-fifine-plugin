using System;
using System.Threading.Tasks;

namespace FifineTools.UnityControls
{
    internal static class UnityPlugin
    {
        internal static async Task RunAsync(StreamDockConnection connection, string actionPrefix,
            Func<Task<DockEvent>> receiveAsync)
        {
            DockEvent message;
            while ((message = await receiveAsync()) != null)
            {
                if (message.Name != "keyDown" || string.IsNullOrEmpty(message.Context) ||
                    message.Action == null || !message.Action.StartsWith(actionPrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                UnityCommand command;
                switch (message.Action.Substring(actionPrefix.Length))
                {
                    case "play": command = UnityCommand.TogglePlay; break;
                    case "pause": command = UnityCommand.TogglePause; break;
                    case "step": command = UnityCommand.Step; break;
                    default: continue;
                }

                bool accepted = await UnityClient.TryExecuteAsync(command);
                await connection.SendAsync(new
                {
                    @event = accepted ? "showOk" : "showAlert",
                    context = message.Context
                });
            }
        }
    }
}
