using System;
using System.IO;
using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>Reads and writes the save files (JSON in the persistent data folder) and holds the pending load.</summary>
    public static class SaveSystem
    {
        public const int Version = 1;
        public const string AutoSlot = "autosave";
        public const int ManualSlots = 3;

        // the save that the next GameManager takes (set before the scene is reloaded)
        static SaveData pending;

        public static string FolderPath => Application.persistentDataPath;

        public static string ManualSlot(int number) => $"slot{number}";

        static string PathOf(string slot) => Path.Combine(Application.persistentDataPath, slot + ".json");

        public static bool Exists(string slot) => File.Exists(PathOf(slot));

        /// <summary>Writes through a temporary file, so a crash never leaves a half-written save.</summary>
        public static bool Write(string slot, SaveData data, out string error)
        {
            error = null;

            try
            {
                string path = PathOf(slot);
                string temp = path + ".tmp";

                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                File.Copy(temp, path, true);
                File.Delete(temp);
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                return false;
            }
        }

        /// <summary>The header of a slot, or null when the slot is empty or broken.</summary>
        public static SaveHeader ReadHeader(string slot)
        {
            try
            {
                if (!Exists(slot)) return null;
                return JsonUtility.FromJson<SaveHeader>(File.ReadAllText(PathOf(slot)));
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Reads a whole save. Returns null (and the reason) when it cannot be used.</summary>
        public static SaveData Read(string slot, out string error)
        {
            error = null;

            try
            {
                if (!Exists(slot))
                {
                    error = "The slot is empty.";
                    return null;
                }

                SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathOf(slot)));

                if (data == null || data.state == null)
                {
                    error = "The save file is damaged.";
                    return null;
                }

                if (data.version != Version)
                {
                    error = $"The save is from another version ({data.version}, expected {Version}).";
                    return null;
                }

                return data;
            }
            catch (Exception e)
            {
                error = e.Message;
                return null;
            }
        }

        // ---------- The pending load ----------
        public static void SetPending(SaveData data)
        {
            pending = data;
        }

        public static bool TryTakePending(out SaveData data)
        {
            data = pending;
            pending = null;
            return data != null;
        }
    }
}
