using System;
using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    // One person in the game. Every character holds something (a page of the missing
    // dictionary, a piece of evidence, a key), wants something, and gives something
    // back only if the player helps them. The finale is gated on how many were helped.
    [Serializable]
    public class CharacterRecord
    {
        public string id;
        public string name;
        public string role;
        public string holds;     // what they carry
        public string wants;     // what they need from the player
        public string gives;     // what the player gets
        public string line;      // their signature line, his words
        public string voice = "spoken";   // spoken, or written when they lose their voice
    }

    public static class Cast
    {
        public static readonly List<CharacterRecord> All = new List<CharacterRecord>
        {
            new CharacterRecord { id = "fatima", name = "Fatima", role = "grand-mère, fondatrice du centre, vendeuse de fleurs",
                holds = "page du dictionnaire + la phrase parfaite", wants = "qu'on lui rende son nom",
                gives = "la page, et la verite sur le centre", line = "Les fleurs ne crient pas, mais elles disent tout." },
            new CharacterRecord { id = "bennis", name = "Bennis", role = "professeur strict, ancien eleve de Hassan",
                holds = "la lettre cachee de Hassan", wants = "qu'on ne repete pas son erreur",
                gives = "la conjugaison, et la lettre", line = "Une langue ne s'apprend pas avec la peur." },
            new CharacterRecord { id = "omar", name = "Omar", role = "ami, français de la rue, Les Argotistes",
                holds = "un mot d'argot par jour", wants = "que le centre accepte la rue",
                gives = "l'argot et les passages secrets", line = "Moi je me trompe tout le temps, et alors ?" },
            new CharacterRecord { id = "salma", name = "Salma", role = "rivale, fille de Larbi",
                holds = "les lettres de Meryem", wants = "ne plus avoir peur de se tromper",
                gives = "son temoignage contre son père", line = "Je ne veux pas toujours etre la premiere." },
            new CharacterRecord { id = "joundy", name = "Joundy", role = "gardien de nuit, ancien soldat",
                holds = "la cle de la Bibliotheque Nationale", wants = "tenir sa promesse",
                gives = "la porte de l'archive", line = "Un mot, ca se tient droit." },
            new CharacterRecord { id = "larbi", name = "Larbi", role = "directeur du centre, père de Salma",
                holds = "les dettes et les dossiers", wants = "vendre le centre",
                gives = "rien sans preuve", line = "Un centre qui ne produit rien ne merite rien." },
            new CharacterRecord { id = "hassan", name = "Hassan", role = "grand-père, professeur fondateur",
                holds = "la phrase incomplete", wants = "que la langue reste vivante",
                gives = "la maison, et la condition", line = "Une langue ne vit pas dans les livres, elle vit..." },
        };

        public static CharacterRecord Get(string id)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i].id == id) return All[i];
            return null;
        }

        public static bool Helped(string id)
        {
            return Game.State != null && Game.State.helped.Contains(id);
        }

        public static void LoseVoice(string id)
        {
            if (Game.State == null || Game.State.voiceless.Contains(id)) return;
            Game.State.voiceless.Add(id);
            Game.State.Save();
            Debug.Log("[L7it] " + id + " cannot speak any more, only write");
        }

        public static bool CanSpeak(string id)
        {
            return Game.State == null || !Game.State.voiceless.Contains(id);
        }

        // Omar, and the thesis of the whole game:
        // « Prets ? Non. Mais on ose. C'est presque pareil. »
        public static void Help(string id)
        {
            if (Game.State == null || Game.State.helped.Contains(id)) return;
            Game.State.helped.Add(id);
            Game.State.confiance = Mathf.Min(100, Game.State.confiance + 3);
            Game.State.Save();
            Debug.Log("[L7it] helped " + id + " (" + Game.State.helped.Count + "/" + All.Count + ")");
        }
    }
}
