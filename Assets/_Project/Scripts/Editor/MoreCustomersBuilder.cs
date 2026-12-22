using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Sales;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// The second wave of regulars: eight more customers, each introduced by somebody you already sell to. Only adds what is
    /// missing: existing customers, their order in the roster and everything else in the scene stay as they are. Safe to run again.
    /// Their looks are in <see cref="NpcRosterBuilder"/>.
    /// </summary>
    public static class MoreCustomersBuilder
    {
        const string k_Data = "Assets/_Project/Data";

        // Who introduces whom, and the loyalty it takes.
        static readonly (string from, string to, int loyalty)[] k_Introductions =
        {
            ("Dolores", "Bernard", 40), ("Priya", "Ingrid", 35), ("Terry", "Otis", 35), ("Serenity", "Bibi", 35),
            ("Gary", "Viktor", 40), ("Kevin", "Mo", 60), ("Bibi", "Beatrix", 40), ("Bernard", "Norman", 45),
        };

        [MenuItem("Protein Underground/Characters/Add Second Wave of Customers", priority = 41)]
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
            var roster = AssetDatabase.LoadAssetAtPath<CustomerRoster>($"{k_Data}/CustomerRoster.asset");
            if (roster == null)
                return "More customers failed: set up sales first.";
            foreach (var customer in Create())
            {
                if (!roster.Customers.Contains(customer))
                    roster.Customers.Add(customer);
            }
            EditorUtility.SetDirty(roster);
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != GreyboxBuilder.ScenePath)
                scene = EditorSceneManager.OpenScene(GreyboxBuilder.ScenePath, OpenSceneMode.Single);
            var root = GameObject.Find("Sales");
            if (root == null)
                return "More customers failed: no Sales in the scene.";
            var added = 0;
            for (var i = 0; i < roster.Count; i++)
            {
                var customer = roster.Get(i);
                if (root.transform.Find($"Customer_{customer.Id}") != null)
                    continue;
                if (!NavMesh.SamplePosition(customer.HomePosition, out var hit, 0.6f, NavMesh.AllAreas))
                    return $"More customers failed: {customer.DisplayName}'s home position isn't on the NavMesh.";
                var path = new NavMeshPath();
                if (!NavMesh.CalculatePath(hit.position, roster.Get(0).HomePosition, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                    return $"More customers failed: {customer.DisplayName} can't walk to the rest of town.";
                SalesSetupBuilder.BuildCustomerNpc(root.transform, customer, i);
                added++;
            }
            if (added > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            return $"More customers: {added} added to the scene, {roster.Count} in the roster.";
        }

        /// <summary>Creates the missing definitions and introductions. In roster order.</summary>
        internal static List<CustomerDefinition> Create()
        {
            var eggs = Product("Eggs");
            var milk = Product("Milk");
            var whey = Product("Whey");
            var powder = Product("Powder/HomemadePowder");
            var shake = Product("Powder/ProteinShake");
            var bars = Product("Powder/ProteinBars");

            var customers = new List<CustomerDefinition>
            {
                Make("Bernard", "Chef Bernard", 0xF2EDE0, c =>
                {
                    c.Bio = "Head chef at the Ministry canteen. Forty ways to serve kale, none of them good. Hides a real omelette pan behind the lentils.";
                    Wants(c, eggs, eggs, milk);
                    Orders(c, 2, 4, 75, 0.45f, 0.35f, 0.4f);
                    Home(c, "1 Maple Avenue", 20, -20);
                    c.OrderLines = new[]
                    {
                        "Chef Bernard. Table for one. {amount}, ${price}. {spot}, {time}. No substitutions.",
                        "The soup of the day is despair. I need {amount}. ${price}. {spot}, {time}.",
                    };
                    c.SpecialLines = new[]
                    {
                        "The Minister's birthday banquet. I shall make one real souffle and tell nobody. {amount}, ${price}. {spot}, {time}. ${bonus} if you're on time. Souffles don't wait.",
                        "Secret tasting menu. Seven courses, all egg. {amount}. ${price}, plus a ${bonus} gratuity for punctuality. {spot}, {time}.",
                    };
                    c.IntroLine = "{referrer} brings kale to my kitchen. You, I hear, bring ingredients.";
                    c.ThanksLine = "Magnifique. I wept into the pan. It needed the salt.";
                    c.AnnoyedLine = "I preheated for you. PREHEATED.";
                    c.LateLine = "Late. In my kitchen you'd be peeling turnips.";
                    c.SpookedLine = "A food inspector. If anyone asks, I was admiring a drain.";
                    c.ArcLines = new[]
                    {
                        "I put one egg in the canteen nut roast. One. Three clerks asked for the recipe. One cried.",
                        "The nut roast has a waiting list now. The Ministry wants to give it a medal. It is forty per cent omelette.",
                        "They gave me the Golden Ladle for services to kale. It came with a cheque. Half of it is yours. The hens may keep the ladle.",
                    };
                    Gift(c, ArcGift.Cash, 80);
                    c.SizeLines = new[]
                    {
                        "I whisked so hard this morning that the bowl left. We found it in the car park.",
                        "The canteen tongs keep bending in my hands. I serve with a garden fork now. Nobody has dared to complain.",
                        "Lifted the soup cauldron off the stove. The full one. The queue applauded. The soup is still bad.",
                    };
                    Runner(c, 0.3f, 0.6f, 0.9f, 30, 0, 0.8f, 1.5f,
                        "Delivers under a silver dish cover. Nobody questions the canteen trolley.",
                        "I push a trolley through the Ministry every day. There is room under the kale. There is always room under the kale.");
                }),
                Make("Ingrid", "Iron Ingrid", 0xD8432F, c =>
                {
                    c.Bio = "District weightlifting champion, 1988 to 2009. The Ministry melted her trophies into a statue of a carrot. She intends to lift the statue.";
                    Wants(c, eggs, whey, whey, powder);
                    Orders(c, 2, 4, 110, 0.1f, 0.25f, 0.02f);
                    Home(c, "3 Maple Avenue", 45, 30);
                    c.OrderLines = new[]
                    {
                        "Ingrid. {amount}. ${price}. {spot}, {time}. I do not do small talk.",
                        "Training. {amount}, ${price}. {spot}, {time}. Lift with your knees when you bring it.",
                    };
                    c.SpecialLines = new[]
                    {
                        "Today I try the carrot statue. I need {amount}. ${price}. {spot}, {time}. ${bonus} more if you are on time. The carrot is always on time.",
                        "My old rival has come out of retirement. She is 71. I need {amount}. ${price} and ${bonus} for punctuality. {spot}, {time}.",
                    };
                    c.IntroLine = "{referrer} runs past my window at dawn. Good form. She says you sell the real thing.";
                    c.ThanksLine = "Good. Strong. You may go.";
                    c.AnnoyedLine = "I held a squat while I waited. An hour. For nothing.";
                    c.LateLine = "In 1988 they disqualified people for this.";
                    c.SpookedLine = "Someone watches. I could throw them, but there are rules.";
                    c.ArcLines = new[]
                    {
                        "Moved the carrot statue four centimetres. The Ministry blames an earthquake.",
                        "I coach three women in my cellar now. We call it book club. The books weigh forty kilos.",
                        "The carrot is on the roof of the Ministry. Nobody knows how. Everybody knows how. Book club tells everyone who feeds us.",
                    };
                    Gift(c, ArcGift.Reputation, 45);
                    c.SizeLines = new[]
                    {
                        "My old competition belt fits again. On my arm.",
                        "A bus stopped too close to my foot. I moved the bus.",
                        "The Ministry sent a letter: my back is 'an unlicensed structure'. I have framed it.",
                    };
                    Runner(c, 0.35f, 0.1f, 1f, 35, 0, 1.4f, 1f,
                        "Carries a week's stock in one hand. Refuses to hide it.",
                        "You need things carried. I carry things. This is a short conversation.");
                }),
                Make("Otis", "Otis", 0xF2B632, c =>
                {
                    c.Bio = "Has fished at the duck pond for thirty years. Fishing was banned in the second year of the regime. He now calls it 'holding a stick near water'.";
                    Wants(c, milk, eggs, bars);
                    Orders(c, 1, 3, 50, 0.25f, 0.65f, 0.1f);
                    Home(c, "8 Maple Square", -45, -20);
                    c.OrderLines = new[]
                    {
                        "Nothing's biting. Never is. {amount}, ${price}. {spot}, {time}. No rush. Well, some rush.",
                        "Otis here, down by the pond. {amount} for ${price}? {spot}, {time}. The ducks say hello.",
                    };
                    c.SpecialLines = new[]
                    {
                        "The Stick Near Water Club has its yearly do. Twelve old men, no fish. {amount}, ${price}. {spot}, {time}. ${bonus} if you're prompt. We're not getting younger.",
                        "Big one got away. I need cheering up. {amount}, ${price}. {spot}, {time}. I'll add ${bonus} if you don't keep me waiting. I've waited thirty years.",
                    };
                    c.IntroLine = "{referrer} brings the little ones to feed my ducks. Says you've got something for the big ones. That's me.";
                    c.ThanksLine = "Best catch I've had in thirty years.";
                    c.AnnoyedLine = "I'm good at waiting. Even I went home.";
                    c.LateLine = "Late. I've known pike with better manners.";
                    c.SpookedLine = "Somebody's on the bank. Reeling in. Another day.";
                    c.ArcLines = new[]
                    {
                        "Caught something today. It was an officer's hat. The officer was still nearly in it.",
                        "One of the ducks follows me home now. It gets a bit of your egg. Don't tell the duck what it was.",
                        "An officer sat down by me to report me. Ended up telling me about his dad. He's told the station the pond end is quiet. Very quiet.",
                    };
                    Gift(c, ArcGift.CoolDistrict, 25);
                    c.SizeLines = new[]
                    {
                        "Cast my line this morning. It landed in the next district.",
                        "The jetty creaks when I sit down now. The ducks have stopped sitting next to me. Respect, I think.",
                        "Pulled up the thing my hook's been stuck on since spring. It was a rowing boat. There was a man in it. Nice fellow.",
                    };
                    Runner(c, 0.25f, 0.7f, 0.95f, 20, 0, 0.6f, 1f,
                        "Keeps it all in the tackle box. Officers get bored before they reach the bottom.",
                        "I sit still for a living. I could sit still over there instead, with a tackle box. Full of tackle, that is.");
                }),
                Make("Bibi", "Bibi", 0xFF5FA8, c =>
                {
                    c.Bio = "Runs the last hair salon in town. Only three haircuts are legal. She gives you the fourth if you know the password. The password is 'volume'.";
                    Wants(c, shake, milk, bars);
                    Orders(c, 1, 3, 65, 0.3f, 0.75f, 0.2f);
                    Home(c, "4 Maple Avenue", -20, 20);
                    c.OrderLines = new[]
                    {
                        "Hiiii it's Bibi. {amount}, ${price}, {spot}, {time}. I have SO much to tell you.",
                        "Babe. Split ends everywhere. {amount} for ${price}? {spot}, {time}. Hair is protein, look it up.",
                    };
                    c.SpecialLines = new[]
                    {
                        "BABE. Wedding party of nine and nobody has any volume. {amount}, ${price}. {spot}, {time}. ${bonus} on top if you're on time. Bring the good stuff.",
                        "The Minister's niece wants a blow-dry. She TALKS. I need {amount} to get through it. ${price} plus ${bonus} if you're prompt. {spot}, {time}.",
                    };
                    c.IntroLine = "Hiiii. {referrer} sat in my chair for two hours and told me EVERYTHING. So. What have you got?";
                    c.ThanksLine = "You're a star. Also, who cuts your hair? We'll talk.";
                    c.AnnoyedLine = "I cancelled a perm for you. A PERM.";
                    c.LateLine = "Fashionably late is ten minutes, babe.";
                    c.SpookedLine = "Don't look now. Ugh, that haircut. That's an officer. Bye.";
                    c.ArcLines = new[]
                    {
                        "Put a drop of milk in the conditioner. Mrs Pumpernickel's hair stood up and saluted.",
                        "The Ministry sent a man to measure fringes. I gave him highlights. He's a regular now.",
                        "There's a list at the salon. Hair at the front, shakes at the back. You've paid for my new chairs, babe. Here's your cut. Get it? CUT.",
                    };
                    Gift(c, ArcGift.Cash, 70);
                    c.SizeLines = new[]
                    {
                        "Squeezed a shampoo bottle and it hit the ceiling. The CEILING, babe.",
                        "I can hold a hairdryer in each hand for six hours now. I've started doing two heads at once.",
                        "Tipped a client back to rinse and tipped the whole chair, the sink and a bit of the wall. She loved it.",
                    };
                    Runner(c, 0.65f, 0.45f, 0.6f, 25, 0, 1f, 1f,
                        "Knows everyone. Tells everyone. Somehow still arrives.",
                        "Babe, everyone tells me everything. I'd be SO good at this. I can keep a secret. Ask anyone I've told.");
                }),
                Make("Viktor", "Viktor", 0x3A3350, c =>
                {
                    c.Bio = "Doorman at Club Thunder, now the Ministry's Quiet Juice Lounge. Still checks the list. There is no list. Knits.";
                    Wants(c, whey, eggs, powder, bars);
                    Orders(c, 2, 4, 120, 0.35f, 0.15f, 0.15f);
                    Home(c, "3 Crown Avenue", -30, 30);
                    c.OrderLines = new[]
                    {
                        "Evening. {amount}. ${price}. {spot}, {time}. You're on the list.",
                        "Quiet night at the juice. {amount}, ${price}. {spot}, {time}. No trainers.",
                    };
                    c.SpecialLines = new[]
                    {
                        "Doormen's reunion. Eleven large men, one small flat. {amount}, ${price}. {spot}, {time}. ${bonus} if you're on time. They get sad when they're hungry.",
                        "Someone started a fight over celery. I need {amount} to stay calm. ${price}, and ${bonus} for being prompt. {spot}, {time}.",
                    };
                    c.IntroLine = "{referrer} has never once arrested me. A good man. He says you're with him. Come in.";
                    c.ThanksLine = "Pleasure. Mind the step.";
                    c.AnnoyedLine = "I stood outside for nothing. That's usually paid work.";
                    c.LateLine = "Doors closed at ten past. I made an exception.";
                    c.SpookedLine = "Not tonight. Wrong crowd.";
                    c.ArcLines = new[]
                    {
                        "Finished a scarf. It's for the juicer. It looked cold.",
                        "Turned away an inspector last night. Told him he wasn't on the list. He apologised.",
                        "Club Thunder opened again. In the cellar. One song, very quiet. Everyone asks who feeds the doorman. I told them. Only the ones on the list.",
                    };
                    Gift(c, ArcGift.Reputation, 40);
                    c.SizeLines = new[]
                    {
                        "I used to stand next to the door. Now I'm the door.",
                        "Knitting needles keep snapping. I've moved on to scaffolding poles. It's a chunkier knit.",
                        "A man tried to walk past me. Took him four minutes. He thanked me for the shade.",
                    };
                    Runner(c, 0.3f, 0.35f, 0.9f, 45, 15, 0.7f, 1f,
                        "Officers cross the street when they see him. So does everyone else.",
                        "I stand still and people don't bother me. I could also walk, and people wouldn't bother me. Think about it.");
                }),
                Make("Mo", "Little Mo", 0xE23B3B, c =>
                {
                    c.Bio = "The shortest jockey in the district. Horses are now 'citizens', so he races on a bicycle. The bicycle is also a citizen. It's complicated.";
                    Wants(c, bars, shake, milk);
                    Orders(c, 1, 2, 45, 0.4f, 0.6f, 0.05f);
                    Home(c, "5 Maple Avenue", 30, -30);
                    c.OrderLines = new[]
                    {
                        "Mo here quick one {amount} ${price} {spot} {time} gotta go",
                        "On the bike can't talk {amount} for ${price} yeah? {spot} {time} mind the bell",
                    };
                    c.SpecialLines = new[]
                    {
                        "BIG race big race. Me against the milk float. The ex milk float. Need {amount} ${price} {spot} {time} and ${bonus} extra if you're as fast as me. you won't be",
                        "Weigh-in tomorrow and I'm trying to go UP for once. {amount} ${price} {spot} {time}. ${bonus} on top if you're on time go go go",
                    };
                    c.IntroLine = "{referrer} fell off his bike and I nearly rode over him. We're mates now. He says you're quick. How quick?";
                    c.ThanksLine = "Ta. Photo finish. You won.";
                    c.AnnoyedLine = "Lapped the block nine times looking for you!!";
                    c.LateLine = "I've had races shorter than that wait.";
                    c.SpookedLine = "Copper at the corner. And I'm off. Literally.";
                    c.ArcLines = new[]
                    {
                        "Beat the Ministry's cycling team to the lights. They've got helmets shaped like peas. I've got you.",
                        "The horse came to watch me train. We both had a cry. He gets an oat bar. An actual oat bar, he's vegan.",
                        "WON THE GREEN CUP. On eggs. The prize was a bag of soil and some cash. You have the cash. I've got plans for the soil.",
                    };
                    Gift(c, ArcGift.Cash, 65);
                    c.SizeLines = new[]
                    {
                        "The saddle's gone flat. Not the tyre. The SADDLE.",
                        "I'm as wide as I am tall now. Corners are interesting.",
                        "Pedalled so hard the chain gave up and went home. I carried the bike over the line. Still won.",
                    };
                    Runner(c, 0.95f, 0.45f, 0.7f, 35, 0, 1f, 1f,
                        "In and out before the bell stops ringing. Low enough to miss.",
                        "Give me the bag give me the address it's already there. That's the pitch. Bye.");
                }),
                Make("Beatrix", "Lady Beatrix", 0xA3224F, c =>
                {
                    c.Bio = "Old money. Older house. Keeps a hen in the east pantry and introduces it to visitors as her cousin.";
                    Wants(c, eggs, milk, whey);
                    Orders(c, 3, 5, 140, 0.5f, 0.1f, 0.35f);
                    Home(c, "2 Crown Avenue", 30, 20);
                    c.OrderLines = new[]
                    {
                        "Lady Beatrix requires {amount}. She offers ${price}. {spot}, {time}. Do wipe your feet.",
                        "One is peckish. {amount}, ${price}. {spot}, {time}. One was never here.",
                    };
                    c.SpecialLines = new[]
                    {
                        "One is hosting the Wellness Gala. The food will be dreadful, so one must eat beforehand. {amount}, ${price}. {spot}, {time}. ${bonus} for punctuality. Do not wave.",
                        "The croquet final is upon us and one has been drawn against a vegan. {amount}. ${price}, and ${bonus} if one is not kept waiting. {spot}, {time}.",
                    };
                    c.IntroLine = "One's hairdresser, {referrer}, tells one you are 'the plug'. One assumes that is good.";
                    c.ThanksLine = "Splendid. One's cousin sends her regards. Cluck.";
                    c.AnnoyedLine = "One was left standing. In an alley. Like a bin.";
                    c.LateLine = "In one's grandfather's day you'd have been set upon by swans.";
                    c.SpookedLine = "There is a person looking at one. How vulgar. Good day.";
                    c.ArcLines = new[]
                    {
                        "The Ministry came to inspect the pantry. One's cousin laid an egg during the tour. One said it was a stress ball.",
                        "The bridge set have noticed one's forearms. One has blamed the croquet.",
                        "One has opened a small charitable fund for underfed gentlefolk. You are its only supplier. The first cheque is enclosed. Do not thank one.",
                    };
                    Gift(c, ArcGift.Cash, 120);
                    c.SizeLines = new[]
                    {
                        "One curtsied and a seam gave way. It sounded like a flag.",
                        "One moved the grand piano to find an earring. The movers have asked for one's number.",
                        "One's portrait no longer resembles one. The painter has asked for a wider canvas and a lie down.",
                    };
                    Runner(c, 0.2f, 0.85f, 0.95f, 60, 40, 0.3f, 2f,
                        "Officers bow, then hold the door. If she's ever caught, it's in every paper.",
                        "One is frightfully bored. One has a large handbag and has never been searched in one's life. Do the sums.");
                }),
                Make("Norman", "Norman from Audit", 0xA9B7C6, c =>
                {
                    c.Bio = "Audits the Ministry's lentil budget. Found a mistake once. Was promoted to a smaller office. Files every purchase from you under 'stationery'.";
                    Wants(c, milk, shake, powder);
                    Orders(c, 1, 3, 55, 0.8f, 0.05f, 0.55f);
                    Home(c, "6 Maple Avenue", -12, -20);
                    c.OrderLines = new[]
                    {
                        "Re: stationery. Quantity: {amount}. Budget: ${price}. Location: {spot}, {time}. Please confirm in writing. Then eat the writing.",
                        "Request 7-B. {amount}, ${price}. {spot}, {time}. Kind regards, Norman.",
                    };
                    c.SpecialLines = new[]
                    {
                        "Re: annual accounts. I must stay awake for three days. {amount}, ${price}. {spot}, {time}. A performance bonus of ${bonus} applies if you are on time.",
                        "The office arm-wrestling league is, regrettably, mandatory. {amount}. ${price}, plus ${bonus} subject to punctuality. {spot}, {time}. Kind regards.",
                    };
                    c.IntroLine = "Re: introduction. {referrer} serves my lunch. He slipped me a boiled egg and your number. I have questions. They are numbered.";
                    c.ThanksLine = "Received in full. Filed. Shredded. Kind regards.";
                    c.AnnoyedLine = "Re: your absence. I waited 74 minutes. I have a chart.";
                    c.LateLine = "Late by a non-trivial margin. Noted.";
                    c.SpookedLine = "A colleague. I'll say I'm counting the paving stones. I may actually count them.";
                    c.ArcLines = new[]
                    {
                        "Re: arithmetic. The Ministry spends more on posters than on food. I checked it twice. I've started sleeping badly.",
                        "I raised the poster budget in a meeting. Nobody spoke. Then someone touched my arm and said 'firm'. Best meeting of my career.",
                        "Re: patrol overtime. I've found an error. In your favour. Three officers no longer officially exist on Tuesdays. Kind regards.",
                    };
                    Gift(c, ArcGift.CoolDistrict, 30);
                    c.SizeLines = new[]
                    {
                        "My calculator has broken. I pressed 'equals' too firmly.",
                        "Re: filing cabinet. The drawer was locked. It is no longer locked. It is no longer a drawer.",
                        "I've been moved to a larger office. Not promoted. I just didn't fit in the other one.",
                    };
                    Runner(c, 0.35f, 0.9f, 1f, 25, 0, 0.5f, 1.5f,
                        "Forgettable to a professional standard. Gives you a receipt for everything.",
                        "Re: vacancy. I have walked past the same guard for nineteen years. Yesterday he asked if I was new. I believe I'm qualified.");
                }),
            };
            foreach (var (from, to, loyalty) in k_Introductions)
            {
                var referrer = Customer(from);
                if (referrer != null)
                    SalesSetupBuilder.AddReferral(referrer, Customer(to), loyalty);
            }
            return customers;
        }

        // ------------------------------------------------------------------ helpers

        internal static ProductDefinition Product(string file) => AssetDatabase.LoadAssetAtPath<ProductDefinition>($"{k_Data}/{file}.asset");

        internal static CustomerDefinition Customer(string file) => AssetDatabase.LoadAssetAtPath<CustomerDefinition>($"{k_Data}/Customers/{file}.asset");

        internal static CustomerDefinition Make(string file, string displayName, int colour, System.Action<CustomerDefinition> init)
        {
            var customer = Customer(file);
            if (customer != null)
                return customer;
            customer = ScriptableObject.CreateInstance<CustomerDefinition>();
            customer.Id = file.ToLowerInvariant();
            customer.DisplayName = displayName;
            customer.Color = NpcRosterBuilder.Colour(colour);
            init(customer);
            AssetDatabase.CreateAsset(customer, $"{k_Data}/Customers/{file}.asset");
            return customer;
        }

        // A product listed twice is wanted twice as often. Skips what a half-built project doesn't have yet.
        internal static void Wants(CustomerDefinition c, params ProductDefinition[] products)
        {
            foreach (var product in products)
                if (product != null) c.WantedProducts.Add(product);
        }

        internal static void Orders(CustomerDefinition c, int min, int max, int budget, float paranoia, float haggle, float regimeLoyalty)
        {
            c.MinQuantity = min;
            c.MaxQuantity = max;
            c.BudgetPerOrder = budget;
            c.Paranoia = paranoia;
            c.HaggleTolerance = haggle;
            c.RegimeLoyalty = regimeLoyalty;
        }

        internal static void Home(CustomerDefinition c, string address, float x, float z)
        {
            c.HomeAddress = address;
            c.HomePosition = new Vector3(x, 0f, z);
        }

        internal static void Gift(CustomerDefinition c, ArcGift gift, int amount)
        {
            c.ArcGift = gift;
            c.ArcGiftAmount = amount;
        }

        internal static void Runner(CustomerDefinition c, float speed, float stealth, float honesty, int wage, int fee, float notice, float caughtHeat,
            string quirk, string pitch)
        {
            c.RunnerSpeed = speed;
            c.RunnerStealth = stealth;
            c.RunnerHonesty = honesty;
            c.RunnerWage = wage;
            c.RunnerSigningFee = fee;
            c.RunnerNoticeMultiplier = notice;
            c.RunnerCaughtHeatMultiplier = caughtHeat;
            c.RunnerQuirk = quirk;
            c.RunnerPitch = pitch;
        }
    }
}
