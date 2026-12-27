using System.Collections.Generic;
using UnityEngine;

namespace L7it
{
    // One place in the quartier. This table is the map of the game: the minimap reads it, the
    // waypoint reads it, the objective line reads it, and every later system will read it too.
    // Positions are taken from World.cs where the street already knows them, and marked unknown
    // where the geometry does not exist yet, so nobody invents a coordinate and believes it.
    public class Place
    {
        public string id;
        public string label;      // the name the player reads, in French
        public Vector3 pos;
        public bool known;        // false = the set does not exist yet, the position is a guess
        public string what;       // what the player is supposed to do there, one sentence
    }

    public static class Places
    {
        // From World.cs: RoadHalf 5.2, FacadeX 8.4, SidewalkY 0.16, MedinaEnd -20, CentreStart 40,
        // SpawnPoint (-3.2, 0.2, -45). Fatima's stall sits at FacadeX - 1.5, z -43.
        public static readonly List<Place> All = new List<Place>
        {
            new Place { id = "spawn",  label = "Le point de départ", pos = new Vector3(-3.2f, 0.2f, -45f), known = true,
                        what = "C'est ici que la journée commence." },
            new Place { id = "fatima", label = "Fatima", pos = new Vector3(6.9f, 0.2f, -43f), known = true,
                        what = "Parle à Fatima." },
            new Place { id = "dar",    label = "Dar Hassan", pos = new Vector3(8.4f, 0.2f, -45f), known = true,
                        what = "Entre dans la maison de ton grand-père." },
            new Place { id = "bab",    label = "Le bab", pos = new Vector3(0f, 0.2f, -20f), known = true,
                        what = "Traverse le bab, la rue continue." },
            new Place { id = "cafe",   label = "Le café Al Amal", pos = new Vector3(8.4f, 0.2f, -11f), known = true,
                        what = "Assieds-toi au café et écoute." },
            // From World.LandmarkAt: the centre is the landmark on the LEFT frontage between z 11 and 24,
            // so x is -FacadeX and z is the middle of that stretch. CentreStart = 40 is where the
            // street's centre zone begins, not where the building is.
            new Place { id = "centre", label = "Le Centre de Français", pos = new Vector3(-8.4f, 0.2f, 17.5f), known = true,
                        what = "Va au Centre de Français." },
            new Place { id = "souk",   label = "Le souk", pos = new Vector3(-8.4f, 0.2f, 20f), known = false,
                        what = "Le souk n'est pas encore construit." }
        };

        // The one place the player is being sent to. One objective at a time, one sentence.
        public static string ObjectiveId = "fatima";

        public static Place Objective { get { return ById(ObjectiveId); } }

        public static Place ById(string id)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i].id == id) return All[i];
            return null;
        }

        public static Place Nearest(Vector3 p)
        {
            Place best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < All.Count; i++)
            {
                float d = (All[i].pos - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = All[i]; }
            }
            return best;
        }

        public static void SetObjective(string id)
        {
            if (ById(id) == null)
            {
                Debug.LogWarning("[L7it] no place named " + id);
                return;
            }
            ObjectiveId = id;
            Debug.Log("[L7it] objective -> " + id);
        }

        // What the corner of the screen says. One sentence, in French, no quest log.
        public static string ObjectiveLine
        {
            get
            {
                var p = Objective;
                if (p == null) return "";
                return p.what;
            }
        }
    }
}
