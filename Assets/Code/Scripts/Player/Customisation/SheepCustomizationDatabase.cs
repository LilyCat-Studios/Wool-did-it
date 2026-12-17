using UnityEngine;

[CreateAssetMenu(fileName = "SheepCustomizationDatabase", menuName = "Customization Database")]
public class SheepCustomizationDatabase : ScriptableObject
{
    public SheepSkinData[] Skins;
    public SheepHatData[] Hats;

#if UNITY_EDITOR
    [Header("Editor Folder Paths")]
    [SerializeField] private string _skinsFolder = "Assets\\Code\\Scripts\\Player\\Customisation\\ScriptableObjects\\Skins";
    [SerializeField] private string _hatsFolder = "Assets\\Code\\Scripts\\Player\\Customisation\\ScriptableObjects\\Hats";

    [ContextMenu("Load All From Folders")]
    public void LoadFromFolders()
    {
        Skins = LoadAssets<SheepSkinData>(_skinsFolder);
        Hats = LoadAssets<SheepHatData>(_hatsFolder);
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.AssetDatabase.SaveAssets();
    }

    private T[] LoadAssets<T>(string folderPath) where T : ScriptableObject
    {
        if (!UnityEditor.AssetDatabase.IsValidFolder(folderPath))
        {
            Debug.LogWarning($"Folder not found: {folderPath}");
            return new T[0];
        }

        string[] guids = UnityEditor.AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folderPath });
        T[] assets = new T[guids.Length];

        for (int i = 0; i < guids.Length; i++)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
            assets[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
        }

        return assets;
    }
#endif
}
