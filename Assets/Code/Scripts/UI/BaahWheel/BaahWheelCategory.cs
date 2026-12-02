using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class BaahWheelCategory
{
    [SerializeField] internal string _name;
    [SerializeField] internal List<string> _words = new List<string>();

    public string Name => _name;
    public IReadOnlyList<string> Words => _words;

    // public BaahWheelCategory() { }

    public BaahWheelCategory(string name, params string[] words)
    {
        _name = name;
        _words = new List<string>(words);
    }
}