using UnityEngine;
using TMPro;

namespace _3DRPGPrototype
{
    /// <summary>
    /// Displays a large name label above a building.
    /// - The label is automatically placed above the highest point of the roof.
    /// - It always faces the camera, so it is readable from any side.
    /// - It grows with distance, so it stays readable from far away.
    /// Add this component to the building's root object (e.g. "Demirci") and set "Label Text".
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class BuildingLabel : MonoBehaviour
    {
        [Header("Text")]
        public string labelText = "Building Name";
        public Color textColor = new Color(1f, 0.85f, 0.3f);
        public Color outlineColor = Color.black;
        public float fontSize = 20f;
        [Range(0f, 0.5f)] public float outlineWidth = 0.25f;

        [Header("Placement")]
        [Tooltip("How many meters above the highest point of the roof the label should be")]
        public float heightAboveRoof = 1.5f;

        [Header("Distance Visibility")]
        [Tooltip("Make the label grow as the camera moves away")]
        public bool growWithDistance = true;
        [Tooltip("Up to this distance the label keeps its normal size")]
        public float referenceDistance = 30f;
        [Tooltip("Maximum scale multiplier for the label")]
        public float maxScale = 4f;
        [Tooltip("Hide the label when the camera is closer than this (0 = never hide)")]
        public float hideCloserThan = 0f;

        const string LabelObjectName = "BuildingLabel_Text";
        const string OutlineKeyword = "OUTLINE_ON";
        static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");
        static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");

        /// <summary>True during the night animation: no name is shown above any building.</summary>
        public static bool HideAll { get; set; }

        TextMeshPro labelMesh;
        Material labelMaterial;     // this label's own copy of the font material, never saved into the scene

        void OnEnable()
        {
            Setup();
        }

        void OnValidate()
        {
            if (labelMesh != null) ApplySettings();
        }

        void OnDestroy()
        {
            if (labelMaterial == null) return;

            if (Application.isPlaying) Destroy(labelMaterial);
            else DestroyImmediate(labelMaterial);
        }

        /// <summary>
        /// Finds or creates the child object that holds the TextMeshPro label.
        /// </summary>
        void Setup()
        {
            Transform labelTransform = transform.Find(LabelObjectName);
            if (labelTransform == null)
            {
                GameObject labelObject = new GameObject(LabelObjectName);
                labelObject.transform.SetParent(transform, false);
                labelTransform = labelObject.transform;
            }

            labelMesh = labelTransform.GetComponent<TextMeshPro>();
            if (labelMesh == null) labelMesh = labelTransform.gameObject.AddComponent<TextMeshPro>();

            ApplySettings();
            PlaceAboveRoof();
        }

        /// <summary>
        /// Copies the Inspector values to the TextMeshPro component.
        /// </summary>
        void ApplySettings()
        {
            labelMesh.text = labelText;
            labelMesh.fontSize = fontSize;
            labelMesh.color = textColor;
            labelMesh.fontStyle = FontStyles.Bold;
            labelMesh.alignment = TextAlignmentOptions.Center;
            labelMesh.rectTransform.sizeDelta = new Vector2(60f, 10f);
            ApplyOutline();
        }

        /// <summary>
        /// Sets the outline on this label's own material.
        /// TextMeshPro's outlineWidth and outlineColor setters are not used here, because they call
        /// renderer.material, which leaks a new material into the scene in edit mode.
        /// </summary>
        void ApplyOutline()
        {
            if (labelMesh.font == null || labelMesh.font.material == null) return;

            Material source = labelMesh.font.material;

            if (labelMaterial == null)
            {
                labelMaterial = new Material(source)
                {
                    name = "BuildingLabel Material",
                    hideFlags = HideFlags.HideAndDontSave
                };
            }
            else
            {
                labelMaterial.CopyPropertiesFromMaterial(source);
            }

            labelMaterial.SetFloat(OutlineWidthId, outlineWidth);
            labelMaterial.SetColor(OutlineColorId, outlineColor);

            if (outlineWidth > 0f) labelMaterial.EnableKeyword(OutlineKeyword);
            else labelMaterial.DisableKeyword(OutlineKeyword);

            labelMesh.fontSharedMaterial = labelMaterial;
            labelMesh.UpdateMeshPadding();
        }

        /// <summary>
        /// Calculates the combined bounds of the building's renderers
        /// and places the label above the top center.
        /// </summary>
        void PlaceAboveRoof()
        {
            bool hasBounds = false;
            Bounds buildingBounds = new Bounds(transform.position, Vector3.zero);

            foreach (Renderer rend in GetComponentsInChildren<Renderer>())
            {
                if (rend.transform == labelMesh.transform) continue;

                if (!hasBounds)
                {
                    buildingBounds = rend.bounds;
                    hasBounds = true;
                }
                else
                {
                    buildingBounds.Encapsulate(rend.bounds);
                }
            }

            labelMesh.transform.position = new Vector3(
                buildingBounds.center.x,
                buildingBounds.max.y + heightAboveRoof,
                buildingBounds.center.z);
        }

        void LateUpdate()
        {
            if (labelMesh == null)
            {
                Setup();
                return;
            }

            Camera cam = Camera.main;
            if (cam == null) return;

            // Match the camera's rotation so the text always reads straight on screen
            labelMesh.transform.rotation = cam.transform.rotation;

            float distance = Vector3.Distance(cam.transform.position, labelMesh.transform.position);

            float scale = 1f;
            if (growWithDistance && referenceDistance > 0f)
                scale = Mathf.Clamp(distance / referenceDistance, 1f, maxScale);

            // Compensate for the building's own scale so the label size stays consistent
            float parentScale = transform.lossyScale.x == 0f ? 1f : transform.lossyScale.x;
            labelMesh.transform.localScale = Vector3.one * (scale / parentScale);

            labelMesh.enabled = !HideAll && (hideCloserThan <= 0f || distance > hideCloserThan);
        }
    }
}
