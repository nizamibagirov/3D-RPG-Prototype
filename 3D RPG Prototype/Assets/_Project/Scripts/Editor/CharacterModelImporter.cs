using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace _3DRPGPrototype.EditorTools
{
    /// <summary>Adds CharacterMotion to every model in the Village/Characters folder while Unity imports it.</summary>
    public class CharacterModelImporter : AssetPostprocessor
    {
        const string Folder = "/Village/Characters/";
        const string SpeedKey = "walkSpeed=";

        public override uint GetVersion()
        {
            return 1;
        }

        void OnPostprocessModel(GameObject model)
        {
            if (!assetPath.Contains(Folder)) return;

            CharacterMotion motion = model.GetComponent<CharacterMotion>();
            if (motion == null) motion = model.AddComponent<CharacterMotion>();

            string data = assetImporter.userData;
            if (!string.IsNullOrEmpty(data) && data.StartsWith(SpeedKey) &&
                float.TryParse(data.Substring(SpeedKey.Length), NumberStyles.Float, CultureInfo.InvariantCulture, out float walkSpeed))
            {
                motion.naturalWalkSpeed = walkSpeed;
            }
        }
    }
}
