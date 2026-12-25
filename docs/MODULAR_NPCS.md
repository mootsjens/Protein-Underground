# Modular NPCs

![Six characters rendered in Unity](images/modular-npcs.png)

Use **Protein Underground → Characters → Add Modular NPC** or select an existing NPC in Burrows. Edit the **Modular NPC** component on the root. The generated Character child is temporary. Save the root in a scene or prefab to retain the design.

* Adjust **Muscle** from 0 to 100. The presets use 0, 45 and 100. Height is independent.
* **Shuffle face and clothes** keeps the build, hair colour, headwear, glasses and badge. Multi-select NPCs to generate different looks together.
* **Hat** has a headband, a bucket hat and a chef's hat besides the cap and beanie. A headband leaves the hair showing.
* **Finery** has bow ties, ties, cravats, pearls, gold chains, loafers, polished shoes, pumps, white gloves (evening gloves with bare arms) and a cane. **Accent** colours ties, hat bands, belts, sashes, the jumper over the shoulders, evening waistcoats, pumps and coloured glasses.
* No two people in town may share the same parts (skin, hair, beard, clothes, hat and glasses), whatever their colours. `CastTests` checks the whole scene.
* **Seated** fits the pose used by Nosy Nigel. Supply the chair separately.
* New models are visual only. Add behaviour, navigation, interaction and networking to the root as needed. Existing Burrows NPCs keep those components.

## The good wardrobe

![The twelve people of Maple Heights and Crown Park](images/residents-lineup.png)

| | Maple Heights | Crown Park |
| --- | --- | --- |
| **Clothes** | Blazer, Polo (jumper over the shoulders), Cardigan, Sun Dress, Waistcoat | Dinner Jacket (with tails), Ball Gown, Fur Coat |
| **Hat** | Sun Hat, Flat Cap | Top Hat, Tiara |
| **Hair** | Slick Back, Bob, Waves | Updo |
| **Facial hair** | Handlebar | Imperial |
| **Glasses** | Cat Eye | Monocle |

Mix them as you like: every part works with every other, at any muscle and height. A tiara leaves the hair showing. Under a dress, **Trousers** is the colour of the legs.

Jackets and jewellery are laid over the same rings as the shirt, so they grow with it. Skirts and coat tails follow both legs when somebody walks, sits or lies on the bench. The code is in `CharacterModel.Fancy.cs`. Scenes store the option numbers, so add new options at the end of their list. Players can't wear these yet: their save only has room for four of each part.

## Vegans who always snitch

![The six vegans who report everything](images/vegans-lineup.png)

| Part | Options |
| --- | --- |
| **Clothes** | Tie Dye, Poncho, Fringe Vest (with bell-bottoms), Maxi Dress |
| **Hair** | Dreads, Mohawk, Space Buns, Curtains |
| **Hat** | Flower Crown (leaves the hair showing) |
| **Glasses, neck, shoes** | Tea Shades, Peace Beads, Sandals |

**Scrawny** makes anybody thinner than muscle 0: the same growth, run backwards. The code is in `CharacterModel.Hippie.cs`.

**Always Snitches** on a citizen in the Citizen Roster makes them report everything illegal they notice. **Protein Underground → Characters → Add Vegans Who Always Snitch** puts the six back after a scene rebuild; run it after the residents.

## People of the later areas

Set **Area** and **Area Hangout** on a customer to let them live in Maple Heights or Crown Park. Until the gate opens nobody introduces them, and the introduction arrives once it does. A customer the crew already knows from an older save waits at **Home Position** in the Burrows until then. **Protein Underground → Characters → Add Residents of the Later Areas** builds the people, strollers and meeting spots of both areas again after a scene rebuild.

![Brock at muscle levels 0, 25, 50, 75 and 100](images/npc-muscle.png)

Call `npc.SetMuscle(75f)` to change the base physique. Call `npc.Refresh()` after modifying appearance, height or seating from code. Walking and running use the distance the root moves, scaled to leg length. The supporting foot moves back as the root moves forward.

## Customer growth

Successful handoffs, runner deliveries and street sales add growth to the buyer. How much depends on the product: each product has **Buyer Muscle** per unit. The buyer grows by **Buyer Growth Per Hour** (2, on Muscle Settings) until they have used up the purchase. Repeat sales add to what is still to come and to what is left. The combined physique caps at 100.

| Product | Muscle per unit | Kept for | Then fades per hour |
| --- | --- | --- | --- |
| Milk (litre) | 3 | 12 h | 0.8 |
| Eggs (dozen) | 6 | 24 h | 0.5 |
| Protein shake (bottle) | 5 | 16 h | 0.7 |
| Protein bars (pack) | 4 | 30 h | 0.4 |
| Homemade powder (tub) | 10 | 36 h | 0.5 |
| Whey (tub) | 14 | 48 h | 0.4 |

New products start at 4 / 24 h / 0.5. Change them in each product's **Buyers** section.

The Inspector shows the authored base. SalesDirector saves and replicates the bonus separately, including growth still pending. Older saves start with zero bonus.

### Muscle economy

Gains from your product do not last. Once a buyer has used up their supply, they keep the size for the product's **Buyer Retention Hours**, then lose **Buyer Fade Per Hour** until they are back to their own build. When a buyer has had several products, these are blended by how much muscle each one gave, so a tub of whey on top of a litre of milk mostly lasts like whey. A customer texts you when the fading starts.

Big buyers are also evidence. Each buyer with more bonus muscle than **Conspicuous Bonus** (30) adds district heat every game hour, up to **Conspicuous Heat Per Hour** (0.6) at 100. Above **Question Bonus** (60), officers can stop them, with up to **Question Chance Per Hour** (3%) at 100. A questioned buyer loses **Question Bonus Lost** (half) of their gains and starts fading at once, the district gains **Question Heat** (8), and a customer texts you about it. These values live on Heat Settings. The rules are in `BuyerGrowth` and `BuyerGrowthRules` in `SalesDirector.Growth.cs`.

The scene builders use `NpcRosterBuilder` for initial appearances and placeholder renderer references. Edit those defaults when changing how a rebuilt scene should look. Big Ron and Edda keep their bespoke models.

## Drawing a crowd

Everybody is made of about a hundred small parts that are each drawn on their own. `CrowdCulling` therefore leaves out who the player can't see, just before the camera renders. Somebody is hidden when one solid box covers them and their shadow completely, or when the ground does (the sewers). In view, parts smaller than a pixel or so are skipped. It only touches `forceRenderingOff` on the parts: walking, thinking and colliders go on. Other cameras (mirror, photos, map) see everybody. The rules are in `Sightlines`.

A new kind of building hides people once its `GeneratedModel` returns true for **HidesPeople**. Only do that when its tall colliders are really drawn as solid walls.

## Patrol reactions

| Surprised | Scowling | Second warning |
| --- | --- | --- |
| ![Raised brows](images/officer-surprise.png) | ![Clenched jaw](images/officer-scowl.png) | ![Officer shouting](images/officer-shout.png) |

After a resisted shove, the officer recoils, holds a surprised expression, then scowls. The second warning starts 1.65 seconds after resistance. The two-handed shove follows 1.8 seconds after the warning starts. Leaving the lane cancels any remaining actions. These timings live in `OfficerNpc.Patrol.cs`. The mouth animation in `CharacterModel.Patrol.cs` follows the syllables in `OfficerMoveAgain.wav` at 0.88 playback speed.
