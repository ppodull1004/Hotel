using Hotel1.Elevator;
using Hotel1.Flow;
using Hotel1.Notebook;
using Hotel1.Player;
using UnityEngine;

namespace Hotel1.Audio
{
    /// <summary>
    /// Ground-material-aware player footstep controller synced to actual CharacterController horizontal displacement.
    /// Silent when stopped, airborne, blocked by wall, or during UI/menus/pause/elevator transitions.
    /// </summary>
    [RequireComponent(typeof(FirstPersonController))]
    public sealed class PlayerFootstepAudio : MonoBehaviour
    {
        [SerializeField] private float stepDistance = 1.95f;
        [SerializeField] private float baseVolume = 0.52f;
        [SerializeField] private float minMoveSpeedThreshold = 0.35f;

        private FirstPersonController _fpc;
        private CharacterController _cc;
        private CaseNotebookController _notebook;
        private DocumentViewerController _document;
        private CaseFinaleController _finale;
        private ElevatorManager _elevator;
        private AudioSource _source;

        private Vector3 _lastPosition;
        private float _accumulatedDistance;
        private int _lastClipIndex = -1;
        private FootstepSurface _lastDetectedSurface = FootstepSurface.Tile;

        public FootstepSurface LastDetectedSurface => _lastDetectedSurface;
        public int StepsPlayedCount { get; private set; }

        private void Awake()
        {
            _fpc = GetComponent<FirstPersonController>();
            _cc = GetComponent<CharacterController>();
            _notebook = FindFirstObjectByType<CaseNotebookController>();
            _document = FindFirstObjectByType<DocumentViewerController>();
            _finale = FindFirstObjectByType<CaseFinaleController>();
            _elevator = FindFirstObjectByType<ElevatorManager>();

            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = false;
            _source.spatialBlend = 0f; // First-person footsteps centered at player feet
            _source.priority = 96;
        }

        private void Start()
        {
            _lastPosition = transform.position;
        }

        private void Update()
        {
            Vector3 currentPos = transform.position;
            if (!CanPlayFootsteps())
            {
                _accumulatedDistance = 0f;
                _lastPosition = currentPos;
                return;
            }

            Vector3 delta = currentPos - _lastPosition;
            delta.y = 0f;
            float dist = delta.magnitude;
            _lastPosition = currentPos;

            // Ignore teleports (> 1.5m in single frame) or blocked/static micro-jitter
            if (dist > 1.5f)
            {
                _accumulatedDistance = 0f;
                return;
            }

            float speed = Time.deltaTime > 0.0001f ? dist / Time.deltaTime : 0f;
            if (speed < minMoveSpeedThreshold)
            {
                return;
            }

            _accumulatedDistance += dist;
            if (_accumulatedDistance >= stepDistance)
            {
                _accumulatedDistance -= stepDistance;
                PlayStep(DetectSurface());
            }
        }

        public bool CanPlayFootsteps()
        {
            if (Time.timeScale <= 0f) return false;
            if (_fpc == null || !_fpc.enabled || !_fpc.IsMovementEnabled) return false;
            if (_cc == null || !_cc.enabled || !_cc.isGrounded) return false;
            if (GameFlowController.IsGameplayBlocked) return false;
            if (_notebook != null && _notebook.IsOpen) return false;
            if (_document != null && _document.IsOpen) return false;
            if (_finale != null && _finale.BlocksInput) return false;
            if (_elevator != null && _elevator.IsTransitioning) return false;
            return true;
        }

        public FootstepSurface DetectSurface()
        {
            Vector3 origin = transform.position + Vector3.up * 0.2f;
            int mask = ~(1 << 2); // Ignore Raycast layer
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 2.2f, mask, QueryTriggerInteraction.Ignore))
            {
                string objName = hit.collider.name;
                var r = hit.collider.GetComponent<Renderer>();
                string matName = (r != null && r.sharedMaterial != null) ? r.sharedMaterial.name : string.Empty;
                _lastDetectedSurface = ClassifySurface(objName, matName, transform.position);
                return _lastDetectedSurface;
            }

            _lastDetectedSurface = ClassifySurface(string.Empty, string.Empty, transform.position);
            return _lastDetectedSurface;
        }

        public static FootstepSurface ClassifySurface(string colliderName, string materialName, Vector3 pos)
        {
            string combined = (colliderName + " " + materialName).ToLowerInvariant();
            if (combined.Contains("cab_floor") || combined.Contains("elevator") || combined.Contains("metal") || combined.Contains("steel"))
                return FootstepSurface.Metal;
            if (combined.Contains("wood") || combined.Contains("plank") || combined.Contains("desk"))
                return FootstepSurface.Wood;
            if (combined.Contains("carpet") || combined.Contains("runner"))
                return FootstepSurface.Carpet;
            if (combined.Contains("tile") || combined.Contains("granite") || combined.Contains("laundry") || combined.Contains("lobby"))
                return FootstepSurface.Tile;

            // Spatial fallback: 1F Lobby/Corridor/Laundry = Tile, Elevators = Metal, 2F~4F = Carpet
            if (pos.x < 40f)
            {
                if (pos.z >= 24.8f) return FootstepSurface.Metal;
                return FootstepSurface.Tile;
            }
            if (pos.z >= 17.8f) return FootstepSurface.Metal;
            return FootstepSurface.Carpet;
        }

        public bool PlayStep(FootstepSurface surface)
        {
            var router = GameAudioRouter.Instance;
            var lib = router != null ? router.Library : null;
            if (lib == null || _source == null) return false;

            AudioClip[] clips = lib.GetFootsteps(surface);
            if (clips == null || clips.Length == 0) return false;

            int idx = clips.Length == 1 ? 0 : Random.Range(0, clips.Length);
            if (clips.Length > 1 && idx == _lastClipIndex)
                idx = (idx + 1) % clips.Length;
            _lastClipIndex = idx;

            AudioClip clip = clips[idx];
            if (clip == null) return false;

            _source.pitch = Random.Range(0.93f, 1.08f);
            float surfaceGain = surface == FootstepSurface.Carpet ? 0.78f : (surface == FootstepSurface.Metal ? 0.92f : 0.88f);
            float vol = baseVolume * surfaceGain * Random.Range(0.88f, 1.04f) * GameAudioRouter.SfxVolume;
            _source.PlayOneShot(clip, vol);
            StepsPlayedCount++;
            return true;
        }
    }
}
