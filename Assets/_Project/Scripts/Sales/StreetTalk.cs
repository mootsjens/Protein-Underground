using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>Something the whole street has heard about.</summary>
    public enum TownNews : byte { RaidClean, RaidFound, Arrest, Escape, BoxSmashed, Rage, Decree }

    /// <summary>How big somebody has got on the crew's protein.</summary>
    public enum SizeStage : byte { Usual, Firmer, Big, Huge, Juiced }

    /// <summary>
    /// What people say in the street (pure: the host picks, everybody sees the same bubble). A gossip is a list of lines, turn by turn,
    /// starting with whoever speaks first. {you} is the name of the person being spoken to. Add as many lines as you like, but keep them
    /// under <see cref="MaxLength"/> characters or nobody can read them in time.
    /// </summary>
    public static class StreetTalk
    {
        public const int MaxLength = 110;

        static string[] T(params string[] turns) => turns;

        // ---------------------------------------------------------------- anything and everything

        public static readonly string[][] Random =
        {
            T("I had a dream about a sausage.", "What happened in it?", "Nothing. We just looked at each other."),
            T("Do you think pigeons know something?", "They know everything, {you}. That's why they walk like that."),
            T("My neighbour's been humming.", "Humming what?", "I don't know. But it was UPBEAT."),
            T("I've started knitting.", "Knitting what?", "It was a scarf. Now it's just long."),
            T("Did you see the moon last night?", "I don't look up after curfew. It counts as travel."),
            T("I named my turnip.", "Don't name them, {you}. You know how it ends.", "His name is Kevin and he's FAMILY."),
            T("What's for dinner?", "Lentils.", "And tomorrow?", "Lentils with a hat on."),
            T("I found a chair on the street.", "Is it a good chair?", "It's changed my life, {you}."),
            T("My cat won't look at me since the ban.", "Mine left a note."),
            T("I counted my teeth this morning.", "And?", "More than last time."),
            T("They say the mayor is three toddlers in a coat.", "That would explain the roads."),
            T("I've been learning the trumpet.", "So THAT'S what that is. I called a vet."),
            T("Is it Tuesday?", "It's been Tuesday for a while now."),
            T("I waved at someone who wasn't waving at me.", "When?", "2009. I think about it daily."),
            T("My husband alphabetised the spice rack.", "That's nice.", "We have one spice, {you}."),
            T("What do you miss most?", "Cheese.", "What do you miss SECOND most?", "Also cheese."),
            T("I got a haircut.", "I thought something was wrong."),
            T("I fell asleep in the bath and woke up wiser.", "Really?", "No. Just wrinklier."),
            T("Do you ever wonder where ducks go?", "The pond, {you}. They go to the pond."),
            T("I'm writing a novel.", "What's it about?", "A man who eats an egg. It's a thriller."),
            T("My knee says it's going to rain.", "My knee says nothing. We don't speak any more."),
            T("Someone parked in my spot.", "You don't have a car.", "It's the principle, {you}!"),
            T("I tried yoga.", "Mandatory or for fun?", "There's a for-fun one?"),
            T("I bought a bigger hat.", "Why?", "Bigger thoughts."),
            T("How's your sourdough?", "It escaped.", "Again?!"),
            T("I accidentally made eye contact with an officer.", "What did you do?", "I said 'you too' and ran."),
            T("Do I look like a Brian to you?", "A bit, around the ears."),
            T("I've stopped worrying.", "How?", "I ran out of nails."),
            T("My horoscope says to beware of root vegetables.", "That's most of my social life."),
            T("I bought invisible paint.", "Did it work?", "I can't find the tin."),
            T("My gran arm-wrestled a policeman once.", "Who won?", "Nobody's allowed to say."),
            T("What would you do with a million dollars?", "Butter.", "Just butter?", "A million dollars of butter, {you}."),
            T("There's a man on my street who says he's from the future.", "What's it like?", "More lentils."),
            T("I think my plant is judging me.", "What sort of plant?", "Plastic."),
            T("Did you know snails have fourteen thousand teeth?", "Show-offs."),
            T("I went for a run.", "From whom?", "Good question. I never looked back."),
            T("My son wants to be an influencer.", "And what do you want him to be?", "Quieter."),
            T("I've invented a new sandwich.", "What's in it?", "Bread.", "And?", "Hope."),
            T("Have you seen my other glove?", "You're wearing it on your foot, {you}."),
            T("I started a band.", "What do you play?", "Mostly we argue."),
            T("What's that smell?", "That's outside, {you}. It always smells like that."),
            T("I'm on a new diet.", "What do you get?", "Hungry."),
            T("Do you believe in ghosts?", "I believe in Mondays. They're worse."),
            T("I told my boss exactly what I think.", "What did he say?", "He wasn't there. It went really well."),
            T("My umbrella turned inside out.", "And you?", "Emotionally, also yes."),
            T("Someone stole my bin.", "Who steals a bin?", "Someone with standards. It was a lovely bin."),
            T("I can hear colours when I sneeze.", "What was the last one?", "Beige."),
            T("I'm thinking of moving to the sea.", "We don't have a sea.", "That's the thinking part."),
            T("I won the pub quiz.", "The pub's been closed for a year.", "Less competition."),
            T("What's the capital of Belgium?", "Why, are they asking again?!"),
            T("My phone fixed 'ham' to 'harm'.", "It's trying to protect you, {you}."),
            T("I've lost my keys.", "Where did you last have them?", "In a better time."),
            T("Is that a new coat?", "No, I just stood up straight."),
            T("I had soup for breakfast, lunch and dinner.", "Same soup?", "We've grown close."),
            T("I saw a dog wearing shoes.", "Good shoes?", "Better than yours."),
            T("Guess what I found behind the sofa.", "Money?", "A second, smaller sofa."),
            T("Your turn to host game night.", "What are we playing?", "Whispering."),
            T("The new traffic light is broken.", "How can you tell?", "It winked at me."),
            T("I cried at an advert yesterday.", "Which one?", "The one with the lentils. He looked so tired."),
            T("Have you tried the grey soup?", "Which grey soup?", "Exactly."),
        };

        /// <summary>Living under the Ministry.</summary>
        public static readonly string[][] Town =
        {
            T("Did you see the new poster?", "Which one?", "The one that watches you back."),
            T("'Stay weak, stay compliant.' It's catchy.", "I can't open jars any more, {you}.", "Then it's working."),
            T("They say Chancellor Kale irons her salad.", "I heard she has it read to her."),
            T("I put a tomato on my toast and somebody clapped.", "Was it an officer?", "It was a mirror. I'm so tired."),
            T("I saw a gym in an old film once.", "What was it like?", "Loud. Beautiful. Everybody had a neck."),
            T("My tofu came with a warning.", "Saying what?", "'Do not enjoy.'"),
            T("I got a fine for chewing suspiciously.", "How do you chew suspiciously?", "With hope, apparently."),
            T("The co-op's out of beige lentils.", "What do they have?", "Sad lentils."),
            T("Are you going to the parade?", "Is it voluntary?", "It's voluntarily mandatory."),
            T("I saw an egg yesterday.", "WHERE?!", "On a poster. With a red line through it. Still counts."),
            T("Gary's biceps look different.", "He says it's the cardigan.", "He wasn't wearing a cardigan, {you}."),
            T("They measured my arms at the checkpoint.", "And?", "He said 'well done'. I went home and cried."),
            T("I heard someone's selling the real stuff.", "Shh! What real stuff?", "You know. The stuff with a mooing past."),
            T("Someone on my street smells of steak.", "Did you report it?", "I moved my bedroom closer."),
            T("I can only lift half a watermelon now.", "What do you do with the other half?", "Dream about it."),
            T("The minister sniffed my shopping.", "Did he find anything?", "A leek. He looked disappointed for both of us."),
            T("My doctor says I need more protein.", "What did you say?", "I said 'what doctor?' He's gone now."),
            T("Did you smile on Monday?", "I showed them my teeth. They accepted it."),
            T("They're training the pigeons to report people.", "That explains the notebook."),
            T("How's the porridge?", "It's stopped moving.", "Then it's ready."),
        };

        public static readonly string[][] Rain =
        {
            T("Lovely weather.", "It's pouring, {you}.", "The Ministry says it's lovely."),
            T("I'm soaked.", "It's basically soup without the sadness."),
            T("Rain again.", "Good for the kale, bad for the knees."),
        };

        // ---------------------------------------------------------------- the vegans who always snitch

        public static readonly string[][] Believers =
        {
            T("I apologised to a carrot this morning.", "Did it forgive you?", "It was very quiet, {you}. Very powerful."),
            T("I can hear the grass screaming.", "That's the lawnmower.", "EXACTLY."),
            T("I only eat things that fell willingly.", "I wait until they've signed something."),
            T("My aura weighs nothing now.", "So do you, {you}. Hold on to that lamp post."),
            T("I reported my reflection.", "What for?", "It looked nourished."),
            T("Did you smell that? Someone's been near a cheese.", "Phone out, {you}. PHONE OUT."),
            T("I've been breathing vegan air only.", "What's the difference?", "Mostly the dizziness."),
        };

        // ---------------------------------------------------------------- what the crew's protein does. The big one answers.

        static readonly string[][] s_Firmer =
        {
            T("Have you been working out?", "No! Just... carrying lentils. Heavy ones."),
            T("Something's different about you. Did you stand up straight?", "I ate a very confident radish."),
            T("Your sleeves look nervous, {you}.", "They shrank in the wash. Both of them. Upwards."),
            T("Looking tight, bro.", "Shh. Say 'healthy'. We say 'healthy' now."),
            T("Is that... a bicep?", "It's a mosquito bite."),
            T("You're looking good, {you}. Suspiciously good.", "It's the kale. Wink.", "Did you just SAY wink?"),
        };

        static readonly string[][] s_Big =
        {
            T("You are looking BIG, bro.", "You think? Say it louder. No, don't."),
            T("Looking TIGHT, {you}! Look at those arms!", "What arms? These old things?"),
            T("Bro. BRO. The shoulders!", "I sleep on my front."),
            T("Are you smuggling melons under that shirt?", "That's my chest, {you}.", "CONGRATULATIONS."),
            T("You're looking massive, man. What's your secret?", "Beans.", "WHICH beans? Where are these beans?!"),
            T("Did your neck always start at your ears?", "It's a scarf. A skin scarf."),
            T("Flex. Just once. For morale.", "Not here! ...Okay, a small one."),
            T("You've filled out that shirt, bro.", "The shirt's filled ME out, bro."),
            T("I heard your T-shirt give up from across the road.", "It died doing what it loved."),
        };

        static readonly string[][] s_Huge =
        {
            T("You're HUGE, bro! Absolute UNIT!", "I came through the door sideways this morning. Best day of my life."),
            T("Bro, you've got muscles on your muscles!", "And those ones are growing in nicely too."),
            T("Were you always blocking out the sun?", "Since Thursday, yeah."),
            T("Looking thick, solid, TIGHT, {you}!", "Keep saying things. I'm nearly crying."),
            T("How do you fit through your front door?", "What front door? It's a front hole now."),
            T("Can you open this jar?", "I can open the whole shop, {you}."),
            T("Your back has its own postcode, bro.", "I get its mail."),
            T("If the Ministry asks, you're two people.", "Three on leg day."),
        };

        static readonly string[][] s_Juiced =
        {
            T("Bro... are you okay? You're looking very... wide.", "I'M FINE. WHY IS EVERYTHING SO SMALL?"),
            T("You're vibrating, {you}.", "THAT'S JUST MY CALVES THINKING."),
            T("I can see your heartbeat. In your forehead.", "HE SAYS HELLO."),
            T("Biggest human I've ever seen, bro. Please don't sit on me.", "NO PROMISES, LITTLE LEAF."),
        };

        /// <summary>Two big ones meet.</summary>
        public static readonly string[][] Bros =
        {
            T("Bro.", "Bro.", "Looking big, bro.", "YOU'RE looking big, bro."),
            T("What are you eating, bro?", "Lentils, bro. You?", "Lentils.", "...Same guy?", "Same guy."),
            T("Spot me?", "We're on the pavement, bro.", "Emotionally."),
            T("Your traps are looking tight, {you}.", "Don't say traps. Say 'shoulder feelings'."),
            T("Is leg day still illegal?", "Only if they see the legs, bro."),
            T("I hugged my mum and she clicked.", "In a good way?", "She says she's taller now."),
        };

        /// <summary>A true believer isn't impressed.</summary>
        static readonly string[][] s_BelieverSeesSize =
        {
            T("Is that MUSCLE?! In front of the CHILDREN?!", "It's bloating, {you}. Lentil bloating."),
            T("Your shoulders are violence, {you}.", "Thank you so much."),
            T("Something died for those arms!", "Yes. My old shirts."),
        };

        // ---------------------------------------------------------------- news. {what} is whatever it's about.

        static string[][] NewsLines(TownNews news) => news switch
        {
            TownNews.RaidClean => new[]
            {
                T("The Ministry raided someone and found nothing.", "Nothing at all?", "A very clean floor. Suspiciously clean."),
                T("Thyme's squad turned a whole place upside down.", "And?", "And then they had to turn it back."),
            },
            TownNews.RaidFound => new[]
            {
                T("Did you hear about the raid? They carried out BAGS.", "Of what?", "They called it evidence. It smelled like breakfast."),
                T("Minister Thyme found a stash.", "How awful.", "I know. All that lovely, awful protein."),
            },
            TownNews.Arrest => new[]
            {
                T("They arrested someone! Right in the street!", "What for?", "Possession of a jawline."),
                T("I saw them put somebody in the van.", "Did they resist?", "They asked for a snack."),
                T("Another arrest today.", "The cells must be the best-fed place in town."),
            },
            TownNews.Escape => new[]
            {
                T("Did you see that chase?!", "The officers came back alone.", "And out of breath. It was beautiful."),
                T("Somebody outran the whole patrol!", "On LENTILS?", "Nobody runs like that on lentils, {you}."),
                T("An officer asked me which way they went.", "What did you say?", "I pointed at the sky. He looked up."),
            },
            TownNews.BoxSmashed => new[]
            {
                T("Someone smashed a snitch box!", "Terrible. Terrible.", "Why are you smiling?", "It's Monday somewhere."),
                T("The yellow box is in pieces.", "The wind?", "The wind had a very good right hook."),
            },
            TownNews.Rage => new[]
            {
                T("Did you hear {what} kicking off?", "I thought it was thunder.", "Thunder doesn't yell 'LEG DAY'."),
                T("What's wrong with {what}?", "Too many lentils.", "Lentils don't do THAT, {you}."),
            },
            _ => new[]
            {
                T("Have you read the {what}?", "I got to the second word and lay down."),
                T("So now we have the {what}.", "What will they ban next?", "Don't give them ideas, {you}."),
            },
        };

        // ---------------------------------------------------------------- one-liners in passing

        public static readonly string[] Alone =
        {
            "Left, right, left... no, that's wrong.", "Don't think about bacon. Don't think about bacon.", "Was that my stomach or a car?",
            "I should call my mother.", "Tofu, tofu, tofu... sounds less like food every time.", "Did I leave the kettle on? Do I own a kettle?",
            "Smile for the camera. Which camera? All of them.", "One day I'll eat a sandwich with an INSIDE.", "Nice bin.",
            "I walked past this pigeon yesterday. He remembers.", "If anyone asks, I love kale.", "My shoes are louder than me.",
            "Do I turn here? I live here. I should know this.", "Mmm. Air.", "Nobody saw that. Good.",
            "Thirty steps to go. Thirty more lies about lentils.", "I'm not lost, I'm early.", "Who paints a hydrant GREEN?",
            "La la la... oh no, I'm humming.", "What day is bin day? What is a bin day?",
            "Knees, don't fail me now. Or do. I'd like a sit-down.", "Is it lunch yet? Is it lunch NOW?", "I've had this song in my head since April.",
            "That cloud looks like a pork chop. I said nothing.", "Who left a single shoe here? And why is it mine?", "I'm walking. Look at me go.",
            "Note to self: buy notes.", "I should learn French. Or whistling.", "If I hold my stomach in, does it count as exercise?",
            "I had a great idea a minute ago. It's gone. It was about soup.", "That lamp post is new. Or I am.", "I smell toast. Am I fine? I think I'm fine.",
            "Eleven steps without tripping. New record.", "I bet the ducks have a better pension.", "Oh good, more pavement.",
            "Was I going somewhere or coming back?", "I'd be a brilliant horse.", "Don't mind me. Nobody ever does.",
            "Every day I get up, and for what? Oats.", "Hello, wall.", "I dreamt I was a wheel of cheese. I was so loved.",
            "Is this my jacket? Whose keys are these?", "One potato, two potato... that's all we had.", "If a pigeon winks at you, do you wink back?",
            "Today's going to be a good day. I've read the leaflet.", "I miss gravy. There. I thought it.",
        };

        public static readonly string[] Queue =
        {
            "Is this the queue for turnips or the queue for complaints?", "I've been here since I was young.", "They let one person in. ONE.",
            "I don't even know what they're selling.", "He's got TWO leeks. Who does he know?", "No pushing. I bruise like a banana.",
            "If they're out of lentils I'm going to be so relieved.", "I queue here for the company, mostly.",
        };

        public static readonly string[] Lunch =
        {
            "Mmm. Leaf.", "Lunch: two crackers and a memory.", "It says 'chicken-inspired'. The chicken wasn't very inspired.",
            "I packed a carrot. Then I ate the box.", "Same sandwich as yesterday. Literally the same one.", "This bench is the best part of my day.",
        };

        public static readonly string[] ToWork =
        {
            "Late again. They'll take my chair away.", "Can't talk, stapling starts at nine.", "Another day, another form in triplicate.",
            "Coffee break over. Back to pretending.",
        };

        public static readonly string[] Homeward =
        {
            "Home before curfew. Lights on, curtains shut, dream of ham.", "Feet up, lentils on.", "Finally. My sofa has missed me.",
        };

        static readonly string[] s_ToPlayerToned =
        {
            "Looking tight, bro.", "You are looking big, bro!", "Nice arms. I mean, nice weather.", "Somebody's been eating their... greens.",
            "Bro, your shirt is fighting for its life.", "Whatever you're having, I want two.", "Looking solid, my friend.",
        };

        static readonly string[] s_ToPlayerHuge =
        {
            "You are looking HUGE, bro!", "Absolute UNIT coming through!", "Looking tight, looking thick, looking ILLEGAL!",
            "Is that a person or a wardrobe?", "Bro! Leave some shoulders for the rest of us!", "The posters warned me about you. They undersold it.",
        };

        static readonly string[] s_BelieverToPlayer =
        {
            "I see those arms. I see EVERYTHING.", "Nobody gets a neck like that from chickpeas!", "Shame! SHAME! ...How much can you lift, though?",
        };

        // ---------------------------------------------------------------- picking

        /// <summary>How big they are from the muscle the crew's goods gave them (<see cref="BuyerGrowth.At(double)"/>).</summary>
        public static SizeStage StageOf(float bonus) =>
            bonus > BuyerGrowth.Max + 5f ? SizeStage.Juiced : bonus >= 65f ? SizeStage.Huge : bonus >= 28f ? SizeStage.Big
            : bonus >= 10f ? SizeStage.Firmer : SizeStage.Usual;

        /// <summary>Compliments for somebody of this size, first line to them, second line back.</summary>
        public static string[][] SizeLines(SizeStage stage, bool fromBeliever) => stage switch
        {
            SizeStage.Usual => Array.Empty<string[]>(),
            _ when fromBeliever => s_BelieverSeesSize,
            SizeStage.Firmer => s_Firmer,
            SizeStage.Big => s_Big,
            SizeStage.Huge => s_Huge,
            _ => s_Juiced,
        };

        /// <summary>What passers-by call out to a player with this share of the maximum muscle, or null when there's nothing to say.</summary>
        public static string[] PlayerLines(float physique, bool fromBeliever) =>
            physique < .4f ? null : fromBeliever ? s_BelieverToPlayer : physique < .8f ? s_ToPlayerToned : s_ToPlayerHuge;

        /// <summary>Who is talking, and what there is to talk about.</summary>
        public struct Topic
        {
            public SizeStage FirstSize, SecondSize;
            public bool FirstBelieves, SecondBelieves, Raining;
            public TownNews? News;
            public string NewsAbout;
            /// <summary>Somebody they both know, and the hour that person is at the co-op. For gossip that helps the player.</summary>
            public string Neighbour;
            public float NeighbourShops;
        }

        /// <summary>
        /// A gossip for two people. <paramref name="swap"/>: the second one speaks first. Size comes up most of the time once somebody
        /// has grown, fresh news often, and anything else the rest of the time. <paramref name="recent"/> holds first lines not to repeat yet.
        /// </summary>
        public static string[] Gossip(in Topic topic, System.Random random, List<string> recent, out bool swap)
        {
            swap = random.Next(2) == 0;
            var first = topic.FirstSize >= SizeStage.Firmer;
            var second = topic.SecondSize >= SizeStage.Firmer;
            if ((first || second) && random.NextDouble() < .6)
            {
                if (topic.FirstSize >= SizeStage.Big && topic.SecondSize >= SizeStage.Big && random.NextDouble() < .6)
                    return Pick(Bros, random, recent);
                // The smaller one starts: it's the big one who gets the compliment.
                swap = topic.FirstSize > topic.SecondSize || topic.FirstSize == topic.SecondSize && swap;
                return Pick(SizeLines(swap ? topic.FirstSize : topic.SecondSize, swap ? topic.SecondBelieves : topic.FirstBelieves), random, recent);
            }
            if (topic.FirstBelieves && topic.SecondBelieves && random.NextDouble() < .7)
                return Pick(Believers, random, recent);
            if (topic.News.HasValue && random.NextDouble() < .4)
            {
                var lines = (string[])Pick(NewsLines(topic.News.Value), random, recent).Clone();
                for (var i = 0; i < lines.Length; i++)
                    lines[i] = lines[i].Replace("{what}", string.IsNullOrEmpty(topic.NewsAbout) ? "someone" : topic.NewsAbout);
                return lines;
            }
            if (topic.Raining && random.NextDouble() < .4)
                return Pick(Rain, random, recent);
            if (!string.IsNullOrEmpty(topic.Neighbour) && topic.NeighbourShops > 0f && random.NextDouble() < .12)
                return T($"Have you seen {topic.Neighbour} lately?", $"Try the co-op queue, around {Mathf.RoundToInt(topic.NeighbourShops)} o'clock. Every day.");
            return Pick(random.NextDouble() < .72 ? Random : Town, random, recent);
        }

        /// <summary>One of these that hasn't been heard lately. Remembers it.</summary>
        public static string[] Pick(string[][] from, System.Random random, List<string> recent)
        {
            var pick = from[Freshest(from.Length, i => from[i][0], random, recent)];
            Remember(pick[0], recent);
            return pick;
        }

        public static string Pick(string[] from, System.Random random, List<string> recent)
        {
            var pick = from[Freshest(from.Length, i => from[i], random, recent)];
            Remember(pick, recent);
            return pick;
        }

        // Any line that hasn't been heard lately, or else the one that was heard longest ago.
        static int Freshest(int count, Func<int, string> line, System.Random random, List<string> recent)
        {
            var start = random.Next(count);
            var best = start;
            var bestHeard = int.MaxValue;
            for (var i = 0; i < count && recent != null; i++)
            {
                var at = (start + i) % count;
                var heard = recent.LastIndexOf(line(at));
                if (heard < 0)
                    return at;
                if (heard >= bestHeard)
                    continue;
                bestHeard = heard;
                best = at;
            }
            return best;
        }

        static void Remember(string line, List<string> recent)
        {
            if (recent == null)
                return;
            recent.Remove(line);
            recent.Add(line);
            if (recent.Count > 120)
                recent.RemoveAt(0);
        }

        /// <summary>How long a line stays up, in seconds.</summary>
        public static float SecondsFor(string line) => Mathf.Clamp(1.3f + (line?.Length ?? 0) * .045f, 1.8f, 5f);

        /// <summary>How long a whole gossip takes, with a breath between the lines.</summary>
        public static float SecondsFor(string[] lines)
        {
            var total = 0f;
            foreach (var line in lines)
                total += SecondsFor(line) + Breath;
            return total;
        }

        public const float Breath = .25f;

        static readonly HashSet<string> s_Nicknames = new() { "Gym-Bro", "Comrade", "Barista", "Skater", "Tiny", "Influencer", "Debutante", "Officer", "The" };
        static readonly HashSet<string> s_Titles = new() { "Mrs", "Mr", "Lord", "Lady", "Sir", "Pastor", "Chef", "Madame", "Granny", "Little", "Iron" };

        /// <summary>What neighbours call each other: "Kyle", "Mrs Pumpernickel", "Doris".</summary>
        public static string ShortName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "friend";
            var words = name.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 1)
                return words[0];
            return s_Titles.Contains(words[0]) ? $"{words[0]} {words[1]}" : s_Nicknames.Contains(words[0]) ? words[1] : words[0];
        }
    }
}
