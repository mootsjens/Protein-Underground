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
using Neck = ProteinUnderground.World.NpcAppearance.Neckwear;
using Shoes = ProteinUnderground.World.NpcAppearance.Shoes;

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
            void Finery(int trousers, int accent, Neck neck, Shoes shoes, bool gloves=false, bool cane=false)
            {
                Trousers(trousers);
                npc.appearance.accent = Colour(accent);
                npc.appearance.neck = neck;
                npc.appearance.shoes = shoes;
                npc.appearance.gloves = gloves;
                npc.appearance.cane = cane;
            }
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
                // Maple Heights: the good clothes.
                case "Customer_bernard": Style(48,Skin.Chestnut,Hair.Bald,Black,Eyes.RaisedBrow,Outfit.Blazer,0xF7F3E8,Beard.Handlebar,Hat.Chef); Finery(0x2B2B33,0xC23B32,Neck.Cravat,Shoes.Polished); break;
                case "Customer_ingrid": Style(74,Skin.Peach,Hair.Curls,Silver,Eyes.Suspicious,Outfit.Polo,0xF2EDE0,hat:Hat.Headband,height:1.08f); Finery(0x1F2A5A,0xC93A2B,Neck.None,Shoes.Trainers); npc.appearance.shirt=Colour(0xE4574A); npc.appearance.accent=Colour(0xF2EDE0); break;
                case "Customer_otis": Style(40,Skin.Espresso,Hair.SideSweep,Silver,Eyes.WideBlue,Outfit.Cardigan,0xF2B632,Beard.FullBeard,Hat.Bucket); Finery(0x5B6B3A,0x3E6B63,Neck.Tie,Shoes.Loafers); break;
                case "Customer_bibi": Style(20,Skin.Espresso,Hair.Bob,0xFF4F9E,Eyes.Bright,Outfit.SunDress,0x33C1D6,glasses:Glasses.CatEye,height:.98f); Finery(0x5A3226,0xFFD23F,Neck.Pearls,Shoes.Pumps); break;
                case "Customer_mo": Style(16,Skin.Chestnut,Hair.Curls,Brown,Eyes.WideBlue,Outfit.Waistcoat,0xE23B3B,Beard.Goatee,Hat.Cap,height:.86f); Finery(0xF4F0E6,0x2F6FD0,Neck.BowTie,Shoes.Polished); break;
                case "Customer_norman": Style(4,Skin.Tan,Hair.SideSweep,0x8F897E,Eyes.WideBlue,Outfit.Blazer,0x6F8FAE,Beard.Moustache,glasses:Glasses.RoundGlasses,height:.95f); Finery(0x6B6357,0x7E3B4E,Neck.Tie,Shoes.Loafers); break;
                // Crown Park: everything in the wardrobe at once.
                case "Customer_viktor": Style(84,Skin.Tan,Hair.Bald,Black,Eyes.Suspicious,Outfit.DinnerJacket,0x2A2536,Beard.Goatee,glasses:Glasses.RoundGlasses,height:1.15f); Finery(0x17171D,0x8E1F3C,Neck.BowTie,Shoes.Polished,gloves:true); break;
                case "Customer_beatrix": Style(26,Skin.Peach,Hair.Updo,0xF1E3B4,Eyes.RaisedBrow,Outfit.BallGown,0x8E2350,hat:Hat.Tiara,height:1.1f); Finery(0xE9C6B5,0xF0B93A,Neck.Pearls,Shoes.Pumps,gloves:true); break;
                case "Customer_reginald": Style(34,Skin.Peach,Hair.SideSweep,0xE9E2D3,Eyes.RaisedBrow,Outfit.DinnerJacket,0x27463F,Beard.Handlebar,Hat.TopHat,Glasses.Monocle); Finery(0x3B3A44,0xE0A42E,Neck.Cravat,Shoes.Polished,gloves:true,cane:true); break;
                case "Customer_odette": Style(44,Skin.Espresso,Hair.Waves,0x3A1420,Eyes.Bright,Outfit.BallGown,0x1F8A6B,height:1.04f); Finery(0x5A3226,0xF4C542,Neck.GoldChain,Shoes.Pumps); break;
                case "Customer_barnaby": Style(8,Skin.Tan,Hair.SlickBack,Blond,Eyes.Suspicious,Outfit.FurCoat,0x7A4FC0,glasses:Glasses.Shades,height:1.06f); Finery(0xF2EDE0,0x231F2B,Neck.GoldChain,Shoes.Loafers); break;
                case "Customer_contessa": Style(14,Skin.Chestnut,Hair.Updo,Silver,Eyes.Suspicious,Outfit.FurCoat,0xB23A3A,glasses:Glasses.CatEye,height:.92f); Finery(0x2B2B33,0xF2C14E,Neck.Pearls,Shoes.Pumps,cane:true); break;
                // Wanda Washburn of Suds & Duds: rollers, cat-eye glasses and a cardigan that has seen things.
                case "LaundretteWanda": Style(26,Skin.Peach,Hair.Bob,0xC0457A,Eyes.Suspicious,Outfit.Cardigan,0x7FC8C0,glasses:Glasses.CatEye,height:.95f); Finery(0x4A4F6B,0xF2B632,Neck.Pearls,Shoes.Loafers); break;
                // Dot, forty years of coffee and no questions. Clerk Turnip, eleven years behind the only open window.
                case "DinerDot": Style(38,Skin.Peach,Hair.Updo,0xE9A23B,Eyes.RaisedBrow,Outfit.Cardigan,0xF29CA3,glasses:Glasses.CatEye,height:.97f); Finery(0x3F8F8C,0xF6F3EA,Neck.Pearls,Shoes.Loafers); break;
                case "RationClerk": Style(3,Skin.Tan,Hair.SlickBack,Silver,Eyes.Suspicious,Outfit.Waistcoat,0x5E6B52,Beard.Moustache,glasses:Glasses.RoundGlasses,height:1.02f); Finery(0x3B3F38,0x8E2A2A,Neck.BowTie,Shoes.Polished); break;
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
                // Strollers: two in Maple Heights, two in Crown Park.
                case "Citizen_10": Style(19,Skin.Peach,Hair.SideSweep,Auburn,Eyes.RaisedBrow,Outfit.Cardigan,0x4F7F5E,Beard.Handlebar,Hat.FlatCap); Finery(0x8A6B4B,0xE8C07A,Neck.BowTie,Shoes.Loafers); break;
                case "Citizen_11": Style(15,Skin.Chestnut,Hair.Waves,Black,Eyes.WideBlue,Outfit.SunDress,0xF6C9D8,hat:Hat.SunHat,height:1.02f); Finery(0xC98A6B,0x5C9E62,Neck.None,Shoes.Pumps); break;
                case "Citizen_12": Style(22,Skin.Espresso,Hair.Curls,Silver,Eyes.Suspicious,Outfit.DinnerJacket,0x7C2430,Beard.Imperial,Hat.TopHat); Finery(0x26222C,0x2B2B33,Neck.BowTie,Shoes.Polished,cane:true); break;
                case "Citizen_13": Style(12,Skin.Tan,Hair.Bob,0x2C2230,Eyes.Bright,Outfit.BallGown,0x3F6FD8,hat:Hat.Tiara,height:.97f); Finery(0xC98A6B,0xF4EFE4,Neck.Pearls,Shoes.Pumps,gloves:true); break;
                // True believers: dyed hair, hippie clothes, not a gram of muscle.
                case "Citizen_14": Style(0,Skin.Peach,Hair.Dreads,0x2F7BFF,Eyes.WideBlue,Outfit.Poncho,0xC9572E,Beard.FullBeard,height:1.12f); Finery(0x6B5B3E,0x2E8C86,Neck.PeaceBeads,Shoes.Sandals); npc.appearance.scrawny=true; break;
                case "Citizen_15": Style(0,Skin.Tan,Hair.Mohawk,0x35D04A,Eyes.Suspicious,Outfit.TieDye,0x7A3FD0,glasses:Glasses.RoundGlasses,height:1.08f); Finery(0x3F5F8F,0x28C7C0,Neck.PeaceBeads,Shoes.Sandals); npc.appearance.scrawny=true; break;
                case "Citizen_16": Style(0,Skin.Peach,Hair.Curtains,0xE0202E,Eyes.RaisedBrow,Outfit.FringeVest,0xF0D9A0,Beard.Goatee,glasses:Glasses.TeaShades,height:1.15f); Finery(0x5E7F3A,0xF08A24,Neck.PeaceBeads,Shoes.Sandals); npc.appearance.scrawny=true; break;
                case "Citizen_17": Style(0,Skin.Tan,Hair.SpaceBuns,0xFF4FC0,Eyes.WideBlue,Outfit.MaxiDress,0x4FA36B,hat:Hat.FlowerCrown,height:1.03f); Finery(0xC98A6B,0xF2C230,Neck.PeaceBeads,Shoes.Sandals); npc.appearance.scrawny=true; break;
                case "Citizen_18": Style(0,Skin.Chestnut,Hair.Curtains,0x18C9C4,Eyes.Suspicious,Outfit.TieDye,0xE8517A,hat:Hat.Headband,height:1.06f); Finery(0x4A3A6B,0x3D7BE0,Neck.None,Shoes.Sandals); npc.appearance.scrawny=true; break;
                case "Citizen_19": Style(0,Skin.Espresso,Hair.Dreads,0x9A3FF0,Eyes.RaisedBrow,Outfit.MaxiDress,0xE9862E,glasses:Glasses.TeaShades,height:1.1f); Finery(0x5A3226,0x2FA8A0,Neck.PeaceBeads,Shoes.Sandals); npc.appearance.scrawny=true; break;
                // The Harbour: jumpers that have seen weather.
                case "Citizen_20": Style(66,Skin.Tan,Hair.Mohawk,Auburn,Eyes.RaisedBrow,Outfit.Stripes,0x2F5878,Beard.CleanShaven,Hat.Headband,height:1.06f); Finery(0x2B3640,0xE07A34,Neck.None,Shoes.Trainers,gloves:true); break;
                case "Citizen_21": Style(28,Skin.Chestnut,Hair.Waves,Silver,Eyes.Suspicious,Outfit.Cardigan,0x3E6B63,Beard.FullBeard,Hat.Bucket,height:.96f); Finery(0x5B6B3A,0xF2B632,Neck.None,Shoes.Trainers); break;
                // The Ministry Quarter: people who own a stamp.
                case "Citizen_22": Style(9,Skin.Peach,Hair.Updo,Silver,Eyes.Suspicious,Outfit.Waistcoat,0x2F6A4B,glasses:Glasses.Monocle,height:1.08f); Finery(0x26303A,0xF0B23E,Neck.BowTie,Shoes.Polished,gloves:true,cane:true); break;
                case "Citizen_23": Style(6,Skin.Espresso,Hair.Bob,Black,Eyes.WideBlue,Outfit.Cardigan,0x9BC46A,glasses:Glasses.RoundGlasses,height:.93f); Finery(0x4C5560,0xC8392B,Neck.Tie,Shoes.Loafers); npc.appearance.scrawny=true; break;
                case "WharfCaptain": Style(55,Skin.Peach,Hair.Curls,Silver,Eyes.RaisedBrow,Outfit.Blazer,0x24425C,Beard.FullBeard,Hat.Cap,height:1.04f); Finery(0x26303A,0xF2EDE0,Neck.Cravat,Shoes.Polished); break;
                case "Officer_Anchovy":
                    Style(36,Skin.Chestnut,Hair.SideSweep,Black,Eyes.Suspicious,Outfit.Tee,0x24425C,Beard.Handlebar,Hat.Officer);
                    npc.appearance.badge=A.Badge.Star;
                    break;
                case "Inspector_Drayne":
                    Style(58,Skin.Peach,Hair.SideSweep,Silver,Eyes.Suspicious,Outfit.Tee,0x4B6B3A,Beard.Imperial,Hat.Officer,height:1.05f);
                    npc.appearance.badge=A.Badge.Star;
                    break;
                case "Captain_Chicory":
                    Style(64,Skin.Espresso,Hair.SlickBack,Silver,Eyes.RaisedBrow,Outfit.Blazer,0x1F4F3F,Beard.Imperial,Hat.Officer,height:1.1f);
                    Finery(0x20302B,0xF0B23E,Neck.Cravat,Shoes.Polished,gloves:true);
                    npc.appearance.badge=A.Badge.Star;
                    break;
                case "Guard_Rutabaga":
                    Style(48,Skin.Tan,Hair.Bald,Brown,Eyes.Suspicious,Outfit.Polo,0x6E3F6B,Beard.Handlebar,Hat.Officer,height:.97f);
                    npc.appearance.badge=A.Badge.Star;
                    break;
                case "Guard_Celery":
                    Style(18,Skin.Peach,Hair.Curtains,Auburn,Eyes.WideBlue,Outfit.Polo,0x7FA24A,hat:Hat.Officer,height:1.13f);
                    npc.appearance.badge=A.Badge.Star;
                    break;
                case "CashierFern":
                    Style(24,Skin.Tan,Hair.Curls,Auburn,Eyes.Bright,Outfit.Tee,0x34725B);
                    npc.appearance.badge=A.Badge.NameTag;
                    break;
                case "TruckerDmitri": Style(71,Skin.Peach,Hair.SideSweep,Brown,Eyes.Suspicious,Outfit.Hoodie,0xE67328,Beard.Moustache,Hat.Cap, height:1.07f); break;
                case "NosyNigel":
                    Style(11,Skin.Peach,Hair.Bald,Silver,Eyes.Suspicious,Outfit.Hoodie,0x9C7651,Beard.Moustache,glasses:Glasses.RoundGlasses);
                    npc.seated=true;
                    break;
                // Somebody new every time (StrangerNpc.Look). This one is only for the editor.
                case "Stranger": Style(14,Skin.Tan,Hair.SlickBack,Brown,Eyes.Suspicious,Outfit.Cardigan,0xB98AC4,hat:Hat.FlatCap); break;
                // The Evidence Room's night guard. As red as the name.
                case "Officer_Radish":
                    Style(40,Skin.Peach,Hair.SideSweep,Auburn,Eyes.Suspicious,Outfit.Tee,0x325779,Beard.FullBeard,Hat.Officer);
                    npc.appearance.badge=A.Badge.Star;
                    break;
                // Undercover. He takes over the stranger's face (OfficerNpc.WearFace); this is who he is at the station.
                case "Officer_Sprout":
                    Style(36,Skin.Tan,Hair.Curls,Auburn,Eyes.RaisedBrow,Outfit.Tee,0x325779,hat:Hat.Officer);
                    npc.appearance.badge=A.Badge.Star;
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
