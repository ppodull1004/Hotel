using System.Collections.Generic;
using UnityEngine;

namespace Hotel1.Notebook
{
    [CreateAssetMenu(fileName = "CaseDatabase", menuName = "Hotel1/Notebook/Case Database")]
    public class CaseDatabase : ScriptableObject
    {
        public List<CaseRecordData> records = new List<CaseRecordData>();
        public List<PersonProfileData> people = new List<PersonProfileData>();
    }
}
