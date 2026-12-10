using UnityEngine;

namespace _3DRPGPrototype
{
    /// <summary>
    /// Moves the sun (a directional light) and darkens the ambient light and the sky with the time of day.
    /// Morning 6:00, the day goes 6:00 -> 18:00, evening 19:00, night 21:00. The night animation overrides the hour.
    /// </summary>
    public class SunController : MonoBehaviour
    {
        [SerializeField] Light sun;
        [SerializeField, Range(20f, 90f)] float noonElevation = 60f;
        [SerializeField, Min(0f)] float nightSunIntensity = 0.08f;
        [SerializeField, Range(0f, 1f)] float nightAmbient = 0.25f;
        [SerializeField, Range(0f, 1f)] float nightSkyExposure = 0.15f;
        [SerializeField] Color sunsetColor = new Color(1f, 0.6f, 0.35f);
        [SerializeField, Min(0.5f)] float smoothing = 4f;

        GameManager game;
        DayCycleManager cycle;

        float baseYaw;
        float dayIntensity;
        Color dayColor;
        float dayAmbient;
        float daySkyExposure = 1f;
        Material skyInstance;
        float hourOverride = -1f;
        bool snap = true;

        private void Start()
        {
            game = GetComponent<GameManager>();
            cycle = GetComponent<DayCycleManager>();

            if (sun == null) sun = RenderSettings.sun;
            if (sun == null)
            {
                foreach (Light candidate in FindObjectsByType<Light>())
                {
                    if (candidate.type == LightType.Directional) { sun = candidate; break; }
                }
            }

            if (sun == null)
            {
                Debug.LogError("SunController: there is no directional light.");
                enabled = false;
                return;
            }

            baseYaw = sun.transform.eulerAngles.y;
            dayIntensity = sun.intensity;
            dayColor = sun.color;
            dayAmbient = RenderSettings.ambientIntensity;

            // work on a copy of the skybox, so the asset in the project is never changed
            Material sky = RenderSettings.skybox;
            if (sky != null && sky.HasProperty("_Exposure"))
            {
                skyInstance = new Material(sky);
                daySkyExposure = skyInstance.GetFloat("_Exposure");
                RenderSettings.skybox = skyInstance;
            }
        }

        private void OnDestroy()
        {
            if (skyInstance != null) Destroy(skyInstance);
            if (sun != null) RenderSettings.ambientIntensity = dayAmbient;
        }

        public void SetHourOverride(float hour) { hourOverride = hour; }
        public void ClearHourOverride() { hourOverride = -1f; }

        float CurrentHour()
        {
            if (hourOverride >= 0f) return hourOverride;

            switch (game.State.phase)
            {
                case Phase.Morning:
                    return 6f;

                case Phase.Day:
                    GameClock clock = cycle != null ? cycle.Clock : null;
                    float progress = clock != null && clock.IsTimed ? Mathf.Clamp01(clock.Elapsed / clock.Duration) : 0f;
                    return 6f + 12f * progress;

                case Phase.Evening:
                    return 19f;

                default:
                    return 21f;
            }
        }

        void Update()
        {
            if (game == null || game.State == null) return;

            float hour = CurrentHour();
            if (hour < 6f) hour += 24f;                 // the day of the sun is 6:00 .. 30:00

            // elevation above the horizon: positive at day, negative at night
            float elevation = noonElevation * Mathf.Sin((hour - 6f) / 12f * Mathf.PI);
            float daylight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-6f, 14f, elevation));
            float warmth = 1f - Mathf.InverseLerp(0f, 30f, Mathf.Max(0f, elevation));
            if (elevation < 0f) warmth = 0f;

            Quaternion rotation = Quaternion.Euler(Mathf.Max(elevation, 10f), baseYaw + (hour - 12f) * 8f, 0f);
            float intensity = Mathf.Lerp(nightSunIntensity, dayIntensity, daylight);
            Color color = Color.Lerp(dayColor, sunsetColor, warmth * 0.7f);
            float ambient = Mathf.Lerp(nightAmbient * dayAmbient, dayAmbient, daylight);
            float exposure = Mathf.Lerp(nightSkyExposure * daySkyExposure, daySkyExposure, daylight);

            float f = snap ? 1f : 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
            snap = false;

            sun.transform.rotation = Quaternion.Slerp(sun.transform.rotation, rotation, f);
            sun.intensity = Mathf.Lerp(sun.intensity, intensity, f);
            sun.color = Color.Lerp(sun.color, color, f);
            RenderSettings.ambientIntensity = Mathf.Lerp(RenderSettings.ambientIntensity, ambient, f);

            if (skyInstance != null)
                skyInstance.SetFloat("_Exposure", Mathf.Lerp(skyInstance.GetFloat("_Exposure"), exposure, f));
        }
    }
}
