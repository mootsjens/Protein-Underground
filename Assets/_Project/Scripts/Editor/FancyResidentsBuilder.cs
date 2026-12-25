using System.Collections.Generic;
using System.Linq;
using ProteinUnderground.Economy;
using ProteinUnderground.Sales;
using ProteinUnderground.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using static ProteinUnderground.Editor.MoreCustomersBuilder;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// People who live in the later areas and spend their time there: the second wave of customers moves in, four new ones join them
    /// in Crown Park, and each area gets two strollers and a few more meeting spots. Run it after the second wave. Only adds what is
    /// missing and sets the looks and hangouts below; roster order and saved spot numbers stay as they are. Safe to run again.
    /// Their looks are in <see cref="NpcRosterBuilder"/>.
    /// </summary>
    public static class FancyResidentsBuilder
    {
        // Who lives where, and the pavement they call their own: out of the doorways and well apart.
        static readonly (string file, TownArea area, float x, float z)[] k_Residents =
        {
            ("Bernard", TownArea.MapleHeights, -6.3f, 87), ("Ingrid", TownArea.MapleHeights, 6.3f, 87),
            ("Bibi", TownArea.MapleHeights, -6.3f, 105), ("Mo", TownArea.MapleHeights, 6.3f, 105),
            ("Otis", TownArea.MapleHeights, 5.6f, 122), ("Norman", TownArea.MapleHeights, -5.6f, 122),
            ("Viktor", TownArea.CrownPark, 50, 120.3f), ("Beatrix", TownArea.CrownPark, 55, 129.7f),
            ("Reginald", TownArea.CrownPark, 33.5f, 129.7f), ("Odette", TownArea.CrownPark, 72, 120.6f),
            ("Barnaby", TownArea.CrownPark, 33.5f, 120.3f), ("Contessa", TownArea.CrownPark, 71.5f, 129.6f),
        };

        static readonly (string from, string to, int loyalty)[] k_Introductions =
        {
            ("Gary", "Reginald", 60), ("Priya", "Odette", 60), ("Viktor", "Barnaby", 45), ("Beatrix", "Contessa", 45),
        };

        static readonly (string name, TownArea area, float x, float z)[] k_Spots =
        {
            ("Inside the Maple Heights arch", TownArea.MapleHeights, -5.5f, 69),
            ("Maple Square's west hedge", TownArea.MapleHeights, -14, 126),
            ("Inside the Crown Park gates", TownArea.CrownPark, 30.5f, 125),
            ("Behind the Minister's hedge", TownArea.CrownPark, 76, 138),
        };

        static readonly (string name, int colour, TownArea area, string[] likes, int budget, float regime, float x, float z)[] k_Strollers =
        {
            ("Percival Sprout", 0x4F7F5E, TownArea.MapleHeights, new[] { "Eggs", "Powder/ProteinBars" }, 45, .45f, -6, 96),
            ("Dahlia Greenwich", 0xF6C9D8, TownArea.MapleHeights, new[] { "Milk", "Powder/ProteinShake" }, 50, .3f, 6, 113),
            ("Lord Fennel", 0x7C2430, TownArea.CrownPark, new[] { "Eggs", "Whey" }, 80, .48f, 42, 129.7f),
            ("Debutante Daisy", 0x3F6FD8, TownArea.CrownPark, new[] { "Powder/ProteinShake", "Whey" }, 70, .2f, 62, 120.3f),
        };

        // Corners of the pavements each area's strollers keep to.
        internal static (Vector2 min, Vector2 max) Stroll(TownArea area) => area == TownArea.Harbour
            ? (new Vector2(74, 168), new Vector2(129, 179)) : area == TownArea.Ministry
            ? (new Vector2(-64, 112), new Vector2(-34, 138)) : area == TownArea.CrownPark
            ? (new Vector2(29, 119.5f), new Vector2(75, 130.5f)) : (new Vector2(-8, 67), new Vector2(8, 130));

        [MenuItem("Protein Underground/Characters/Add Residents of the Later Areas", priority = 42)]
        public static void SetupMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Debug.Log(Setup());
        }

        /// <summary>For batch mode (-executeMethod).</summary>
        public static void SetupBatch()
        {
            var result = Setup();
            Debug.Log(result);
            if (result.Contains("failed"))
                EditorApplication.Exit(1);
        }

        public static string Setup()
        {
            var roster = AssetDatabase.LoadAssetAtPath<CustomerRoster>("Assets/_Project/Data/CustomerRoster.asset");
            var citizens = AssetDatabase.LoadAssetAtPath<CitizenRoster>("Assets/_Project/Data/CitizenRoster.asset");
            if (roster == null || citizens == null || Customer("Beatrix") == null)
                return "Residents failed: add the second wave of customers first.";
            foreach (var customer in Create())
                if (!roster.Customers.Contains(customer))
                    roster.Customers.Add(customer);
            foreach (var (from, to, loyalty) in k_Introductions)
                SalesSetupBuilder.AddReferral(Customer(from), Customer(to), loyalty);
            foreach (var (file, area, x, z) in k_Residents)
            {
                var customer = Customer(file);
                customer.Area = area;
                customer.AreaHangout = new Vector3(x, 0, z);
                EditorUtility.SetDirty(customer);
            }
            Customer("Otis").Bio = "Fished at the duck pond for thirty years, until fishing was banned. Now he sits by the Maple Square fountain and calls it 'holding a stick near water'.";
            foreach (var s in k_Strollers)
            {
                if (citizens.Citizens.Any(c => c.DisplayName == s.name)) continue;
                citizens.Citizens.Add(new CitizenProfile
                {
                    DisplayName = s.name, Color = NpcRosterBuilder.Colour(s.colour), Area = s.area, Budget = s.budget, RegimeLoyalty = s.regime,
                    Likes = s.likes.Select(Product).Where(p => p != null).ToList(),
                });
            }
            EditorUtility.SetDirty(roster);
            EditorUtility.SetDirty(citizens);
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != GreyboxBuilder.ScenePath)
                scene = EditorSceneManager.OpenScene(GreyboxBuilder.ScenePath, OpenSceneMode.Single);
            var root = GameObject.Find("Sales");
            var director = Object.FindAnyObjectByType<SalesDirector>();
            if (root == null || director == null)
                return "Residents failed: no Sales in the scene.";

            var town = roster.Get(0).HomePosition;
            foreach (var place in k_Residents.Select(r => (r.file, r.x, r.z)).Concat(k_Spots.Select(s => (s.name, s.x, s.z)))
                         .Concat(k_Strollers.Select(s => (s.name, s.x, s.z)))
                         .Concat(roster.Customers.Skip(16).Select(c => (c.name + "'s first hangout", c.HomePosition.x, c.HomePosition.z))))
                if (!Reaches(new Vector3(place.Item2, 0, place.Item3), town))
                    return $"Residents failed: {place.Item1} can't be reached on the NavMesh.";

            for (var i = 0; i < roster.Count; i++)
            {
                var name = $"Customer_{roster.Get(i).Id}";
                if (root.transform.Find(name) == null)
                    SalesSetupBuilder.BuildCustomerNpc(root.transform, roster.Get(i), i);
                if (roster.Get(i).Area == TownArea.Burrows) continue;
                var npc = root.transform.Find(name);
                npc.position = roster.Get(i).AreaHangout;
                Dress(npc);
            }
            var people = root.transform.Find("Citizens");
            foreach (var s in k_Strollers)
            {
                var i = citizens.Citizens.FindIndex(c => c.DisplayName == s.name);
                if (people.Find($"Citizen_{i}") != null) continue;
                var so = new SerializedObject(StreetSetupBuilder.BuildCitizen(people, citizens.Get(i), i, new Vector3(s.x, 0, s.z)));
                var (min, max) = Stroll(s.area);
                so.FindProperty("m_WanderMin").vector2Value = min;
                so.FindProperty("m_WanderMax").vector2Value = max;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            AddSpots(root.transform, director);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"Residents: {roster.Count} customers, {citizens.Count} citizens, {director.SpotCount} meeting spots.";
        }

        static void Dress(Transform npc)
        {
            var model = npc.GetComponent<ModularNpc>();
            NpcRosterBuilder.ApplyDefault(model);
            model.Refresh();
            EditorUtility.SetDirty(model);
        }

        internal static bool Reaches(Vector3 place, Vector3 town)
        {
            var path = new NavMeshPath();
            return NavMesh.SamplePosition(place, out var hit, .7f, NavMesh.AllAreas)
                && NavMesh.CalculatePath(hit.position, town, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        // Always at the end: orders in saves hold the number of their spot.
        static void AddSpots(Transform root, SalesDirector director)
        {
            var so = new SerializedObject(director);
            var spots = so.FindProperty("m_Spots");
            foreach (var (name, area, x, z) in k_Spots)
            {
                if (Object.FindObjectsByType<MeetingSpot>().Any(s => s.DisplayName == name)) continue;
                var go = new GameObject($"Spot_{name}");
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(x, 0, z);
                var spot = go.AddComponent<MeetingSpot>();
                spot.requiresMapleHeights = area == TownArea.MapleHeights;
                spot.requiresCrownPark = area == TownArea.CrownPark;
                var label = new SerializedObject(spot);
                label.FindProperty("m_DisplayName").stringValue = name;
                label.ApplyModifiedPropertiesWithoutUndo();
                spots.arraySize++;
                spots.GetArrayElementAtIndex(spots.arraySize - 1).objectReferenceValue = spot;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The four who only live in Crown Park. In roster order.</summary>
        static List<CustomerDefinition> Create()
        {
            var eggs = Product("Eggs");
            var milk = Product("Milk");
            var whey = Product("Whey");
            var powder = Product("Powder/HomemadePowder");
            var shake = Product("Powder/ProteinShake");
            var bars = Product("Powder/ProteinBars");
            return new List<CustomerDefinition>
            {
                Make("Reginald", "Sir Reginald", 0x27463F, c =>
                {
                    c.Bio = "Owned nine butcher's shops and one monocle. The regime took the shops. Rents Officer Gary's spare room and introduces him to visitors as 'my man'.";
                    Wants(c, eggs, whey, bars);
                    Orders(c, 2, 4, 130, .3f, .2f, .15f);
                    Home(c, "1 Crown Avenue", -6, 20);
                    c.OrderLines = new[]
                    {
                        "Thistlewick here. {amount}, if you please. ${price}. {spot}, {time}. I shall be the one in the hat.",
                        "Dear boy, or madam, or both. {amount}. ${price}. {spot}, {time}. Bring it in something that isn't a bucket.",
                    };
                    c.SpecialLines = new[]
                    {
                        "The Old Butchers' Dinner is tomorrow. We toast absent sausages. {amount}, ${price}. {spot}, {time}. ${bonus} if you're punctual. The sausages never were.",
                        "I have challenged a man to a duel. Arm-wrestling, at dawn. {amount}. ${price}, and ${bonus} for promptness. {spot}, {time}.",
                    };
                    c.IntroLine = "{referrer}, who is technically my landlord, tells me you supply the old goods. I wept into my monocle. It holds quite a lot.";
                    c.ThanksLine = "Capital. I haven't felt this alive since the great gammon sale.";
                    c.AnnoyedLine = "I stood there like a lamp post. A dog agreed.";
                    c.LateLine = "Late, sir. In my shops we hung things for less.";
                    c.SpookedLine = "A constable. I shall pretend to be a statue. I have the hat for it.";
                    c.ArcLines = new[]
                    {
                        "Walked past my first shop today. They sell cushions now. I bought one. It is shaped like a ham. I believe somebody in there remembers.",
                        "The cushion people have a back room. In it: my old counter, my old scales, my old apprentice. He is sixty. He cried on a cushion.",
                        "Thistlewick and Company is open again, two nights a week, behind the cushions. Everyone there says your name very quietly. It sounds rather grand.",
                    };
                    Gift(c, ArcGift.Reputation, 60);
                    c.SizeLines = new[]
                    {
                        "Raised my hat to a lady and tore the brim clean off. She was very decent about it.",
                        "My monocle no longer falls out. My cheek simply holds it. I have tried shouting.",
                        "The tailor measured my neck and sat down. He says I am now 'mostly collar'.",
                    };
                    Runner(c, .2f, .5f, .95f, 45, 30, .5f, 1.5f,
                        "Carries it all under the top hat. Officers salute first and think later.",
                        "I find myself between fortunes. I own a cane, a tall hat and a great deal of nerve. Two of those have a false bottom.");
                }),
                Make("Odette", "Madame Odette", 0x1F8A6B, c =>
                {
                    c.Bio = "The town's last opera singer. The Ministry only permits songs about vegetables. Rehearses above Priya's flat, at length. Can crack a jar of protein with a high C.";
                    Wants(c, shake, milk, whey);
                    Orders(c, 2, 4, 110, .25f, .5f, .1f);
                    Home(c, "4 Crown Avenue", 6, -35);
                    c.OrderLines = new[]
                    {
                        "Darling! The voice is a muscle and mine is STARVING. {amount}, ${price}. {spot}, {time}. Applaud when you see me.",
                        "Act one: I am hungry. Act two: {amount}, ${price}. Act three: {spot}, {time}. Do not miss act three.",
                    };
                    c.SpecialLines = new[]
                    {
                        "Opening night of 'The Marrow of Seville'. Four hours. I play the marrow. {amount}, ${price}. {spot}, {time}. ${bonus} if you make your entrance on time.",
                        "The understudy has been seen chewing. I must be magnificent. {amount}. ${price}, and ${bonus} for perfect timing. {spot}, {time}.",
                    };
                    c.IntroLine = "{referrer} banged on my ceiling, darling. I thought it was applause. It was your number, on a note. Bravo.";
                    c.ThanksLine = "Bravissimo! I shall hold the next note until Thursday.";
                    c.AnnoyedLine = "You left me on an empty stage, darling. I sang anyway. The bins were moved.";
                    c.LateLine = "Late! Even the overture had finished. The overture is me, humming.";
                    c.SpookedLine = "A critic! In uniform! Exit, stage left.";
                    c.ArcLines = new[]
                    {
                        "I held a note at rehearsal and the portrait of the Minister fell down. They hung it back up. I have found the note again.",
                        "People stand under my window at night now. They don't clap. They flex along. It is the most beautiful thing I have ever seen.",
                        "Full house last night. I sang the forbidden aria, 'O Omelette'. Nobody reported it. Forty people paid double. Your share, darling.",
                    };
                    Gift(c, ArcGift.Cash, 150);
                    c.SizeLines = new[]
                    {
                        "I took a deep breath and three buttons left the theatre.",
                        "The tenor is supposed to carry me off in act two. We have swapped.",
                        "They've moved the orchestra back two rows. When I bow there is a draught.",
                    };
                    Runner(c, .4f, .1f, .8f, 50, 20, 1.5f, 1f,
                        "You can hear her coming from two streets away. So can everybody else.",
                        "I know every stage door in this town, darling, and every stage door has an alley. Let me tour for you.");
                }),
                Make("Barnaby", "Barnaby Goldsworth III", 0x7A4FC0, c =>
                {
                    c.Bio = "Heir to the Goldsworth tofu fortune. Hates tofu. Came to Viktor's for a weekend, four years ago. Has never carried anything himself and is keen to start.";
                    Wants(c, whey, whey, bars, shake);
                    Orders(c, 3, 5, 150, .2f, .85f, .2f);
                    Home(c, "3 Crown Avenue", -6, -25);
                    c.OrderLines = new[]
                    {
                        "yo it's the Third. {amount}. ${price}, money's no object, it's Father's. {spot}, {time}",
                        "need {amount} for the look. ${price}. {spot}, {time}. i'll be the coat",
                    };
                    c.SpecialLines = new[]
                    {
                        "Father's visiting. he must NOT see arms like these on a tofu man. unless they're HUGE. {amount}, ${price}. {spot}, {time}. ${bonus} if you're quick",
                        "yacht party. no sea, no yacht, still going. {amount}. ${price} plus ${bonus} if it's there before the ice melts. {spot}, {time}",
                    };
                    c.IntroLine = "{referrer} says I'm to stop drinking his shakes and get my own dealer. so. hi. do you take cufflinks";
                    c.ThanksLine = "legend. putting you in the will. it's a small will. it's mostly coats.";
                    c.AnnoyedLine = "i waited OUTSIDE. where the weather is.";
                    c.LateLine = "late, but like, fashionably? no. just late.";
                    c.SpookedLine = "someone's looking and it's not at the coat. i'm out.";
                    c.ArcLines = new[]
                    {
                        "went to see the tofu factory i own. nobody there has eaten lunch in a year. i asked what they'd like. they looked at the door first.",
                        "started a canteen at the factory. i made the eggs myself. it took nine tries. somebody shook my hand. nobody's ever done that without wanting the coat.",
                        "Father cut me off. sold the third-best coat. the canteen stays open and you're the supplier. here's the first payment. earned it. weird feeling. good weird.",
                    };
                    Gift(c, ArcGift.Cash, 180);
                    c.SizeLines = new[]
                    {
                        "carried my own suitcase today. it was empty but STILL.",
                        "the coat doesn't close anymore. the coat was the whole point of me. i think i'm fine??",
                        "Viktor asked ME to spot HIM. i had to go and sit in the garden for a bit.",
                    };
                    Runner(c, .6f, .15f, .35f, 40, 0, 1.3f, 1.8f,
                        "Very quick, very purple. Has never understood that money belongs to people.",
                        "so what if i, like, WORKED. is that a thing people do. i'd be so good. i've got pockets.");
                }),
                Make("Contessa", "The Contessa", 0xB23A3A, c =>
                {
                    c.Bio = "Lady Beatrix's great-aunt. Eighty-one. Nobody knows what she is Contessa of. Runs a card game in the east wing where the smallest chip is an egg.";
                    Wants(c, eggs, eggs, powder, milk);
                    Orders(c, 3, 5, 140, .15f, .05f, .05f);
                    Home(c, "2 Crown Avenue", 6, 20);
                    c.OrderLines = new[]
                    {
                        "Sit. No, stand. {amount}. ${price}. {spot}, {time}. I don't haggle. I outlive people.",
                        "The Contessa calls. {amount}, ${price}. {spot}, {time}. Come alone or come funny.",
                    };
                    c.SpecialLines = new[]
                    {
                        "Big game tomorrow. The Minister's dentist is in, and he bluffs like a child. {amount}, ${price}. {spot}, {time}. ${bonus} if the chips are there on time.",
                        "My fourth husband's funeral is tomorrow. He's fine, he just likes a party. {amount}. ${price}, plus ${bonus} if you're prompt. {spot}, {time}.",
                    };
                    c.IntroLine = "My niece {referrer} has shoulders all of a sudden. She talked in under a minute. So. You're the one. You look cheap. I like it.";
                    c.ThanksLine = "Good. If you ever need somebody ruined, ask me over tea.";
                    c.AnnoyedLine = "I'm eighty-one. You don't get to waste my afternoon. I might need it.";
                    c.LateLine = "Late. My second husband was late once.";
                    c.SpookedLine = "Uniform, by the hedge. I'll go and faint on him. You run along.";
                    c.ArcLines = new[]
                    {
                        "Won an officer's whistle at cards. Then his hat. Then his Thursdays. He's mine on Thursdays now.",
                        "Half the police station owes me eggs. They come and apologise in order of rank. I haven't had this much fun since the war, and I won't say which.",
                        "I've called in the debts. For a while they'll look at their shoes when your people walk by. That one's on the house. The next one isn't.",
                    };
                    Gift(c, ArcGift.CoolDistrict, 40);
                    c.SizeLines = new[]
                    {
                        "I slammed down four aces and the table went through the floor. They counted.",
                        "The cane is for show now. So was the limp. Tell nobody about the limp.",
                        "Beat the Minister's dentist at arm-wrestling as well. He was using both arms. And his assistant.",
                    };
                    Runner(c, .1f, .95f, .6f, 55, 50, .2f, 2f,
                        "Nobody has ever searched her. Nobody has ever dared to ask. She counts very fast.",
                        "I'm bored, I'm eighty-one and this coat has eleven pockets. Pay me and don't ask what's in the other ten.");
                }),
            };
        }
    }
}
