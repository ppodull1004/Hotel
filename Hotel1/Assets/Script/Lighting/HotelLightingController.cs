using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Hotel1.Lighting
{
    /// <summary>
    /// Centralized runtime lighting control rig for PHASE E horror events, elevator dimming, and room focus accents.
    /// Keeps designated event lights Realtime while static architectural lighting uses Baked/Mixed GI.
    /// </summary>
    public sealed class HotelLightingController : MonoBehaviour
    {
        [Serializable]
        public sealed class LightGroupEntry
        {
            public string groupId;
            public Light[] lights;
        }

        public static HotelLightingController Instance { get; private set; }

        [SerializeField] private LightGroupEntry[] lightGroups = Array.Empty<LightGroupEntry>();
        [SerializeField] private Light room404SafeAccentLight;
        [SerializeField] private Light room404CurtainEventLight;
        [SerializeField] private Light[] elevatorCabLights = new Light[4];

        private readonly Dictionary<Light, float> _baseIntensities = new Dictionary<Light, float>();
        private readonly Dictionary<Light, Color> _baseColors = new Dictionary<Light, Color>();
        private readonly Dictionary<string, Coroutine> _activeFlickers = new Dictionary<string, Coroutine>();

        public Light Room404SafeAccentLight => room404SafeAccentLight;
        public Light Room404CurtainEventLight => room404CurtainEventLight;
        public IReadOnlyList<LightGroupEntry> LightGroups => lightGroups;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            CacheBaseStates();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void CacheBaseStates()
        {
            _baseIntensities.Clear();
            _baseColors.Clear();
            if (lightGroups != null)
            {
                foreach (var g in lightGroups)
                {
                    if (g?.lights == null) continue;
                    foreach (var l in g.lights) CacheLight(l);
                }
            }
            CacheLight(room404SafeAccentLight);
            CacheLight(room404CurtainEventLight);
            if (elevatorCabLights != null)
            {
                foreach (var l in elevatorCabLights) CacheLight(l);
            }
        }

        private void CacheLight(Light l)
        {
            if (l == null || _baseIntensities.ContainsKey(l)) return;
            _baseIntensities[l] = l.intensity;
            _baseColors[l] = l.color;
        }

        public bool SetGroupIntensity(string groupId, float multiplier)
        {
            var entry = FindGroup(groupId);
            if (entry?.lights == null) return false;
            float m = Mathf.Max(0f, multiplier);
            foreach (var l in entry.lights)
            {
                if (l == null) continue;
                CacheLight(l);
                l.intensity = _baseIntensities[l] * m;
            }
            return true;
        }

        public bool TriggerFlicker(string groupId, float durationSeconds = 1.6f, float minMultiplier = 0.15f)
        {
            var entry = FindGroup(groupId);
            if (entry?.lights == null || entry.lights.Length == 0) return false;
            if (_activeFlickers.TryGetValue(groupId, out Coroutine prev) && prev != null)
            {
                StopCoroutine(prev);
            }
            _activeFlickers[groupId] = StartCoroutine(FlickerRoutine(groupId, entry.lights, durationSeconds, minMultiplier));
            return true;
        }

        public void SetElevatorDim(int floorIndex1Based, bool dimmed)
        {
            int idx = floorIndex1Based - 1;
            if (elevatorCabLights == null || idx < 0 || idx >= elevatorCabLights.Length) return;
            var l = elevatorCabLights[idx];
            if (l == null) return;
            CacheLight(l);
            l.intensity = _baseIntensities[l] * (dimmed ? 0.30f : 1.0f);
        }

        public void SetRoom404CurtainLight(float intensity, Color? colorOverride = null)
        {
            if (room404CurtainEventLight == null) return;
            CacheLight(room404CurtainEventLight);
            room404CurtainEventLight.intensity = Mathf.Max(0f, intensity);
            room404CurtainEventLight.color = colorOverride ?? _baseColors[room404CurtainEventLight];
        }

        public void ResetAllLights()
        {
            foreach (var kv in _activeFlickers)
            {
                if (kv.Value != null) StopCoroutine(kv.Value);
            }
            _activeFlickers.Clear();
            foreach (var kv in _baseIntensities)
            {
                if (kv.Key == null) continue;
                kv.Key.intensity = kv.Value;
                if (_baseColors.TryGetValue(kv.Key, out Color col)) kv.Key.color = col;
            }
        }

        private LightGroupEntry FindGroup(string groupId)
        {
            if (lightGroups == null || string.IsNullOrEmpty(groupId)) return null;
            foreach (var g in lightGroups)
            {
                if (g != null && string.Equals(g.groupId, groupId, StringComparison.OrdinalIgnoreCase))
                    return g;
            }
            return null;
        }

        private IEnumerator FlickerRoutine(string groupId, Light[] lights, float duration, float minMult)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float mult = UnityEngine.Random.value < 0.35f ? minMult : UnityEngine.Random.Range(0.55f, 1.05f);
                foreach (var l in lights)
                {
                    if (l == null) continue;
                    CacheLight(l);
                    l.intensity = _baseIntensities[l] * mult;
                }
                float step = UnityEngine.Random.Range(0.05f, 0.14f);
                elapsed += step;
                yield return new WaitForSeconds(step);
            }
            foreach (var l in lights)
            {
                if (l == null) continue;
                if (_baseIntensities.TryGetValue(l, out float baseInt)) l.intensity = baseInt;
            }
            _activeFlickers.Remove(groupId);
        }

#if UNITY_EDITOR
        public void EditorConfigure(LightGroupEntry[] groups, Light safeAccent, Light curtainEvent, Light[] elevLights)
        {
            lightGroups = groups;
            room404SafeAccentLight = safeAccent;
            room404CurtainEventLight = curtainEvent;
            elevatorCabLights = elevLights;
        }
#endif
    }
}
