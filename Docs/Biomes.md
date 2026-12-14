# Biome progression and equipment

This is a design plan. The resource lists describe possible themes and additions. They do not replace existing spawn tables.

## Progression

- Permanent progression unlocks **biomes only**. An unlocked biome joins the candidate pool for future runs and can appear repeatedly. Its appearance is never guaranteed.
- During a run, players still pay coins for adjacent regions, upgrades and harvesting permissions. Only wood starts unlocked. Continue preserves purchased permissions for that run.
- Equipment appears automatically. It has no purchase cost, permanent upgrades or stat bonuses.
- Keep three choices per expansion and the current ten-region finish condition. The twenty biomes form a pool, not a mandatory checklist.
- Preserve shared-seed reproducibility. Before filtering offers by profile, define how a replay captures the original biome pool and generation version. Unlocking a biome must not change a saved run or its rerolls.

## Daily mission and optional rewards

- Start with one daily mission that can be completed using the player's available biomes and resources. Keep it separate from the competitive Daily Challenge. Award permanent biome progress for playing. Skip daily login rewards.
- Offer optional rewarded ads to double the daily mission reward or the standard run completion reward, once per claim. Keep the base reward available if the ad fails. Exclude one-time bonuses from doubling.
- For normal runs, test two free rerolls and two extra rerolls per ad, with up to two ads after free rerolls run out. Pause the clock during ads. Exclude ad rerolls from shared seeds, speedruns and Daily Challenges.
- Reward amounts and limits are provisional. Simulate ads during development before choosing an SDK. Leave ad-based biome trials, forced ads and banners out of the initial scope. Defer cosmetics and in-app purchases.

## Deferred idea — Lucky Wagon

Inspired by How to Fish, a trader on the starting hex could let players risk part of their carried resources for a variable coin payout before selling. Regular sales would remain available. No mechanic or odds have been approved.

Revisit after the core progression loop is playable. Compare a wheel, double or nothing and mystery trades. Check the risk of stranding players without resources, competitive fairness and mobile age ratings. Keep real money, ad-based loss recovery and permanent progress out of the wager. Separately consider a cheaper random unlock guaranteed to grant a new biome.

## Visible equipment

Show the biome's signature tool in the player's hand when entering the region, including between harvests. Forest uses only the axe, Desert the pickaxe and Farm the sickle. These three choices are the starting direction. The other tools below are proposals.

For mixed activities, test a temporary action override. For example, Creek can show a rod by default, switch to a shovel for clay, then return to the rod. Decide whether to allow exceptions before implementation. Preserve existing fishing, hand gathering and backpack animations.

## Proposed roster

All 20 biomes are in the current selection pool. The proposed starting four are Forest, Rocky, Farm and Creek. The resource ideas below include future additions. A seven-region finish is under consideration.

| Biome | Resource ideas | Signature tool | Proposed availability |
| --- | --- | --- | --- |
| Forest | Wood, Amber | Axe | Initial |
| Desert | Cactus Fiber, Sandstone | Pickaxe | Unlock |
| Rocky | Stone, Copper, Iron | Pickaxe | Initial |
| Farm | Wheat, Pumpkin | Sickle | Initial |
| Creek | Fish, Clay | Fishing rod | Initial |
| Autumn Grove | Wild Mushroom, Chestnut | Basket | Unlock |
| Snowfield | Ice Stone, Pine Cone | Pickaxe | Unlock |
| Crystal Caverns | Crystal, Gold | Pickaxe | Unlock |
| Coast | Pearl, Coral | Shell knife | Unlock |
| Volcanic Fields | Obsidian, Sulfur | Pickaxe | Unlock |
| Swamp | Reed, Peat | Sickle | Unlock |
| Bamboo Forest | Bamboo, Bamboo Shoot | Machete | Unlock |
| Tropical Jungle | Banana, Rubber | Knife | Unlock |
| Orchard | Apple, Honey | Basket | Unlock |
| Salt Flats | Salt Crystal, Gypsum | Pickaxe | Unlock |
| Mushroom Forest | Giant Mushroom, Glow Spore | Knife | Unlock |
| Coral Lagoon | Starfish, Seaweed | Net | Unlock |
| Canyon | Silver, Turquoise | Pickaxe | Unlock |
| Blossom Garden | Cherry, Blossom | Basket | Unlock |
| Ancient Ruins | Ancient Marble, Jade | Pickaxe | Unlock |

## Open decisions

- Choose how players earn biome unlocks. No additional currency, prices or unlock order have been agreed.
- Check that the initial pool supports every required harvesting permission and that each new biome offers a distinct route or harvesting choice.
