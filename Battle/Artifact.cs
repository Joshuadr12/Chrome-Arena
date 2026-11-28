using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Chrome Arena/Artifact")]
public class Artifact : ScriptableObject
{
    /// <summary>
    /// Represents a specific type of artifact for the player to use in battle. (Bow, Sword, etc.)
    /// </summary>

    public Sprite sprite;
    public List<string> colours = new List<string>(){ "all" };
    public bool playable = true;
    public int valuePerUse = 10;
    public Ability ability;
    [Tooltip("Used in squad customization to describe what this unit does.")] public List<string> keywords;
    [Tooltip("A list of units to reference when describing what this unit does.")] public List<Unit> keywordUnits;

    public string GetDescription(bool addName = true)
    {
        /// <summary>Generates and returns a multiline description about the artifact for display.</summary>

        string result = addName ? $"{name.ToUpper()}: " : "";
        result += ability.description;
        return result;
    }

    public string KeywordDescription()
    {
        string result = "";
        foreach (Keyword keyword in Master.keywords)
            if (keywords.Contains(keyword.name))
                result += $"{keyword.description}\n";
        foreach (Unit unit in keywordUnits)
            result += $"{unit.KeywordDescription()}\n";
        return result.Trim();
    }
}