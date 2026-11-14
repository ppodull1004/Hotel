using UnityEngine;

namespace Hotel1.Notebook
{
    public enum PersonRoleType
    {
        Suspect = 0,
        Witness = 1
    }

    [CreateAssetMenu(fileName = "PersonProfile", menuName = "Hotel1/Notebook/Person Profile")]
    public class PersonProfileData : ScriptableObject
    {
        public string personId;
        public PersonRoleType roleType = PersonRoleType.Suspect;
        public string personName;
        public string occupationOrIdentity;
        [TextArea(2, 6)]
        public string initialRelation;
        public Sprite portraitSprite;
    }
}
