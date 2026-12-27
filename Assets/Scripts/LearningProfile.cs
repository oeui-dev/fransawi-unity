using System.Collections.Generic;
using UnityEngine;

// STUB: the new learning layer calls LearningProfile.I.AddXP("Oral", 60) in several
// places, but no such class exists in anything he pasted tonight. This keeps the
// calls compiling and the XP numbers meaningful until he sends (or writes) the real one.
public class LearningProfile : MonoBehaviour
{
    public int currentDay = 1;
    public float energy = 100f;
    public float concentration = 100f;
    public readonly List<string> collected = new List<string>();

    public void AddCollected(string word)
    {
        if (!string.IsNullOrEmpty(word) && !collected.Contains(word)) collected.Add(word);
    }

    public static LearningProfile I;

    public Dictionary<string, float> xp = new Dictionary<string, float>();

    void Awake()
    {
        if (I == null) I = this;
        foreach (var skill in new[] { "Oral", "Ecrit", "Ecoute", "Lecture" })
            if (!xp.ContainsKey(skill)) xp[skill] = 0f;
    }

    public void AddXP(string skill, float amount)
    {
        if (!xp.ContainsKey(skill)) xp[skill] = 0f;
        xp[skill] += amount;
    }

    public string Niveau = "A2";

    public float Level(string skill)
    {
        return xp.ContainsKey(skill) ? Mathf.Floor(xp[skill] / 100f) + 1f : 1f;
    }
}
