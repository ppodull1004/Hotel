using System.Collections;
using UnityEngine;
using Hotel1.Player;

namespace Hotel1.Elevator
{
    /// <summary>
    /// Represents a single floor's elevator cab, door animation/collider, and interior trigger.
    /// </summary>
    public class ElevatorCab : MonoBehaviour
    {
        [SerializeField] private int floorNumber = 1;
        [SerializeField] private Transform doorTransform;
        [SerializeField] private Collider doorCollider;
        [SerializeField] private BoxCollider interiorTrigger;
        [SerializeField] private Transform arrivalPoint;
        [SerializeField] private Vector3 closedLocalPos = Vector3.zero;
        [SerializeField] private Vector3 openLocalPos = new Vector3(-2.8f, 0f, 0f);
        [SerializeField] private float doorDuration = 0.45f;

        private bool _isDoorOpen;

        public int FloorNumber => floorNumber;
        public Transform ArrivalPoint => arrivalPoint != null ? arrivalPoint : transform;
        public bool IsDoorOpen => _isDoorOpen;
        public bool IsDoorColliderEnabled => doorCollider != null && doorCollider.enabled;

        private void Awake()
        {
            if (interiorTrigger == null)
            {
                foreach (BoxCollider col in GetComponentsInChildren<BoxCollider>())
                {
                    if (col.isTrigger)
                    {
                        interiorTrigger = col;
                        break;
                    }
                }
            }
        }

        public bool ContainsPosition(Vector3 worldPos)
        {
            return interiorTrigger != null && interiorTrigger.bounds.Contains(worldPos);
        }

        public void Configure(
            int floor,
            Transform door,
            Collider doorCol,
            Transform arrival,
            Vector3 closedPos,
            Vector3 openPos)
        {
            floorNumber = floor;
            doorTransform = door;
            doorCollider = doorCol;
            arrivalPoint = arrival;
            closedLocalPos = closedPos;
            openLocalPos = openPos;
        }

        public void SnapOpen()
        {
            if (doorTransform != null)
            {
                doorTransform.localPosition = openLocalPos;
            }
            if (doorCollider != null)
            {
                doorCollider.enabled = false;
            }
            _isDoorOpen = true;
        }

        public void SnapClosed()
        {
            if (doorTransform != null)
            {
                doorTransform.localPosition = closedLocalPos;
            }
            if (doorCollider != null)
            {
                doorCollider.enabled = true;
            }
            _isDoorOpen = false;
        }

        public IEnumerator CloseDoor()
        {
            if (doorCollider != null)
            {
                doorCollider.enabled = true;
            }
            _isDoorOpen = false;

            if (doorTransform == null)
            {
                yield break;
            }

            Vector3 startPos = doorTransform.localPosition;
            float elapsed = 0f;
            while (elapsed < doorDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / doorDuration);
                doorTransform.localPosition = Vector3.Lerp(startPos, closedLocalPos, t);
                yield return null;
            }
            doorTransform.localPosition = closedLocalPos;
        }

        public IEnumerator OpenDoor()
        {
            if (doorTransform != null)
            {
                Vector3 startPos = doorTransform.localPosition;
                float elapsed = 0f;
                while (elapsed < doorDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / doorDuration);
                    doorTransform.localPosition = Vector3.Lerp(startPos, openLocalPos, t);
                    yield return null;
                }
                doorTransform.localPosition = openLocalPos;
            }

            if (doorCollider != null)
            {
                doorCollider.enabled = false;
            }
            _isDoorOpen = true;
        }
    }
}
