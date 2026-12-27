using System;
using System.Collections.Generic;
using UnityEngine;

// STUB LAYER. His code calls FrenchDB, ConjugationEngine, QuizManager and WordData
// in dozens of places, but none of those classes were ever pasted tonight - they are
// part of the learning core he has not sent yet. These stand-ins keep the project
// compiling and give the minigames real (small) content instead of empty lists.
// Replace each one with his version as soon as it arrives; keep the member names.

[Serializable]
public class WordData
{
    public string fr = "", article = "", meaning = "", example = "", level = "A1";
    public string Full => (article + " " + fr).Trim();
    public override string ToString() => Full;
}

public static class FrenchDB
{
    static readonly List<WordData> words = new List<WordData>{
        new WordData{fr="livre",article="le",meaning="book",level="A1"},
        new WordData{fr="maison",article="la",meaning="house",level="A1"},
        new WordData{fr="école",article="l'",meaning="school",level="A1"},
        new WordData{fr="table",article="la",meaning="table",level="A1"},
        new WordData{fr="quartier",article="le",meaning="neighbourhood",level="A2"},
        new WordData{fr="photographe",article="le",meaning="photographer",level="A2"},
        new WordData{fr="dictionnaire",article="le",meaning="dictionary",level="A2"},
        new WordData{fr="gare",article="la",meaning="train station",level="A2"},
        new WordData{fr="marché",article="le",meaning="market",level="A2"},
        new WordData{fr="voiture",article="la",meaning="car",level="A2"},
        new WordData{fr="amitié",article="l'",meaning="friendship",level="B1"},
        new WordData{fr="argument",article="l'",meaning="argument",level="B1"},
        new WordData{fr="registre",article="le",meaning="register (of language)",level="B2"},
        new WordData{fr="enjeu",article="l'",meaning="what is at stake",level="B2"},
        new WordData{fr="héritage",article="l'",meaning="heritage",level="B2"},
        new WordData{fr="silence",article="le",meaning="silence",level="B2"}
    };

    public static WordData RandomWord(string level)
    {
        List<WordData> pool = words.FindAll(w => string.IsNullOrEmpty(level) || w.level == level);
        if (pool.Count == 0) pool = words;
        return pool[UnityEngine.Random.Range(0, pool.Count)];
    }

    public static void Shuffle<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            T tmp = list[i]; list[i] = list[j]; list[j] = tmp;
        }
    }
}

public static class ConjugationEngine
{
    public static readonly string[] Pronoms = { "je", "tu", "il", "nous", "vous", "ils" };

    // Present tense for the regular -er verbs the game uses; irregulars fall back to
    // the infinitive so a wrong form is visible rather than silently right.
    public static string Present(string verb, int person)
    {
        if (string.IsNullOrEmpty(verb)) return "?";
        string stem = verb.EndsWith("er") ? verb.Substring(0, verb.Length - 2) : null;
        if (stem == null) return verb;
        switch (person)
        {
            case 0: return stem + "e";
            case 1: return stem + "es";
            case 2: return stem + "e";
            case 3: return stem + "ons";
            case 4: return stem + "ez";
            default: return stem + "ent";
        }
    }
}

public class QuizManager : MonoBehaviour
{
    public static QuizManager I;
    public bool lastAnswerCorrect;

    void Awake() { if (I == null) I = this; }

    // The real quiz screen is not built yet; it logs and answers correct so a chapter
    // can be walked end to end without a quiz UI. Never ship this as the real thing.
    public void ShowQuiz(WordData word, Action<bool> onDone)
    {
        Debug.Log("[stub] QuizManager.ShowQuiz: " + (word != null ? word.Full : "?"));
        lastAnswerCorrect = true;
        if (onDone != null) onDone(true);
    }
}
