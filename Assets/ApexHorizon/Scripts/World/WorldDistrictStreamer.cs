using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using ApexHorizon.Core;

namespace ApexHorizon.World
{
    public class DistrictChunk
    {
        public DistrictType District;
        public string Name;
        public Vector3 Center;
        public float StreamRadius;
        public GameObject RootObject;
        public string AdditiveSceneName; // Optional additive Unity scene name
        public bool IsLoaded;
    }

    /// <summary>
    /// Manages distance-based district streaming (both GameObject chunk culling and optional Unity additive scene loading).
    /// Also tracks the player's current district for HUD/music/police context.
    /// </summary>
    public class WorldDistrictStreamer : MonoBehaviour
    {
        public Transform TrackedTarget;
        public DistrictType CurrentDistrict { get; private set; } = DistrictType.Downtown;
        public string CurrentDistrictName { get; private set; } = "Downtown Core";

        private readonly List<DistrictChunk> _chunks = new List<DistrictChunk>();
        private readonly HashSet<string> _loadingScenes = new HashSet<string>();
        private float _checkTimer;

        public void RegisterChunk(DistrictType district, string name, Vector3 center, float radius, GameObject root, string additiveScene = null)
        {
            _chunks.Add(new DistrictChunk
            {
                District = district,
                Name = name,
                Center = center,
                StreamRadius = radius,
                RootObject = root,
                AdditiveSceneName = additiveScene,
                IsLoaded = root != null && root.activeSelf
            });
        }

        private void Update()
        {
            if (TrackedTarget == null) return;
            _checkTimer += Time.deltaTime;
            if (_checkTimer < 0.35f) return;
            _checkTimer = 0f;

            Vector3 p = TrackedTarget.position;
            float bestDist = float.MaxValue;
            DistrictChunk nearest = null;

            for (int i = 0; i < _chunks.Count; i++)
            {
                var c = _chunks[i];
                float d = Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(c.Center.x, 0f, c.Center.z));
                if (d < bestDist)
                {
                    bestDist = d;
                    nearest = c;
                }

                bool shouldBeActive = d <= c.StreamRadius;
                if (c.RootObject != null && c.RootObject.activeSelf != shouldBeActive)
                {
                    c.RootObject.SetActive(shouldBeActive);
                    c.IsLoaded = shouldBeActive;
                }

                if (!string.IsNullOrEmpty(c.AdditiveSceneName) && Application.CanStreamedLevelBeLoaded(c.AdditiveSceneName))
                {
                    var scene = SceneManager.GetSceneByName(c.AdditiveSceneName);
                    if (shouldBeActive && !scene.isLoaded && !_loadingScenes.Contains(c.AdditiveSceneName))
                    {
                        _loadingScenes.Add(c.AdditiveSceneName);
                        var op = SceneManager.LoadSceneAsync(c.AdditiveSceneName, LoadSceneMode.Additive);
                        if (op != null) op.completed += _ => _loadingScenes.Remove(c.AdditiveSceneName);
                    }
                    else if (!shouldBeActive && scene.isLoaded && !_loadingScenes.Contains(c.AdditiveSceneName))
                    {
                        SceneManager.UnloadSceneAsync(c.AdditiveSceneName);
                    }
                }
            }

            if (nearest != null && nearest.District != CurrentDistrict)
            {
                CurrentDistrict = nearest.District;
                CurrentDistrictName = nearest.Name;
                ApexEvents.RaiseNotification($"Entering {nearest.Name}");
            }
        }

        public IReadOnlyList<DistrictChunk> GetChunks() => _chunks;
    }
}
