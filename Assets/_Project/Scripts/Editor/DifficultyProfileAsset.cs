using GanimiKava.Content;
using UnityEngine;

namespace GanimiKava.EditorTools
{
    /// <summary>Inspector view of one difficulty profile. The JSON is the source; edits here are overwritten.</summary>
    public sealed class DifficultyProfileAsset : ScriptableObject
    {
        public DifficultyProfile profile;
    }
}
