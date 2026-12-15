using UnityEngine;

namespace Hotel1.Notebook
{
    public enum ClueInteractionType
    {
        Document = 0,
        Observation = 1,
        Bell = 2,
        Safe = 3,
        Report = 4
    }

    /// <summary>
    /// Marks a world object as inspectable with [E] to read documents, observe clues, or trigger props.
    /// </summary>
    public class ClueInspectable : MonoBehaviour
    {
        [SerializeField] private ClueInteractionType interactionType = ClueInteractionType.Document;
        [SerializeField] private string recordId;
        [SerializeField] private string goalId;
        [SerializeField] private string promptLabel = "조사하기";
        [SerializeField] private string docTitle;
        [TextArea(3, 10)]
        [SerializeField] private string docBody;
        [SerializeField] private string docSource;
        [SerializeField] private bool recordInNotebook = true;
        [SerializeField] private CaseRecordData[] safeContents;

        public ClueInteractionType InteractionType => interactionType;
        public string RecordId => recordId;
        public string GoalId => goalId;
        public string PromptLabel => promptLabel;
        public string DocTitle => docTitle;
        public string DocBody => docBody;
        public string DocSource => docSource;
        public bool RecordInNotebook => recordInNotebook;
        public System.Collections.Generic.IReadOnlyList<CaseRecordData> SafeContents => safeContents;

        public void Configure(string id, string label)
        {
            interactionType = ClueInteractionType.Document;
            recordId = id;
            promptLabel = label;
            recordInNotebook = !string.IsNullOrEmpty(id);
        }

        public void ConfigureFull(
            ClueInteractionType type,
            string label,
            string id,
            string goal,
            string title,
            string body,
            string source,
            bool shouldRecord)
        {
            interactionType = type;
            promptLabel = label;
            recordId = id;
            goalId = goal;
            docTitle = title;
            docBody = body;
            docSource = source;
            recordInNotebook = shouldRecord;
        }
    }
}
