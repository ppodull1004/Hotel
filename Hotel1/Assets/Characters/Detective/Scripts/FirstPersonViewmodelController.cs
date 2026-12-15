using Hotel1.Elevator;
using Hotel1.Flow;
using Hotel1.Notebook;
using UnityEngine;

namespace Hotel1.Player
{
    [DisallowMultipleComponent]
    public sealed class FirstPersonViewmodelController : MonoBehaviour
    {
        private static readonly int IdleState = Animator.StringToHash("Base Layer.Idle");
        private static readonly int InteractState = Animator.StringToHash("Base Layer.Interact");
        private static readonly int Moving = Animator.StringToHash("Moving");
        private static readonly int WalkRate = Animator.StringToHash("WalkRate");

        [SerializeField] private Animator animator;
        [SerializeField] private SkinnedMeshRenderer arms;
        [SerializeField] private Transform leftHand;
        [SerializeField] private Transform rightHand;

        private readonly RaycastHit[] obstructionHits = new RaycastHit[16];
        private CharacterController character;
        private ClueInteractor interactor;
        private CaseNotebookController notebook;
        private DocumentViewerController documentViewer;
        private CaseFinaleController finale;
        private ElevatorManager elevator;
        private Vector3 restPosition;
        private float retraction;
        private bool hidden = true;
        private bool inspectionPending;

        private void Awake()
        {
            character = GetComponentInParent<CharacterController>();
            interactor = GetComponentInParent<ClueInteractor>();
            notebook = FindFirstObjectByType<CaseNotebookController>();
            documentViewer = FindFirstObjectByType<DocumentViewerController>();
            finale = FindFirstObjectByType<CaseFinaleController>();
            elevator = FindFirstObjectByType<ElevatorManager>();
            restPosition = transform.localPosition;
            arms.forceRenderingOff = true;
        }

        private void OnEnable()
        {
            if (interactor != null) interactor.Inspected += OnInspected;
        }

        private void OnDisable()
        {
            if (interactor != null) interactor.Inspected -= OnInspected;
            arms.forceRenderingOff = true;
            hidden = true;
            inspectionPending = false;
        }

        private void OnInspected()
        {
            inspectionPending = true;
        }

        private void LateUpdate()
        {
            if (GameFlowController.IsGameplayBlocked ||
                (notebook != null && notebook.IsOpen) ||
                (documentViewer != null && documentViewer.IsOpen) ||
                (finale != null && finale.BlocksInput) ||
                (elevator != null && elevator.IsTransitioning))
            {
                arms.forceRenderingOff = true;
                hidden = true;
                inspectionPending = false;
                retraction = 0f;
                transform.localPosition = restPosition;
                return;
            }

            if (hidden)
            {
                animator.Play(IdleState, 0, 0f);
                animator.Update(0f);
                hidden = false;
            }

            Vector3 velocity = character.velocity;
            float horizontalSpeed = new Vector2(velocity.x, velocity.z).magnitude;
            animator.SetBool(Moving, horizontalSpeed > 0.15f);
            animator.SetFloat(WalkRate, Mathf.Clamp(horizontalSpeed / 4.5f, 0.75f, 1.15f));
            if (inspectionPending)
            {
                inspectionPending = false;
                if (animator.GetCurrentAnimatorStateInfo(0).fullPathHash != InteractState &&
                    animator.GetNextAnimatorStateInfo(0).fullPathHash != InteractState)
                {
                    animator.CrossFadeInFixedTime(InteractState, 0.06f, 0);
                }
            }

            // Test the uncorrected hand positions so withdrawing the arms does not oscillate.
            Transform cameraTransform = transform.parent;
            Vector3 priorOffset = cameraTransform.TransformVector(transform.localPosition - restPosition);
            float overlap = Mathf.Max(
                ObstructionDepth(cameraTransform.position, leftHand.position - priorOffset),
                ObstructionDepth(cameraTransform.position, rightHand.position - priorOffset));
            float wanted = Mathf.Clamp(overlap, 0f, 0.17f);
            retraction = wanted > retraction ? wanted :
                Mathf.MoveTowards(retraction, wanted, 0.65f * Time.deltaTime);
            transform.localPosition = restPosition + new Vector3(0f, -retraction * 0.28f, -retraction);
            arms.forceRenderingOff = overlap > 0.17f;
        }

        private float ObstructionDepth(Vector3 origin, Vector3 wrist)
        {
            Vector3 direction = wrist - origin;
            float length = direction.magnitude;
            if (length < 0.001f) return 0f;

            // Extend past the wrist to cover the curled fingers and the interaction reach.
            float reach = length + 0.14f;
            int count = Physics.SphereCastNonAlloc(origin, 0.04f, direction / length,
                obstructionHits, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = reach;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = obstructionHits[i];
                if (hit.collider.transform.IsChildOf(character.transform)) continue;
                nearest = Mathf.Min(nearest, hit.distance);
            }
            return reach - nearest;
        }
    }
}
