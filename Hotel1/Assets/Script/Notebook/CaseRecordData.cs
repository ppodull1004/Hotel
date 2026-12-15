using System.Collections.Generic;
using UnityEngine;

namespace Hotel1.Notebook
{
    public enum EvidenceBasisType
    {
        ConfirmedByRecord = 0,
        Testimony = 1,
        Estimate = 2
    }

    public enum EvidenceKind
    {
        Auxiliary,
        Required,
        Optional
    }

    [CreateAssetMenu(fileName = "CaseRecord", menuName = "Hotel1/Notebook/Case Record")]
    public class CaseRecordData : ScriptableObject
    {
        [Header("Identity")]
        public string recordId;
        public string title;
        public EvidenceKind evidenceKind;
        public bool requiresSafeOpening;

        [Header("Content")]
        [TextArea(4, 12)]
        public string body;
        public string sourceOrLocation;

        [Header("Relations & Timeline")]
        public List<string> relatedPersonIds = new List<string>();
        public bool hasEventTime;
        [Tooltip("Minutes from 00:00 on incident day (used for chronological sorting when hasEventTime is true).")]
        public int eventTimeMinutes;
        public string eventTimeLabel = "시각 미상";
        public EvidenceBasisType basisType = EvidenceBasisType.ConfirmedByRecord;
        public string customBasisLabel;

        [Header("Visibility")]
        public bool showInEvidenceTab = true;
        public bool showInTimelineTab = false;
        public bool unlockedByDefault = false;
        [Tooltip("A timeline-only entry shown when its source record is acquired.")]
        public string timelineSourceRecordId;

        public string GetBasisLabel()
        {
            if (!string.IsNullOrEmpty(customBasisLabel))
            {
                return customBasisLabel;
            }
            return basisType switch
            {
                EvidenceBasisType.ConfirmedByRecord => "기록으로 확인",
                EvidenceBasisType.Testimony => "증언",
                EvidenceBasisType.Estimate => "추정",
                _ => "기록으로 확인"
            };
        }

        public string GetTimeDisplay()
        {
            if (hasEventTime && !string.IsNullOrEmpty(eventTimeLabel))
            {
                return eventTimeLabel;
            }
            return string.IsNullOrEmpty(eventTimeLabel) ? "시각 미상" : eventTimeLabel;
        }
    }

    [System.Serializable]
    public class CaseGoalData
    {
        public string goalId;
        public string title;
        public bool availableByDefault;
        public List<string> completionRecordIds = new List<string>();
    }

    [System.Serializable]
    public class CaseComparisonRule
    {
        public string comparisonId;
        public string label;
        public string recordIdA;
        public string recordIdB;
        public List<string> requiredRecordIds = new List<string>();
        public List<string> optionalRecordIds = new List<string>();
        public string resultRecordId;
        public string unlockGoalId;
    }

    [System.Serializable]
    public class RecordEnrichmentRule
    {
        public string triggerRecordId;
        public string targetRecordId;
        public bool setEventTime;
        public int newEventTimeMinutes;
        public string newEventTimeLabel;
        public string appendSourceText;
    }
}
