using Hotel1.Elevator;
using Hotel1.Flow;
using Hotel1.Notebook;
using UnityEngine;

namespace Hotel1.Player
{
    [DisallowMultipleComponent]
    public sealed class TrueFirstPersonBodyController : MonoBehaviour
    {
        private static readonly int Moving = Animator.StringToHash("Moving");
        private static readonly int WalkRate = Animator.StringToHash("WalkRate");
        private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
        private static readonly int Reach = Animator.StringToHash("Right Arm.Reach");
        private const float ReachDuration = 0.7f;
        internal const float DocumentRevealDelay = 0.28f;

        [SerializeField] private Animator animator;
        [SerializeField] private SkinnedMeshRenderer body;
        [SerializeField] private Transform rightUpperArm;
        [SerializeField] private Transform leftUpperLeg;
        [SerializeField] private Transform rightUpperLeg;

        private readonly RaycastHit[] obstacleHits = new RaycastHit[12];
        private FirstPersonController player;
        private CharacterController character;
        private ClueInteractor interactor;
        private CaseNotebookController notebook;
        private DocumentViewerController document;
        private CaseFinaleController finale;
        private ElevatorManager elevator;
        private Camera playerCamera;
        private bool hidden = true;
        private float reachStarted = float.NegativeInfinity;
        private Vector3 reachTarget;
        private float reachWeight;
        private float strafeAngle;

        private void Awake()
        {
            player = GetComponentInParent<FirstPersonController>();
            character = player.GetComponent<CharacterController>();
            interactor = player.GetComponent<ClueInteractor>();
            playerCamera = player.GetComponentInChildren<Camera>();
            notebook = FindFirstObjectByType<CaseNotebookController>();
            document = FindFirstObjectByType<DocumentViewerController>();
            finale = FindFirstObjectByType<CaseFinaleController>();
            elevator = FindFirstObjectByType<ElevatorManager>();
            body.forceRenderingOff = true;
        }

        private void OnEnable()
        {
            if (interactor != null) interactor.InspectionReachRequested += TryBeginReach;
        }

        private void OnDisable()
        {
            if (interactor != null) interactor.InspectionReachRequested -= TryBeginReach;
            body.forceRenderingOff = true;
            hidden = true;
            reachStarted = float.NegativeInfinity;
        }

        private bool IsHidden =>
            !player.isActiveAndEnabled || !playerCamera.isActiveAndEnabled ||
            GameFlowController.IsGameplayBlocked ||
            (notebook != null && notebook.IsOpen) ||
            (document != null && document.IsOpen) ||
            (finale != null && finale.BlocksInput) ||
            (elevator != null && elevator.IsTransitioning);

        private bool TryBeginReach(ClueInspectable target)
        {
            if (hidden || IsHidden || Time.time - reachStarted < ReachDuration) return false;

            Vector3 point = target.transform.position;
            Collider targetCollider = target.GetComponent<Collider>();
            if (targetCollider != null) point = targetCollider.ClosestPoint(rightUpperArm.position);
            reachTarget = point;
            reachStarted = Time.time;
            animator.Play(Reach, 1, 0f);
            return true;
        }

        private void Update()
        {
            if (IsHidden)
            {
                if (!hidden)
                {
                    body.forceRenderingOff = true;
                    animator.SetLayerWeight(1, 0f);
                    reachWeight = 0f;
                    reachStarted = float.NegativeInfinity;
                    strafeAngle = 0f;
                    hidden = true;
                }
                return;
            }

            if (hidden)
            {
                animator.Play(Idle, 0, 0f);
                animator.Update(0f);
                body.forceRenderingOff = false;
                hidden = false;
            }

            Vector3 velocity = player.transform.InverseTransformDirection(character.velocity);
            Vector2 planar = new Vector2(velocity.x, velocity.z);
            float speed = planar.magnitude;
            bool moving = speed > 0.17f;
            float rate = Mathf.Lerp(0.9f, 2f, Mathf.Clamp01(speed / 4.5f));
            animator.SetBool(Moving, moving);
            animator.SetFloat(WalkRate, velocity.z < -Mathf.Abs(velocity.x) * 0.5f ? -rate : rate);
            float side = moving ? velocity.x / speed : 0f;
            strafeAngle = Mathf.MoveTowards(strafeAngle, side * 45f, Time.deltaTime * 230f);

            float time = Time.time - reachStarted;
            float targetWeight = 0f;
            if (time < ReachDuration)
            {
                // Check only the arm's natural reach. The interaction ray and capsule are independent.
                Vector3 direction = (reachTarget - rightUpperArm.position).normalized;
                int count = Physics.SphereCastNonAlloc(rightUpperArm.position, 0.045f, direction,
                    obstacleHits, 0.54f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float distance = 0.54f;
                for (int i = 0; i < count; i++)
                {
                    RaycastHit hit = obstacleHits[i];
                    if (!hit.collider.transform.IsChildOf(player.transform))
                        distance = Mathf.Min(distance, hit.distance);
                }
                targetWeight = Mathf.InverseLerp(0.17f, 0.47f, distance);
                targetWeight *= Mathf.Clamp01(time / 0.065f) * Mathf.Clamp01((ReachDuration - time) / 0.14f);
            }
            reachWeight = Mathf.MoveTowards(reachWeight, targetWeight, Time.deltaTime * 18f);
            animator.SetLayerWeight(1, reachWeight);
        }

        private void LateUpdate()
        {
            if (hidden) return;

            Quaternion legs = Quaternion.AngleAxis(strafeAngle, player.transform.up);
            leftUpperLeg.rotation = legs * leftUpperLeg.rotation;
            rightUpperLeg.rotation = legs * rightUpperLeg.rotation;
            if (reachWeight <= 0f) return;

            Vector3 direction = player.transform.InverseTransformDirection(reachTarget - rightUpperArm.position);
            float yaw = Mathf.Clamp(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg + 14f, -24f, 24f);
            // Lead with the hand above a low surface before returning it to the hip.
            float targetPitch = -Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) *
                Mathf.Rad2Deg;
            float pitch = Mathf.Clamp(targetPitch - 18f, -25f, 8f);
            Quaternion playerAxes = player.transform.rotation;
            Quaternion aim = playerAxes * Quaternion.Euler(pitch * reachWeight, yaw * reachWeight, 0f) *
                Quaternion.Inverse(playerAxes);
            rightUpperArm.rotation = aim * rightUpperArm.rotation;
        }
    }
}
