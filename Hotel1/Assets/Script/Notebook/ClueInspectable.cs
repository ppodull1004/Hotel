using UnityEngine;

namespace Hotel1.Notebook
{
    /// <summary>
    /// Marks a world object as inspectable with [E] to unlock a CaseRecordData entry.
    /// </summary>
    public class ClueInspectable : MonoBehaviour
    {
        [SerializeField] private string recordId;
        [SerializeField] private string promptLabel = "조사하기";

        public string RecordId => recordId;
        public string PromptLabel => promptLabel;

        public void Configure(string id, string label)
        {
            recordId = id;
            promptLabel = label;
        }
    }
}
