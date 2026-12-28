using System.Collections.Generic;

namespace L7it
{
    public class SceneEntry
    {
        public string id;
        public string title;
        public bool playable;
        public string note;
    }

    // The first hour, in his words. French exactly as he wrote it; do not paraphrase.
    public static class Scenes
    {
        // Honest inventory: playable means the player can walk up to it in this build.
        public static readonly List<SceneEntry> Index = new List<SceneEntry>
        {
            new SceneEntry { id = "1",  title = "Bonjour sur le mur",            playable = true,  note = "trois choix, trace photo de Lina" },
            new SceneEntry { id = "2",  title = "Fatima et les fleurs",          playable = true,  note = "trois fleurs, trace par couleur" },
            new SceneEntry { id = "3",  title = "Omar et la boulangerie",        playable = true,  note = "trois reponses, traces differentes" },
            new SceneEntry { id = "4",  title = "Jour 1 matin: le centre",       playable = true,  note = "salle de classe: Bennis, Salma, trois reponses" },
            new SceneEntry { id = "4b", title = "Jour 1 après-midi: Omar",       playable = true,  note = "lavabo, savon, photo de Lina" },
            new SceneEntry { id = "4c", title = "Jour 1 soir: Salma au mur",     playable = true,  note = "ses trois lignes, puis la journee se termine" },
            new SceneEntry { id = "5",  title = "L'ombre de Joundy",             playable = true,  note = "l'ombre disparait, empreinte + trace" },
            new SceneEntry { id = "6",  title = "Oser + Salma a la porte",       playable = false, note = "oser est jouable; Salma a la porte ne l'est pas" },
            new SceneEntry { id = "7",  title = "Camp du parc, domino de mots",  playable = false, note = "ecrit, pas encore saisi" },
            new SceneEntry { id = "8",  title = "Les Anglicismes au cafe",       playable = false, note = "ecrit, pas encore saisi" },
            new SceneEntry { id = "9",  title = "Omar et son frere musicien",    playable = false, note = "ecrit, pas encore saisi" },
            new SceneEntry { id = "10", title = "Salma derriere le centre",      playable = false, note = "ecrit, pas encore saisi" },
            new SceneEntry { id = "11", title = "Nadia pose sa question",        playable = false, note = "ecrit, pas encore saisi" },
            new SceneEntry { id = "12", title = "Train des dictionnaires",       playable = false, note = "ecrit; wanted + indice F prevus" },
            new SceneEntry { id = "13", title = "Festival, doublage",            playable = false, note = "ecrit, pas encore saisi" },
            new SceneEntry { id = "14", title = "Sara en France",                playable = false, note = "ecrit; page au F" },
            new SceneEntry { id = "15", title = "Yassine et le marche noir",     playable = false, note = "ecrit, pas encore saisi" },
            new SceneEntry { id = "16", title = "Mehdi imite Larbi",             playable = false, note = "ecrit, pas encore saisi" },
            new SceneEntry { id = "17", title = "La lettre de Bennis",           playable = false, note = "ecrit, pas encore saisi" },
            new SceneEntry { id = "18", title = "Madame Conditionnel",           playable = false, note = "ecrit, pas encore saisi" },
        };

        public static int PlayableCount()
        {
            int n = 0;
            for (int i = 0; i < Index.Count; i++) if (Index[i].playable) n++;
            return n;
        }

        public static class Bonjour
        {
            public const string Title = "Bonjour";
            public const string Body =
                "Sur le mur en face de la maison, un mot en or : Bonjour.\n\n" +
                "Il tremble un peu, comme s'il attendait que tu le dises.\n\n" +
                "— Dis-le. Ou passe, et il s'effacera.";
            public static readonly string[] Choices =
            {
                "Le dire fort",
                "Le dire tout bas",
                "Passer, puis revenir et le dire vite",
            };
            public static readonly string[] Outcomes =
            {
                "Tu le dis fort. Le mot grandit et devient plus dore. Un petit garcon rit et le repete après toi.",
                "Tu le dis tout bas. Il reste, mais faible, aussi faible et aussi effraye que toi.",
                "Tu passes, puis tu reviens et tu le dis vite. Il revient, un peu incomplet.",
            };
        }

        public static class Fleurs
        {
            public const string Title = "Fatima et les fleurs";
            public const string Body =
                "« Les fleurs ne crient pas, mais elles disent tout. »\n\n" +
                "— Tu veux offrir une fleur a qui ?\n\n" +
                "Rouge, blanche, jaune.";
            public static readonly string[] Choices =
            {
                "La rouge",
                "La blanche",
                "La jaune",
            };
            public static readonly string[] Outcomes =
            {
                "Le rouge dit l'amour. Mais l'amour fait aussi peur.\n\n— Combien ca coute ? — Aujourd'hui, un mot.\n\nTu dis : Bonjour. La fleur est a toi.",
                "Le blanc dit la paix. Donne-la a quelqu'un qui crie trop fort.\n\n— Combien ca coute ? — Aujourd'hui, un mot.\n\nTu dis : Bonjour. La fleur est a toi.",
                "Le jaune dit l'amitie. Donne-la a quelqu'un qui rit quand il a peur.\n\n— Combien ca coute ? — Aujourd'hui, un mot.\n\nTu dis : Bonjour. La fleur est a toi.",
            };
        }

        public static class Boulangerie
        {
            public const string Title = "Omar et la boulangerie";
            public const string Body =
                "Omar entre et lance, fort : « Je veux un croissant ! Vite ! »\n\n" +
                "Le boulanger s'arrete.\n\n" +
                "— Tu veux ? Ou tu demandes ?\n\n" +
                "Omar se tourne vers toi, perdu.";
            public static readonly string[] Choices =
            {
                "« Pardon, il voudrait un croissant, s'il vous plait. »",
                "« Il veut un croissant, mais il a faim, alors il crie. »",
                "« Le croissant, s'il vous plait. Omar a oublie la politesse a la maison. »",
            };
            public static readonly string[] Outcomes =
            {
                "Le boulanger donne le croissant a Omar. Et il t'en donne un aussi : la premiere fois c'est gratuit, la deuxieme fois c'est toi qui parles.",
                "Le boulanger rit malgre lui et tend le croissant. « D'accord. Mais la prochaine fois, tu demandes. »",
                "Tout le monde rit, Omar le premier. Le boulanger te donne deux croissants.",
            };
        }

        public static class Jour1
        {
            public const string Matin =
                "L'odeur de la craie, des livres et du cafe du professeur.\n\n" +
                "Bennis entre, strict, bien habille.\n\n" +
                "— Bonjour. Je m'appelle... A toi.\n\n" +
                "Tu dis ton nom en français et tu te trompes. La classe rit, doucement.\n\n" +
                "Salma repond après toi, parfaitement, sans regarder personne.";
            public static readonly string[] MatinChoices =
            {
                "Pour le travail",
                "Pour voyager",
                "Pour mon grand-père",
            };
            public static readonly string[] MatinOutcomes =
            {
                "Bennis hoche la tete. « Le travail. C'est honnete. »",
                "Bennis sourit a peine. « Voyager. Alors tu apprendras vite. »",
                "Bennis se tait. Il efface la phrase qu'il allait ecrire.\n\n— Parler, ce n'est pas etre parfait. Parler, c'est oser.",
            };

            public const string TitreApresMidi = "Omar et le lavabo";
            public const string ApresMidi =
                "Devant le centre, Omar se lave le visage au lavabo.\n\n" +
                "— Je suis beau, donc je parle bien.\n\n" +
                "Il se retourne trop vite, se cogne a la porte, et son visage se remplit de savon.\n\n" +
                "Lina est la, appareil en main. Elle ne photographie pas Omar. Elle te photographie toi, en train de rire.";
            public static readonly string[] ApresMidiChoices =
            {
                "Rire avec lui",
                "L'aider a s'essuyer",
                "Le prendre en photo, aussi",
            };
            public static readonly string[] ApresMidiOutcomes =
            {
                "Omar rit encore plus fort. « Voila, tu ris. C'est déjà du français. »",
                "Il te regarde, et il arrete de jouer. « Merci, sahbi. »",
                "Lina baisse son appareil. « Non. Celui-la, c'est le tien. »",
            };

            public const string TitreSoir = "Salma devant le mur";
            public const string Soir =
                "Le soir, devant le mur de la maison, Salma regarde le mot Bonjour.\n\n" +
                "— Tu l'as dit aujourd'hui. Même avec des erreurs.\n\n" +
                "— C'était horrible.\n\n" +
                "— Non. C'était vivant. Horrible, c'est quand on se tait.\n\n" +
                "Elle part, et laisse derriere elle une odeur de fleurs.";
        }

        public static class Classe
        {
            public const string Title = "Premier jour au centre";
            public const string Body =
                "L'odeur de la craie, des livres et du cafe du professeur.\n\n" +
                "Bennis entre, strict, bien habille.\n\n" +
                "— Ici, on parle français. La darija reste a la porte.\n\n" +
                "Omar, tout bas : « La darija reste a la porte, mais moi je suis entre avec elle. »\n\n" +
                "Bennis ecrit OSER au tableau. Salma repond la premiere, une phrase complete, sans une faute. La classe se tait.\n\n" +
                "Puis Bennis se tourne vers toi :\n\n" +
                "— Pourquoi tu veux apprendre le français ?";
            public static readonly string[] Choices =
            {
                "Pour le travail",
                "Pour voyager",
                "Pour mon grand-père",
            };
            public static readonly string[] Outcomes =
            {
                "Bennis hoche la tete. « Le travail. C'est honnete. »",
                "Bennis sourit a peine. « Voyager. Alors tu apprendras vite, parce que tu voudras partir. »",
                "Bennis se tait. Il regarde le tableau, puis efface la phrase qu'il allait ecrire. Salma le remarque. Omar chuchote : qu'est-ce que tu lui as fait ?\n\n— Parler, ce n'est pas etre parfait. Parler, c'est oser.",
            };
        }

        public static class Oser
        {
            public const string Title = "Oser, sur le mur du centre";
            public const string Body =
                "En passant devant le mur du centre, un mot en or : oser.\n\n" +
                "Il attend, comme les autres.";
            public static readonly string[] Choices =
            {
                "Le dire devant les gens",
                "Le dire tout bas",
                "L'ecrire dans le carnet des fautes",
            };
            public static readonly string[] Outcomes =
            {
                "Omar le repete fort. Une vieille dame rit et dit : bravo les enfants.",
                "Omar : « Plus fort, sahbi. Le mot a peur aussi. »",
                "Le mot sur le mur diminue, mais le mot dans le carnet parle.",
            };
        }
    }
}
