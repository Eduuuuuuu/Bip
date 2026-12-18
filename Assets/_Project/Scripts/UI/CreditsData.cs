using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Credits", menuName = "Bip_project/Credits")]
public class CreditsData : ScriptableObject
{
    [Serializable]
    public class Section
    {
        public string title;
        public List<string> lines = new List<string>();
    }

    public List<Section> sections = new List<Section>();
}
