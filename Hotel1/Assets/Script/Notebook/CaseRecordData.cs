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

    [CreateAssetMenu(fileName = "CaseRecord", menuName = "Hotel1/Notebook/Case Record")]
    public class CaseRecordData : ScriptableObject
    {
        [Header("Identity")]
        public string recordId;
        public string title;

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

        [Header("Visibility")]
        public bool showInEvidenceTab = true;
        public bool showInTimelineTab = false;
        public bool unlockedByDefault = false;

        public string GetBasisLabel()
        {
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
    }

    [System.Serializable]
    public class CaseComparisonRule
    {
        public string comparisonId;
        public string label;
        public string recordIdA;
        public string recordIdB;
        public string resultRecordId;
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
