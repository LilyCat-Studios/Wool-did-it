using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BaahWheelPhrases", menuName = "BaahWheelPhrases")]
public class BaahWheelPhrases : ScriptableObject
{
    [SerializeField] internal List<BaahWheelCategory> _categories = new List<BaahWheelCategory>();

    public IReadOnlyList<BaahWheelCategory> Categories => _categories;

    public static BaahWheelPhrases Create(params BaahWheelCategory[] categories)
    {
        BaahWheelPhrases phrases = CreateInstance<BaahWheelPhrases>();
        phrases._categories = new List<BaahWheelCategory>(categories);
        return phrases;
    }
}