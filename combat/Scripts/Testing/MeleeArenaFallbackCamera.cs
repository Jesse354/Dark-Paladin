using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>Disables the arena's fallback camera while another MainCamera is active.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)]
    public class MeleeArenaFallbackCamera : MonoBehaviour
    {
        Camera _camera;
        AudioListener _listener;
        float _timer;

        void Awake()
        {
            _camera = GetComponent<Camera>();
            _listener = GetComponent<AudioListener>();
        }

        void Start() { Refresh(); }

        void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = 0.5f;
            Refresh();
        }

        public void Refresh()
        {
            if (_camera == null) return;
            bool otherMain = false;
            Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < cameras.Length; i++)
            {
                Camera c = cameras[i];
                if (c == null || c == _camera || !c.isActiveAndEnabled) continue;
                if (c.CompareTag("MainCamera")) { otherMain = true; break; }
            }
            _camera.enabled = !otherMain;
            if (_listener != null) _listener.enabled = !otherMain;
        }
    }
}
