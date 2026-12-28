using System;
using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    // The ending is two axes, never one.
    //   Axis 1: what happened to the centre and the DELF.
    //   Axis 2: what happened with Salma.
    // They are computed apart and returned together; the wall's last word comes from
    // axis 2 only, because that word is the game's last line.
    public enum CentreState
    {
        Vivant = 0,   // survives, full: Nadia writes "vivant, fragile, mais necessaire"
        Fragile = 1,  // survives, smaller: Bennis runs it, one small class left
        Cafe = 2,     // the official centre shrinks but the cafe becomes the school
        Ferme = 3     // closed: the DELF subject was bought, or the letters were exposed
    }

    public enum EndingId
    {
        Aucune = 0,   // day < 35: the story has not ended
        Poli = 1,     // Ostada jdad - the word is Transmettre
        Rebelle = 2,  // centre in the cafe - Libre
        Secret = 3,   // the grandfather's house, the library - Maison
        Paris = 4,    // she goes on her own terms and comes back - Revenir
        Khayba = 5,   // she signs Karim's offer and leaves - Silence
        Amis = 6      // friends and rivals, "je t'aime" stays deleted - Presque
    }

    [Serializable]
    public class EndingResult
    {
        public EndingId id;
        public CentreState centre;
        public string word;    // what the wall shows at the end ("" if the story is not over)
        public string title;
        public string reason;  // the one condition that decided it, for the log
    }

    // GATE TABLE - one place, checked in this order, first match wins.
    //
    //  #  Ending    Gate                                                        Word
    //  0  (none)    day < 35                                                     -
    //  5  Khayba    photographed Salma without permission, OR exposed Meryem's  Silence
    //               letters, OR bought the DELF subject, OR used the deleted
    //               "je t'a..." against her.  Ensemble is withheld, never shown.
    //  4  Paris     Salma confiance >= 80 AND he let her choose (trace          Revenir
    //               "laisse-choisir"), and not Khayba.
    //  3  Secret    found Meryem's letters AND Fatima's pages AND Lina's photos  Maison
    //               AND kept Salma's secret.
    //  2  Rebelle   rebel score >= 3: laughed with Salma, stood against Karim,   Libre
    //               stood against her father, chose the street and the cafe
    //               over the official route.
    //  1  Poli      Salma confiance >= 60 AND respect >= 60, DELF subject not    Transmettre
    //               bought, Salma never photographed without permission, and
    //               he chose to speak politely and honestly (trace "poli").
    //  6  Amis      everything else, romance low but the centre not lost.       Presque
    //
    // Centre axis, computed apart from the above:
    //   Ferme   the DELF subject was bought, or the letters were exposed
    //   Cafe    the Rebelle gate matched (the cafe became the school)
    //   Fragile the centre survives but the ending is Amis or Secret
    //   Vivant  Poli or Paris
    public static class Endings
    {
        public const int FinalDay = 35;
        const int High = 60;
        const int VeryHigh = 80;

        static bool Has(PlayerState s, string traceId)
        {
            return s != null && s.HasTrace(traceId);
        }

        static bool PhotographedSalmaWithoutPermission(PlayerState s)
        {
            if (s == null || s.photosWithoutAsking == null) return false;
            for (int i = 0; i < s.photosWithoutAsking.Count; i++)
            {
                string p = s.photosWithoutAsking[i];
                if (p != null && p.ToLowerInvariant().Contains("salma")) return true;
            }
            return false;
        }

        public static bool BoughtDelfSubject(PlayerState s)
        {
            return s != null && s.delfSubject == 1;
        }

        // The four ways to lose her, each one a thing the player did, not a stat.
        public static bool IsKhayba(PlayerState s)
        {
            if (s == null) return false;
            return PhotographedSalmaWithoutPermission(s)
                || Has(s, "lettres-exposees")
                || BoughtDelfSubject(s)
                || Has(s, "je-ta-utilise");
        }

        // The rebel path is a count of what he did, not a mood.
        public static int RebelScore(PlayerState s)
        {
            if (s == null) return 0;
            int n = 0;
            if (Has(s, "rire-salma")) n++;      // laughed with her, not at her
            if (Has(s, "karim-face")) n++;      // stood against Karim
            if (Has(s, "baba-face")) n++;       // stood against her father
            if (Has(s, "rue-choisie")) n++;     // chose the street and the cafe
            return n;
        }

        public static bool FoundEverything(PlayerState s)
        {
            return Has(s, "lettres-meryem") && Has(s, "pages-fatima") && Has(s, "photos-lina");
        }

        public static CentreState Centre(PlayerState s, EndingId id)
        {
            if (BoughtDelfSubject(s) || Has(s, "lettres-exposees")) return CentreState.Ferme;
            if (id == EndingId.Rebelle) return CentreState.Cafe;
            if (id == EndingId.Poli || id == EndingId.Paris) return CentreState.Vivant;
            return CentreState.Fragile;
        }

        // One function, both axes.
        public static EndingResult Evaluate(PlayerState s)
        {
            var r = new EndingResult { id = EndingId.Aucune, word = "", title = "", reason = "jour " + (s != null ? s.day : 0) };
            if (s == null || s.day < FinalDay) return r;

            var salma = s.Rel("salma");
            int conf = salma.confiance, resp = salma.respect, tend = salma.tendresse;

            if (IsKhayba(s))
            {
                r.id = EndingId.Khayba; r.word = "Silence"; r.title = "Message mmsou7";
                r.reason = PhotographedSalmaWithoutPermission(s) ? "photo de Salma sans permission"
                    : Has(s, "lettres-exposees") ? "lettres de Meryem exposees"
                    : BoughtDelfSubject(s) ? "sujet du DELF achete"
                    : "la phrase supprimee utilisee contre elle";
            }
            else if (conf >= VeryHigh && Has(s, "laisse-choisir"))
            {
                r.id = EndingId.Paris; r.word = "Revenir"; r.title = "Paris et retour";
                r.reason = "confiance " + conf + ", il l'a laissee choisir";
            }
            else if (FoundEverything(s) && Has(s, "secret-salma"))
            {
                r.id = EndingId.Secret; r.word = "Maison"; r.title = "Bibliotheque dar jeddek";
                r.reason = "lettres, pages, photos, et le secret garde";
            }
            else if (RebelScore(s) >= 3)
            {
                r.id = EndingId.Rebelle; r.word = "Libre"; r.title = "Le centre dans le cafe";
                r.reason = "score rebelle " + RebelScore(s);
            }
            else if (conf >= High && resp >= High && Has(s, "poli"))
            {
                r.id = EndingId.Poli; r.word = "Transmettre"; r.title = "Ostada jdad";
                r.reason = "confiance " + conf + ", respect " + resp + ", il a parle avec politesse";
            }
            else
            {
                r.id = EndingId.Amis; r.word = "Presque"; r.title = "Sahb ghir";
                r.reason = "romance basse (confiance " + conf + ", tendresse " + tend + ")";
            }

            r.centre = Centre(s, r.id);
            Debug.Log("[L7it] ending " + r.id + " (" + r.title + ") word=" + r.word + " centre=" + r.centre + " because " + r.reason);
            return r;
        }

        // The wall's last line. Separate on purpose: the ending word is what the player reads
        // when everything else has been counted.
        public static string FinalWord(PlayerState s)
        {
            return Evaluate(s).word;
        }

        // Put the ending on the wall: the final word appears, and on Khayba "Ensemble" is
        // withheld - not faded, never shown at all.
        public static void ApplyToWall(PlayerState s)
        {
            if (s == null) return;
            var e = Evaluate(s);
            if (e.id == EndingId.Aucune) return;

            if (e.id == EndingId.Khayba)
            {
                var w = s.Word("Ensemble");
                w.state = (int)WordState.Withheld;
                w.fade = 1f;
            }
            else if (e.id != EndingId.Amis)
            {
                s.Word(e.word);
            }
            s.Save();
        }
    }
}
