using System;
using UnityEngine;

namespace _3DRPGPrototype
{
    public enum MessageKind { Info, Success, Warning}

    /// <summary>
    /// A static message bus: any system calls Show, the UI (MessageFeed) displays it.
    /// Systems do not know the UI, and the UI does not know the systems.
    /// </summary>
    public static class GameMessages
    {
        public static event Action<string, MessageKind> OnMessage;

        /// <summary>
        /// When set, the messages go only here and not to the feed (used to collect the night raid report
        /// without spoiling the night animation). Always restore the previous value.
        /// </summary>
        public static Action<string, MessageKind> Interceptor;

        public static void Show(string text, MessageKind kind = MessageKind.Info)
        {
            if (Interceptor != null)
            {
                Interceptor(text, kind);
                return;
            }

            OnMessage?.Invoke(text, kind);
        }
    }
}
