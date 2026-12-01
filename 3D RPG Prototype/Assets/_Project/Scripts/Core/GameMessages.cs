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

        public static void Show(string text, MessageKind kind = MessageKind.Info)
        {
            OnMessage?.Invoke(text, kind);
        }
    }
}
