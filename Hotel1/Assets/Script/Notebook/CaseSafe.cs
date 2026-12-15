using System.Collections;
using UnityEngine;

namespace Hotel1.Notebook
{
    public sealed class CaseSafe : MonoBehaviour
    {
        private const string Code = "1107";

        [SerializeField] private ClueInspectable clue;
        [SerializeField] private Transform door;
        [SerializeField] private GameObject interior;

        public bool IsOpen { get; private set; }
        internal bool IsOpening { get; private set; }
        internal ClueInspectable Clue => clue;

        private void Awake()
        {
            interior.SetActive(false);
        }

        internal bool TryOpen(string pin)
        {
            if (IsOpen || IsOpening || pin != Code) return false;
            IsOpening = true;
            StartCoroutine(OpenDoor());
            return true;
        }

        internal bool ContainsRevealedRecord(CaseRecordData record)
        {
            if (!IsOpen || record == null) return false;
            foreach (CaseRecordData item in clue.SafeContents)
                if (item == record) return true;
            return false;
        }

        private IEnumerator OpenDoor()
        {
            Vector3 position = door.localPosition;
            Quaternion rotation = door.localRotation;
            Vector3 hinge = door.parent.InverseTransformPoint(door.TransformPoint(new Vector3(0, 0, .5f)));
            const float duration = .72f;
            float elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float eased = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / duration));
                Quaternion swing = Quaternion.AngleAxis(-102f * eased, Vector3.up);
                door.SetLocalPositionAndRotation(hinge + swing * (position - hinge), swing * rotation);
                yield return null;
            }
            interior.SetActive(true);
            IsOpen = true;
            IsOpening = false;
        }
    }
}
