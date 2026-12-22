using System.Collections.Generic;
using ProteinUnderground.World;
using UnityEditor;
using UnityEngine;
using A = ProteinUnderground.World.NpcAppearance;
using Hair = ProteinUnderground.World.NpcAppearance.Hair;
using Beard = ProteinUnderground.World.NpcAppearance.Beard;
using Skin = ProteinUnderground.World.NpcAppearance.Skin;
using Eyes = ProteinUnderground.World.NpcAppearance.Eyes;
using Outfit = ProteinUnderground.World.NpcAppearance.Outfit;
using Hat = ProteinUnderground.World.NpcAppearance.Hat;
using Glasses = ProteinUnderground.World.NpcAppearance.Eyewear;

namespace ProteinUnderground.Editor
{
    // Scene setup defaults only. Once placed, each NPC owns its Inspector choices.
    internal static class NpcRosterBuilder
    {
        const int Brown=0x482B23, Black=0x261D25, Auburn=0x873C22, Silver=0xC9BFB2, Blond=0xD69445;
        static readonly HashSet<string> Parts = new()
        {
            "Body","Head","HiVis","Cap","Peak","Moustache","Shades","CapBrim","Scarf","Badge",
            "Coat","Chest","Sash","Nose","HatBrim","Hat","Sprig","Glass","GlassHandle",
            "Thigh","Shin","Slipper","HairL","HairR","Binocular","Arm","Clipboard","EvidenceBag"
        };

        internal static Color Colour(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        internal static Material Material => AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Greybox/GB_Player.mat");

        internal static ModularNpc Attach(GameObject root)
        {
            if (root.TryGetComponent<ModularNpc>(out var existing)) return existing;
            var npc = root.AddComponent<ModularNpc>();
            npc.characterMaterial = Material;
            var old = new List<Renderer>();
            foreach (Transform child in root.transform)
                if (Parts.Contains(child.name) && child.TryGetComponent<MeshRenderer>(out var part)) old.Add(part);
            npc.placeholders = old.ToArray();
            ApplyDefault(npc);
            npc.Refresh();
            return npc;
        }

        internal static void ApplyDefault(ModularNpc npc)
        {
            void Style(float muscle, Skin skin, Hair hair, int colour, Eyes eyes, Outfit top, int shirt,
                Beard beard=Beard.CleanShaven, Hat hat=Hat.None, Glasses glasses=Glasses.None, float height=1)
            {
                npc.appearance = A.Default;
                npc.appearance.skin = skin;
                npc.appearance.hair = hair;
                npc.appearance.hairColour = Colour(colour);
                npc.appearance.eyes = eyes;
                npc.appearance.clothes = top;
                npc.appearance.shirt = Colour(shirt);
                npc.appearance.facialHair = beard;
                npc.appearance.hat = hat;
                npc.appearance.glasses = glasses;
                npc.muscle = muscle;
                npc.height = height;
                npc.seated = false;
            }
            void Trousers(int colour) => npc.appearance.trousers = Colour(colour);
            switch (npc.name)
            {
                case "Customer_brock": Style(92,Skin.Tan,Hair.SideSweep,Blond,Eyes.RaisedBrow,Outfit.Tank,0xF58C26,Beard.Goatee,height:1.05f); break;
                case "Customer_dolores": Style(33,Skin.Chestnut,Hair.Curls,Black,Eyes.Suspicious,Outfit.Hoodie,0x657FA6); break;
                case "Customer_terry": Style(24,Skin.Peach,Hair.SideSweep,Brown,Eyes.WideBlue,Outfit.Tee,0x58BF59,Beard.Moustache,Hat.Cap); break;
                case "Customer_priya": Style(46,Skin.Chestnut,Hair.TopKnot,Black,Eyes.Bright,Outfit.Tee,0xE9B930,glasses:Glasses.RoundGlasses); break;
                case "Customer_serenity": Style(38,Skin.Tan,Hair.TopKnot,Auburn,Eyes.WideBlue,Outfit.Tank,0xF280B3,height:.97f); break;
                case "Customer_gary": Style(58,Skin.Peach,Hair.Bald,Brown,Eyes.Suspicious,Outfit.Tee,0x33408C,Beard.Moustache,glasses:Glasses.Shades); break;
                case "Customer_kevin": Style(12,Skin.Tan,Hair.SideSweep,Black,Eyes.RaisedBrow,Outfit.Hoodie,0x33BFB3,Beard.Goatee); break;
                case "Customer_mildred": Style(18,Skin.Peach,Hair.TopKnot,Silver,Eyes.Bright,Outfit.Stripes,0xAB77D6,glasses:Glasses.RoundGlasses,height:.91f); break;
                // The second wave. Trousers vary too: the shape test only looks at the parts, but the eye doesn't.
                case "Customer_bernard": Style(48,Skin.Chestnut,Hair.Bald,Black,Eyes.RaisedBrow,Outfit.Tee,0xF7F3E8,Beard.Moustache,Hat.Chef); Trousers(0x2B2B33); break;
                case "Customer_ingrid": Style(74,Skin.Peach,Hair.Curls,Silver,Eyes.Suspicious,Outfit.Tank,0xC93A2B,hat:Hat.Headband,height:1.08f); Trousers(0x1F2A5A); break;
                case "Customer_otis": Style(40,Skin.Espresso,Hair.SideSweep,Silver,Eyes.WideBlue,Outfit.Hoodie,0xF2B632,Beard.FullBeard,Hat.Bucket); Trousers(0x5B6B3A); break;
                case "Customer_bibi": Style(20,Skin.Espresso,Hair.TopKnot,0xFF4F9E,Eyes.Bright,Outfit.Stripes,0x33C1D6,hat:Hat.Headband,height:.98f); Trousers(0xF2EDE0); break;
                case "Customer_viktor": Style(84,Skin.Tan,Hair.Bald,Black,Eyes.Suspicious,Outfit.Hoodie,0x2A2536,Beard.Goatee,glasses:Glasses.RoundGlasses,height:1.15f); Trousers(0x17171D); break;
                case "Customer_mo": Style(16,Skin.Chestnut,Hair.Curls,Brown,Eyes.WideBlue,Outfit.Stripes,0xE23B3B,Beard.Goatee,Hat.Cap,height:.86f); Trousers(0xF4F0E6); break;
                case "Customer_beatrix": Style(26,Skin.Peach,Hair.SideSweep,0xF1E3B4,Eyes.RaisedBrow,Outfit.Tank,0x7A1F45,glasses:Glasses.Shades,height:1.1f); Trousers(0x4A1730); break;
                case "Customer_norman": Style(4,Skin.Tan,Hair.SideSweep,0x8F897E,Eyes.WideBlue,Outfit.Tee,0xB9C6D2,Beard.Moustache,glasses:Glasses.RoundGlasses,height:.95f); Trousers(0x6B6357); break;
                case "Citizen_0": Style(22,Skin.Peach,Hair.Bald,Silver,Eyes.Suspicious,Outfit.Stripes,0x8CBF73,Beard.Moustache,glasses:Glasses.RoundGlasses); break;
                case "Citizen_1": Style(82,Skin.Espresso,Hair.Curls,Black,Eyes.Bright,Outfit.Tank,0xEF714D,Beard.FullBeard); break;
                case "Citizen_2": Style(17,Skin.Tan,Hair.Curls,Silver,Eyes.RaisedBrow,Outfit.Tee,0xCC99D9,glasses:Glasses.RoundGlasses,height:.94f); break;
                case "Citizen_3": Style(32,Skin.Espresso,Hair.TopKnot,Black,Eyes.WideBlue,Outfit.Hoodie,0x99734C); break;
                case "Citizen_4": Style(55,Skin.Tan,Hair.SideSweep,Brown,Eyes.Suspicious,Outfit.Tee,0x66CC99,Beard.Goatee,Hat.Cap); break;
                case "Citizen_5": Style(13,Skin.Peach,Hair.SideSweep,Auburn,Eyes.WideBlue,Outfit.Stripes,0xE6D980,glasses:Glasses.RoundGlasses); break;
                case "Citizen_6": Style(28,Skin.Chestnut,Hair.SideSweep,Black,Eyes.RaisedBrow,Outfit.Hoodie,0x598CF2,hat:Hat.Beanie); break;
                case "Citizen_7": Style(36,Skin.Espresso,Hair.Bald,Silver,Eyes.Bright,Outfit.Tee,0x4D4D59,Beard.FullBeard); break;
                case "Citizen_8": Style(8,Skin.Peach,Hair.Curls,Auburn,Eyes.WideBlue,Outfit.Tee,0xD95980,height:1.11f); break;
                case "Citizen_9": Style(41,Skin.Tan,Hair.TopKnot,Blond,Eyes.RaisedBrow,Outfit.Tank,0xF2B333,glasses:Glasses.Shades); break;
                case "CashierFern":
                    Style(24,Skin.Tan,Hair.Curls,Auburn,Eyes.Bright,Outfit.Tee,0x34725B);
                    npc.appearance.badge=A.Badge.NameTag;
                    break;
                case "TruckerDmitri": Style(71,Skin.Peach,Hair.SideSweep,Brown,Eyes.Suspicious,Outfit.Hoodie,0xE67328,Beard.Moustache,Hat.Cap, height:1.07f); break;
                case "NosyNigel":
                    Style(11,Skin.Peach,Hair.Bald,Silver,Eyes.Suspicious,Outfit.Hoodie,0x9C7651,Beard.Moustache,glasses:Glasses.RoundGlasses);
                    npc.seated=true;
                    break;
                default:
                    bool senior = npc.name=="Sergeant_Lentil";
                    bool raid = npc.name.StartsWith("RaidOfficer_");
                    int variant = npc.name switch { "Officer_Kale"=>1, "Officer_Quinoa"=>2, "Officer_Chard"=>3, "RaidOfficer_2"=>2, _=>0 };
                    Style(senior?72:raid?66:32+variant*8,(Skin)variant,Hair.SideSweep,senior?Silver:Black,
                        variant==2?Eyes.RaisedBrow:Eyes.Suspicious,Outfit.Tee,senior?0x203751:0x325779,
                        senior?Beard.Moustache:variant==1?Beard.Goatee:Beard.CleanShaven,Hat.Officer,raid?Glasses.Shades:Glasses.None);
                    npc.appearance.badge=A.Badge.Star;
                    break;
            }
        }
    }
}
