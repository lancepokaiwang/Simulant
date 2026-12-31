namespace Simulant.Core
{
    /// <summary>聊天訊息改寫進檢查日誌。</summary>
    internal static class GameChat
    {
        public static void SendEcho(string text, bool playSound = false) => SendCommand(text);
        public static void SendEcho(string text, int soundEffect) => SendCommand(text);
        public static void SendCommand(string command) => PluginLog.Sink?.Invoke(LogType.Verbose, "聊天：" + command);
    }
}
