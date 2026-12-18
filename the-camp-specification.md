# FAR HORIZON — Stage I: The Camp

Consolidated development specification · Source: `dalniy_rubezh_merged_english.pdf`, Part I §§1–20 and Part II §§1–7. Page numbers below refer to that PDF.

**Status key.** **Agreed** = explicitly agreed, accepted, or directly specified by the source, not necessarily a complete implementation. **Provisional** = proposal, working threshold or test setting requiring confirmation/testing. **Open decision** = unresolved or insufficiently specified. Status applies to each requirement or table, not automatically to its entire section. Source labels sometimes conflict; see §5 before implementing affected rules. “Not specified in source” means no value or algorithm is supplied, not permission to invent one.

## 1. Executive summary

1. **Agreed:** A real-time prehistoric settlement strategy stage, around 10,000 BCE, lasting several dozen in-game years; the day 20–22 challenge is an early event, not its end (I.1).
2. **Agreed:** The player chooses goals and places; inhabitants autonomously select tasks and workers. No manual profession or worker assignment (I.2; II.1).
3. **Agreed:** Start with 10–12 inhabitants including up to two children; each settlement has a maximum population of 70 (I.3).
4. **Agreed:** Survival, fire, biome-appropriate shelter and the map’s challenge form the victory goals; exact completion evaluation is not specified (I.1).
5. **Agreed:** Only delivered resources enter settlement stocks. Clear status, obstacles and next steps are essential; work survives a rest-related handoff (I.2, I.7).
6. **Agreed:** Explore a reproducible, ecologically coherent map; unknown plants require three separate encounters to identify (I.6–7).
7. **Agreed:** Up to five settlements can be founded by splitting the existing population; no sea or ocean crossings during this stage (I.5).
8. **Agreed:** Six preventable deaths during the transition to sedentary life mean defeat, but the end of that period remains provisional (I.16).
9. **Provisional:** Most numerical balance, recipes, birth probabilities, animal recovery and several task/UI details require testing; conflicting versions remain visible below.
10. **Open decision:** Select and confirm compatible prototype interpretations of housing, recipes, spoilage, calendar and other conflicts before treating affected systems as settled.

## 2. Core design pillars

- **Agreed — Intent, not micromanagement:** player sets what and where; community chooses who and when, using skills, inclinations, accessibility and activity. Exact selection weights: **Not specified in source** (I.2).
- **Agreed — Readable autonomy:** visible progress, needs, impediments and next steps; retain work and permit autonomous handoff (I.2).
- **Agreed — Grounded prehistory:** terrain, weather, natural lighting, materials and silhouettes; local ecology and period-consistent animals; no medieval architecture, objects, weapons or clothing (I.1, I.6).
- **Agreed — Discover and adapt:** resources and dangers are learned through exploration; shelter and challenge depend on biome (I.6–7, I.11, I.14).
- **Agreed — A living community:** needs, movement, age, rest, injury, births and death shape a long-running settlement; avoid conflating the early challenge with stage completion (I.1, I.3, I.15).
- **Provisional — Test rather than canonize:** balance hypotheses and unfinished prototype models must remain distinguishable from accepted boundaries (I.19–20; II.7).

## 3. Consolidated specification

### Scope and stage goals
**Agreed (I.1, I.18):** Provide food and water, master fire, prepare housing suitable for the biome and overcome the map’s main challenge, which can concern predators, weather, heat, water or cold. Level 2 housing is not itself mandatory. Stage I alone is in scope; future-stage architecture may be supported where explicitly needed, but later stages are not designed here. Conditions for checking all goals and their timing: **Not specified in source**.

### Player control and autonomous inhabitants
**Agreed (I.2, II.1):** Place buildings, mark gathering areas, order exploration and choose settlement sites; inhabitants select eligible work without a profession panel or manual assignments. Per-building priority is zero, medium or high; zero pauses that building, and priority does not select a worker. Selecting an inhabitant reveals skills and inclinations; short unique nicknames are unrelated to job or current task. Worker count at a building is optional. **Provisional (II.1):** changing/canceling an action requires approval.

### Task system and feedback
**Agreed (I.2, I.7, II.3):** Explain status, requirements, accessible resources, obstacles and next step. After a zone is confirmed its highlight disappears, but its task continues; gather known, obtainable and carryable resources. An item inaccessible to one inhabitant does not block gathering other items. When accessible resources are exhausted, end the task and show a notification for 20 seconds; clicking it moves the camera there. Notify the player of resource exhaustion or exploration problems and let them decide what next. On rest, retain task progress and allow a suitable free inhabitant to continue; otherwise wait.

**Provisional (II.1, II.3):** Statuses: awaiting worker; traveling to target; in progress; paused with reason and next step; completed with result. Show travel, gathering, carrying and delivery separately. Multiple gatherers select separate objects; several people do not speed up one object. Cancellation remains unapproved.

### Population, age and demographics
**Agreed (I.3):** All inhabitants, including children, consume food and water and count toward housing and population from birth. Under 6 do not work; ages 6–11 may autonomously choose light, safe tasks; 12+ may choose adult tasks. Only women give birth; no women means no births. Pregnancy lasts nine in-game months. Children may not exceed half the settlement population; settlement limit 70. Treatment when deaths produce an excess is provisional, not a retroactive removal rule.

**Provisional (I.3–4):** Annual pregnancy and work-capacity models appear in §4. **Current interpretation (I.3):** Before age 30, age alone does not trigger a death roll; death can result from hunting, fishing, illness, injury, hunger, thirst, climate or attack. From 30 these factors continue and age increases vulnerability (**current interpretation**, I.3). An extra 5 percentage points per decade after age 30 during dangerous events is unapproved; the former annual old-age death-risk table no longer applies. Illness frequency and age-related capacity effects are unapproved. For children 6–8, candidate tasks are gathering familiar safe plants near camp, small dry twigs, light carrying within settlement and stacking small resources. For 9–11, these tasks extend into explored territory, plus short-distance light deliveries, stock sorting and simple construction assistance without heavy loads, dangerous tools or height. Proposed exclusions: hunting, long-distance exploration, heavy carrying, fire work and fishing in dangerous places. Children work more slowly and rest more; amounts **Not specified in source**.

### Settlements and caves
**Agreed (I.5):** Up to five settlements, in the same or different biomes, can improve access to distant resources. Founding splits existing population; it creates no people. Player selects the site; group and supplies are assembled automatically and displayed before departure. No sea/ocean crossing. An explored cave may be selected as a site and used as natural shelter after checking capacity, animals, dampness, flooding and access. Fire inside only where smoke exits safely; otherwise near entrance or outside.

**Provisional (I.5):** Settlements have separate stocks and needs, with resources transported between them; a new site needs water and a means of shelter. Exact founding conditions, selection algorithm and impact on the original settlement: **Not specified in source**.

### Map, biomes and resources
**Agreed (I.6, II.3):** Player chooses climate and season or they are generated randomly; a seed reproduces the map, with manual seed entry and regeneration. A month is 30 in-game days. Terrain includes forests, clearings, meadows, open spaces, mountains, hills, ravines, fissures, pits, valleys, rivers and lakes. Route around impassable terrain and make detours understandable. Maps should be harsh, not unwinnable. Biomes: birch and coniferous forest, steppe, one desert type, tundra, jungle and tropical forest.

A freshwater source exists somewhere, possibly undiscovered. Within 1 km of camp at least one of food, stones, naturally fallen wood/twigs or water exists; desert wood is not required if local food exists. Materials or natural shelter suffice for at least first housing; at least one cave exists, possibly occupied by dangerous animals. Natural materials occur in small groups, not large artificial piles. Logs are building materials; branches/sticks are tool materials.

**Provisional (I.6):** “Cold Grasslands,” “Birch Frontier,” “Great Riverlands,” “Land of Warm Rains” and “Dry Valleys” are descriptive working in-game names, not actual geographic locations. Proposed ecological analogues include cold northern open country, temperate Eurasian forest-steppe, North American plains/river valleys and Southeast Asian tropical forest; mappings and species lists are not finalized. Select species for a specific region and date; do not combine distant continents without reason. Local resources can include berries, nut-bearing and other shrubs, fruits, roots, tubers, a limited number of edible plants, medicinal plants, birds, nests, eggs, fish, game and stone. Avoid overabundant cultivated vegetables and reducing tree numbers. Saber-toothed predators are conditional on an appropriate local period/profile.

### Exploration and knowledge
**Agreed (I.7, I.17):** Unknown objects may appear blurred or with question marks; plants are identified after three separate encounters, not repeated consecutive clicks on one object. Observation, attempted gathering and an in-game taste test may count. This is game behavior, not real-world advice. Metals are unavailable. A range is an area of possible presence, not an exact animal position. Danger appears after exploration or encounter.

**Provisional (I.17; II.6):** Unknown: blurred silhouette/question mark; suspected: open-contour pictogram; known: small clear pictogram; possible animal range: soft dashed outline and tracks; confirmed: thin closed outline and animal symbol. “Tracks and notches” is a proposed original motif. Check visual shapes/colors at map scale; final assets require modeling. Animal display detail appears below.

### Movement and provisions
**Agreed (I.8):** Flat-ground base speed is 4 km/h. The source notes that 1 km each way takes about 30 minutes round trip, excluding gathering. **Provisional:** other terrain multipliers and scout provisions are in §4. A scout’s found food enters shared stocks only after delivery. Show a forecast of provisions for return; precise route/consumption calculation remains open.

### Food, water and spoilage
**Agreed (I.9):** Starting stocks: 20 berries = 20 portions, 10 fuel branches and 10 stones; no finished tools. Every inhabitant consumes 2 food portions/day, one morning and one evening, and 2 water units/day. Until water carrying is learned, visit the source daily. Only delivered items become shared stock. Early-challenge reserve calculations are not provisions for the entire stage. The core loop checks food, water, rest, spoilage, weather and calendar events at the end of each daily cycle (I.2); precise timing relative to meals is **Not specified in source**.

**Provisional (I.9):** Shelf life, subsequent spoilage, seasonal and weather modifiers, and berry gathering baseline are in §4. **Conflicting prototype option (II.5):** omit spoilage from the first prototype; do not treat omission as an approved permanent rule.

### Hunting and fishing
**Agreed (II.2, II.6):** Hunting orders require an explored area with an animal range. A confirmed range card shows the species and an estimated range without the word “approximately,” e.g., “Deer / 6–10 individuals”; the estimate is not an exact count. Before species discovery neither species nor population is shown. Early inhabitants can eliminate a range’s animals completely; as the community develops it begins maintaining balance. **Provisional:** range display, hunting probabilities, yields, population recovery and fishing models are in §4. No species is universal across maps.

**Agreed (I.10):** Coastal resources can be discovered on coastal maps but are not guaranteed. Sea and ocean fishing is possible, but there is no crossing during this stage; boats and ships are outside scope. Seawater is not potable.

### Housing, fire and tools
**Agreed (I.11–12):** Housing has two levels, with Level 2 the stage limit. Biome protection, not Level 2 itself, is the goal. I.11 gives 4 poles + 4 hides as a baseline where materials exist, allows local substitutes, and says first housing must not require mandatory hunting or rare materials. An explored cave may serve as housing. The competing shelter capacity and recipes are unresolved (§5).

Fire is mastered by experimentation with stones and dry grass; its construction option unlocks afterward. Five branches burn for 5 hours; 8 branches are needed for a night. Fire warms, repels predators and later unlocks cooking higher-quality food; water gradually extinguishes it and wind may spread it to vegetation. Inhabitants learn to choose a safe site or clear surrounding ground. **Provisional:** torch illuminates, does not replace campfire warmth or guarantee predator protection; its recipes, burn duration and all tool recipes/labor are in §4. Axe obtains wood/poles, spear serves hunting and defense, knife processes hides. Durability and skill-unlock conditions: **Not specified in source**.

### Skills and storage
**Agreed (II.5):** Separate skill-tree tab; root “Observing Nature,” skills unlock gradually through actions and observations, without manual training assignments or point allocation. Show skill state and progress. **Provisional:** skill set, learning thresholds, community-wide recipe unlocking and container capacities are in §4. Processing and sourcing rules beyond those stated: **Not specified in source**.

### Shaman, challenge and night watch
**Agreed/working thresholds (I.13–14):** No shaman at start; appears no earlier than day 11 if housing is built, fire mastered and the community has lived at camp for several days. Notices weather/illness signs, tries weather forecasting and helping the sick; early attempts are unreliable and learning slow. The player does not assign the shaman. Accepted working observation thresholds 5 / 12 / 20 mean initial insights / noticeably improved reliability / experienced level; exact effects require tuning. Meaning of “several days” and appearance mechanism: **Not specified in source**.

An early challenge occurs on days 20–22. Possibilities: forest—locally appropriate predator attack; jungle/tropical forest—local predator or climate; steppe—weather or resource shortage, predator only on an appropriate map; desert—heat and water provision; tundra—cold and blizzard. An attack has 1–4 predators. After a saber-toothed predator attack, inhabitants autonomously choose night watchers. **Provisional:** hunting tracks and a killed, partly uneaten animal are possible exploration clues. Original combat tables used 3–5 predators and require recalculation; their values are **Not specified in source**.

### Fatigue, stress, injuries and death
**Agreed (I.15):** Tired inhabitants independently return to camp; show fatigue through behavior/animation, not necessarily an icon; rest at night. **Provisional:** hard-shift rest reference about 8 hours plus up to 2 hours in unfavorable conditions; minor injury limits work for 1–2 days, severe injury for 3–7 days. Stress effects in §4 are proposed; cold, heat and lack of water increase stress, while shade, water, fire and suitable housing may decrease it. Accumulation rate: **Not specified in source**. Death, aging and defeat rules are in demographics and defeat sections.

### Defeat and relocation
**Agreed interpretation (I.16):** Six preventable deaths during the transition to sedentary life cause defeat. Preventable means warning was given in advance and a countermeasure was available. Record all deaths in inhabitant history; a natural death alone does not increase the counter. Classification algorithm and edge cases: **Not specified in source**.

**Provisional (I.16):** End the transition after 30 consecutive days with housing, mastered fire and continuing food and freshwater access; if conditions fail, pause rather than reset the count, also pause during relocation, and resume when restored. The wording “consecutive” conflicts with pause-without-reset (§5).

**Original specification (I.16):** Community may decide to leave a dangerous or resource-poor location, taking needed tools, weapons, clothing if available and a small food reserve. If the new site is explored, head there; otherwise player has 7 in-game days to find one; if none is found, remaining inhabitants die. Population, death history and counters do not reset. Trigger and exact relationship to founding a second settlement: **Not specified in source**. Clothing must remain period-appropriate.

### Interface and controls
**Agreed/directly specified (II.2, II.4):** Bottom bar left to right: Camp → Tools → Resources → Exploration → Hunting. Camp opens a vertical upward-expanding building list with icons; Tools lists knife, spear, axe, torch; Resources marks a free-form zone at most 64 × 64 cells; Exploration selects a destination; Hunting selects an explored animal range. Each menu item is clickable; missing resource or skill opens a requirements window. A selected shelter shows capacity and occupancy; occupancy is autonomous. Construction priority is visible only while starting or underway, hidden when complete.

Top seasonal module highlights season; its center shows sun/moon, time, month and year; region and hemisphere are determined from the mini-map. Notifications appear below, including completion of the second day. **Provisional:** upper-left active-task panel; exact top/task layouts unapproved. Esc opens pause menu and pauses; Esc again or Continue resumes. Journal and inhabitant history only in pause menu. Planned entries: continue, save/load, settings, controls, journal/history, main menu, exit; unimplemented options may be inactive. Manor Lords and Farthest Frontier are readability references only, not sources to copy. Calendar proposal: familiar month names and campaign year, local hemisphere-aligned season; absent scenario setting, start first day of local spring; 1 real second = 1 in-game minute, day = 24 real minutes; pause, ×2/×4; simplified seasonal sunrise/sunset. Start, speed and daylight calculation are unconfirmed (II.3); see conflict C5.

### Prototype testing
**Provisional (I.19):** Start with 20 simulations per scenario, then change one parameter at a time. Test food/gathering for populations 10 and 12 in different seasons; hunting; fishing; spoilage; heat stress; attacks; demographics; relocation. Desired observations and additional checks are specified in §7. Do not confuse these tests or parameter candidates with approved balance.

## 4. Requirements tables and source data

All IDs below are traceability identifiers introduced for this consolidation; they do not change source meaning. I = Part I; II = Part II. Page references in the source crosswalk (§8) locate the original tables. A single row may point to a detailed table immediately following it.

### 4.1 Requirements register

| ID | Requirement | Status | Source section | Dependency / implementation note |
|---|---|---|---|---|
| R01 | Stage scope, prehistoric direction, goals and early challenge are as in §3. | Agreed | I.1, I.14 | Final goal evaluation not specified. |
| R02 | Player selects goal/location; inhabitants autonomously choose tasks/workers; no manual profession assignment. | Agreed | I.2; II.1 | Skill, inclination, accessibility and activity considered; weights not specified. |
| R03 | Expose building zero/medium/high priority without worker assignment; retain work on rest and permit handoff. | Agreed | I.2 | Zero pauses building work. |
| R04 | Show task status, requirements, resources, obstacle and next step; notify depletion for 20 seconds with camera jump. | Agreed | I.2, I.7 | Notification expiry time is source value. |
| R05 | Use the five candidate task statuses and permit goal changes/cancellation. | Provisional | II.1 | Statuses and cancellation need approval. |
| R06 | Apply population, age, births and needs framework in §3. | Agreed | I.3 | 10–12 start, up to 2 children; 70 per settlement; children ≤ half. |
| R07 | Use pregnancy chance, capacity and child-task candidate tables below. | Provisional | I.3–4 | Requires playtesting; age alone does not trigger pre-30 death roll. |
| R08 | Resolve age-death formula, illness frequency, safe child tasks and exceptional child-share handling. | Open decision | I.3–4, I.20 | Candidate +5 percentage points per decade is unapproved. |
| R09 | Permit up to five settlements by splitting population, with autonomous party/supply assembly and preview. | Agreed | I.5 | No sea/ocean crossings. |
| R10 | Use separate settlement stocks/needs, inter-settlement transport and site water/shelter requirements. | Provisional | I.5 | Exact founding conditions and effect on original settlement open. |
| R11 | Permit suitable explored caves as sites/shelter; check hazards and safe smoke exit. | Agreed | I.5, I.11 | Numerical cave capacity and checks not specified. |
| R12 | Generate reproducible map, terrain, biomes and starting guarantees; ensure understandable detours. | Agreed | I.6 | Seed entry/regeneration; water and cave map-wide; local guarantee is at least one resource. |
| R13 | Select region/date-specific species; working region names are descriptive only. | Agreed | I.6 | Final profiles and species lists open; no universal saber-tooth. |
| R14 | Identify plant after three separate encounters; metals unavailable. | Agreed | I.7 | Repeat clicks on one object do not count as separate encounters. |
| R15 | Mark free-form gathering zones up to 64 × 64 cells; collect known accessible resources, end at accessible depletion. | Agreed | I.7; II.2–3 | Separate person-hour gathering rates below. |
| R16 | Use movement and scout-provision candidate values below. | Provisional | I.8 | 4 km/h flat base retained; terrain values and provision rules provisional. |
| R17 | Start with specified stocks; charge 2 food portions and 2 water units per person per day. | Agreed | I.9 | Food split morning/evening; stocks require delivery. |
| R18 | Use shelf lives, spoilage and environment/gathering modifiers below. | Provisional | I.9 | First-prototype omission is a competing proposal, II.5. |
| R19 | Restrict hunting orders to explored animal ranges; display estimate only after discovery. | Agreed | II.2, II.6 | Population shown as range, not exact count. |
| R20 | Apply candidate hunting, fishing and animal-recovery models below. | Provisional | I.10; II.6 | Species must fit local region/date; recovery thresholds unapproved. |
| R21 | Allow marine fishing without ocean crossings; seawater not potable. | Agreed | I.10 | Shoreline resources are not guaranteed. |
| R22 | Permit up to two housing levels; suitable protection is the goal, not Level 2 itself. | Agreed | I.11 | First shelter cannot require hunting/rare materials; capacity conflicts. |
| R23 | Select housing capacities, recipes, labor and protection. | Open decision | I.11; II.4 | Competing tables below; see C1–C2. |
| R24 | Master fire experimentally; enforce stated fuel references, safe fire behavior and construction unlock. | Agreed | I.12 | Exact length of night not specified. |
| R25 | Select tool, torch and campfire recipes. | Open decision | I.12; II.4 | Conflicting proposals; durability not specified. |
| R26 | Provide action/observation-based skill tree without manual training or points. | Agreed | II.5 | Candidate thresholds and shared recipe unlock need testing. |
| R27 | Use candidate storage capacities and skill learning model below. | Provisional | II.5 | Shell/hide/cord availability; spoilage effect open. |
| R28 | Introduce shaman under stated conditions; use 5/12/20 as working observation benchmarks. | Agreed | I.13 | Benchmarks accepted as working thresholds; exact effects require tuning. |
| R29 | Run biome-appropriate day 20–22 challenge; attacks have 1–4 predators; night watch follows saber-tooth attack. | Agreed | I.14 | Earlier combat tables for 3–5 require recalculation. |
| R30 | Show fatigue behavior and autonomous return/rest at night. | Agreed | I.15 | A fatigue icon is not necessarily required. |
| R30a | Use candidate injury durations and stress effects. | Provisional | I.15 | Stress accumulation rate is open. |
| R31 | Count six preventable deaths during transition as defeat; log all deaths. | Agreed | I.16 | Prevention requires prior warning and available countermeasure. |
| R32 | Define transition end and relocation counter behavior. | Open decision | I.16, I.20 | 30-day pause-without-reset model provisional and internally ambiguous. |
| R33 | Retain original relocation behavior including 7-day search and persistent history/counters. | Agreed | I.16 | Trigger/relationship to founding not specified; period boundary open. |
| R34 | Provide controls, seasonal module, pause menu and selectable requirements windows as described. | Agreed | II.2, II.4 | Top/task layout and calendar speed remain unapproved. |
| R35 | Use proposed calendar, icon/range display and prototype test approach. | Provisional | I.17, I.19; II.2–3, II.6 | Calendar start conflicts with I.6; visual set needs testing. |

### 4.2 Population and work-capacity data

**Provisional — I.3:** annual pregnancy check: ages 16–19 **8%**, 20–34 **15%**, 35–39 **8%**, otherwise **0%**. Use base chance with sufficient food/water, suitable housing and no acute crisis; halve it with mild illness or unstable food; do not check during hunger, water shortage, severe illness or relocation. Before pregnancy check 70-person limit and child share. If adult deaths make children exceed half, proposed response is to block new pregnancies until valid, without removing children or artificially changing population. Timing/handling of simultaneous pregnancies and births: **Not specified in source**.

| Period | Proposed work capacity / restriction | Status | Source |
|---|---|---|---|
| Pregnancy months 1–3 | 100%; normal tasks | Provisional | I.3 |
| Months 4–6 | 85%; heavy work slower | Provisional | I.3 |
| Months 7–9 | 65%; no heavy, dangerous or long-distance tasks | Provisional | I.3 |
| First 30 days after birth | Rest and recovery | Provisional | I.3 |
| Days 31–60 | 50%; safe tasks | Provisional | I.3 |
| Days 61–90 | 75% | Provisional | I.3 |
| After day 90 | Normal capacity absent illness/injury | Provisional | I.3 |

### 4.3 Movement, resources and food

| Route | Time multiplier | Approximate speed | Status | Source |
|---|---:|---:|---|---|
| Flat | ×1 | 4 km/h | Agreed base | I.8 |
| Forest or hills | ×1.25 | 3.2 km/h | Provisional | I.8 |
| Difficult | ×1.5 | About 2.7 km/h | Provisional | I.8 |
| Steep/hard to traverse | ×2 | 2 km/h | Provisional | I.8 |

**Provisional — scout provisions (I.8):** 2 food portions per travel day; round-trip requirement plus reserve of 2 portions. Return when supplies cover only the return with reserve and no food is available en route. Forecast return provisions.

| Population | Daily food | Early-challenge reserve: one day’s ration + 10 | Status | Source |
|---|---:|---:|---|---|
| 10 | 20 portions | 30 portions | Agreed | I.9 |
| 12 | 24 portions | 34 portions | Agreed | I.9 |

| Resource / rule | Rate | Status | Source |
|---|---|---|---|
| Berry bush or stone pile | 1 person-hour to gather; travel/delivery separate | Agreed | II.3 |
| Boughs or small group of branches | 2–4 units per person-hour | Provisional | II.3 |
| Logs | Each is a separate object; gathering speed not specified | Provisional / open rate | II.3 |
| Berries at suitable site | About 6 portions per adult per 8-hour day | Provisional | I.9 |

The bush’s yield and the relationship between the two berry rates are **Not specified in source**.

**Provisional shelf life — I.9:** after expiry, 10% of the remaining batch spoils each day; no loss before expiry. Severe heat halves shelf life.

| Product | Hot | Temperate | Cold |
|---|---:|---:|---:|
| Raw fish and meat | 1 day | 2 days | 5 days |
| Berries and fresh plant food | 2 days | 4 days | 8 days |

**Provisional seasonal gathering multipliers — I.9:**

| Biome | Spring | Summer | Autumn | Winter / other |
|---|---:|---:|---:|---|
| Birch forest | 0.8 | 1.2 | 1.1 | 0.4 winter |
| Coniferous forest | 0.8 | 1.0 | 0.9 | 0.5 winter |
| Steppe | 1.0 | 0.7 | 0.8 | 0.4 winter |
| Tundra | 0.3 | 1.0 short summer | 0.4 | 0.1 winter |
| Desert | — | — | — | Normal 0.3; after precipitation 0.8 |
| Jungle | — | — | — | Dry 0.8; wet 1.2 |
| Tropical forest | — | — | — | Dry 0.8; wet 1.2 |

Rain reduces gathering by 10%; severe storm or blizzard by 30% (provisional). Combining weather, season and other effects: **Not specified in source**.

### 4.4 Hunting and fishing

**Provisional hunting — I.10:** “Injury ≥1” and “Death ≥1” reproduce the source labels: probability of at least one injury or death, respectively; dependence between outcomes is **Not specified in source**.

| Animal | Group | Success | Injury ≥1 | Death ≥1 |
|---|---:|---:|---:|---:|
| Hare | 1–2 | 30% | 8% | 0% |
| Hare | 3–4 | 45% | 6% | 0% |
| Hare | 5–6 | 55% | 4% | 0% |
| Hare | 7+ | 65% | 3% | 0% |
| Deer | 1–2 | 25% | 20% | 2% |
| Deer | 3–4 | 40% | 15% | 1% |
| Deer | 5–6 | 55% | 10% | 1% |
| Deer | 7+ | 65% | 7% | 0% |
| Bison | 1–2 | 10% | 35% | 8% |
| Bison | 3–4 | 25% | 28% | 5% |
| Bison | 5–6 | 40% | 20% | 3% |
| Bison | 7+ | 55% | 14% | 2% |
| Mammoth | 1–2 | 3% | 55% | 20% |
| Mammoth | 3–4 | 10% | 45% | 15% |
| Mammoth | 5–6 | 20% | 35% | 10% |
| Mammoth | 7+ | 35% | 25% | 6% |

Proposed yield: hare **2**, deer **24**, bison **48**, mammoth **120 food portions**. Experience, weapons, weather and terrain may modify outcome; proposed combined probability shift cap ±20 percentage points. Which probabilities receive the shift and how it combines with age risk: **Not specified in source**.

**Provisional fishing — I.10:** one fish = 2 portions. River/lake: two-hour trip, explored site 20% hand catch or 35% with poles; unexplored terrain subtracts 5 percentage points. Calm explored site: 0.5% injury, 0.1% death; strong current or unknown depth: 4% injury, 1% death. Sea: four-hour trip; 40% catch in explored sheltered bay, 25% calm unexplored coast; one fish on success; blocked by storms, strong currents or dangerous cliffs. Sea frequency, catch and risk remain open.

**Provisional range balance — II.6:** Early hunting ignores decline; tracking later enables recognizing tracks and population estimation; later still inhabitants prefer a less depleted range if several are designated and may suspend hunting. Proposed stop threshold 25% of range capacity, but no fewer than two animals. Annual recovery adds 20% of the gap between current population and capacity, minimum one animal, only if any remain. An empty range does not recover alone; migration is proposed excluded from the first version. Rounding and exact developmental triggers: **Not specified in source**.

### 4.5 Housing, fire and tools

**Provisional biome housing — I.11:** about 6 places/module; 10–12 people usually need two modules. Times are source “h”; whether clock hours or person-hours is **Not specified in source**. Protection scale 0 weak, 1 partial, 2 sufficient for ordinary biome weather; specific level/biome ratings are **Not specified in source**.

| Biome | Level 1 | Level 2 |
|---|---|---|
| Birch forest | 4 poles, 4 hides; ~16 h | 6 poles, 6 hides, 4 bundles of branches; ~28 h |
| Coniferous forest | 4 poles, 8 bundles of boughs; ~16 h | 6 poles, 16 boughs, 2 hides; ~28 h |
| Steppe | 4 supports, 8 bundles of grass/reeds; ~14 h | 6 supports, 16 bundles of material, 2 hides or turf; ~26 h |
| Desert | 4 available supports, 6 plant mats or natural shade; ~12 h | 6 supports, 12 mats, stone/earth sun protection; ~24 h |
| Jungle | 4 supports, 8 large leaves; ~18 h | 6 supports, 16 leaves, 2 hides or bark; ~30 h |
| Tropical forest | 4 supports, 8 leaves or strips of bark; ~18 h | 6 supports, 14 leaves/bark, 2 hides; ~30 h |
| Tundra | 20 snow blocks or suitable cave; ~12 h | 40 snow blocks and 4 supports, or hides for bedding; ~30 h |

**Part II candidate camp-menu recipes — II.4:** all recipes below are proposals; its four-person shelter composition is called the *current provisional proposal*, not approved. Shelter capacity is separately stated as up to four.

| Item | Proposed recipe |
|---|---|
| Temporary shelter, 4 inhabitants | 4 logs, 6 units boughs, 4 bundles dry grass |
| Campfire | 4 stones, 2 branches, 1 bundle dry grass |
| Waterskin | 1 processed hide, 2 cord bundles |
| Shell container | 1 intact shell, 1 cord bundle |
| Temporary shaman dwelling | 8 logs, 10 units boughs, 2 processed hides, 4 cord bundles |

**Provisional tools — two source formulations (I.12; II.4):**

| Tool | Part I recipe and labor | Part II recipe; labor |
|---|---|---|
| Axe | 1 stone + 2 branches; 4 person-hours | 1 stone blank, 1 strong branch for handle, 2 cord bundles; labor not specified |
| Spear | 1 stone + 2 branches; 3 person-hours | 1 long branch, 1 stone point, 2 cord bundles; labor not specified |
| Knife | 1 stone; 2 person-hours | 1 sharp stone flake, 1 cord bundle; labor not specified |
| Torch | 1 branch + 1 bundle dry grass or fibers; ~2 hours burn | 1 stick, 2 bundles dry grass, 1 cord bundle; labor/burn time not specified |

**Agreed fire reference (I.12):** 5 branches for 5 hours, 8 for a night; duration of night and the relation to seasonal daylight are **Not specified in source**.

### 4.6 Skills, storage and stress

**Provisional skill candidates (II.5):** Observing Nature → gathering natural resources; working with branches and fibers; selecting stone; mastering fire; processing hides; gathering and storing food; orientation and tracking; building shelters. States: not learned → learning → mastered. Root: at least 3 separate encounters with at least 2 types of natural objects. Other skills: 3 suitable actions on at least 2 different in-game days. Repeated clicks on one object do not grant unlimited progress. Proposal: one inhabitant’s skill unlocks the recipe for the community while worker selection stays autonomous. Final tree/dependencies, thresholds and community unlock need confirmation.

| Container | Proposed capacity | Prerequisite / note | Status | Source |
|---|---:|---|---|---|
| Turtle shell | 8 food portions | Available shell required | Provisional | II.5 |
| Hide waterskin | 10 water units | Processed hide and cord from fibers or sinew | Provisional | II.5 |

**Provisional stress — I.15:**

| Stress | Proposed effect |
|---:|---|
| 3 points | Work speed −10% |
| 6 points | Work speed −25%; heavy work unavailable |
| 9 points | Life-threatening; improve conditions or relocate |

Whether thresholds replace or accumulate effects and the rate of stress accumulation: **Not specified in source**.

## 5. Conflicts and ambiguities requiring confirmation

These are source discrepancies or materially unresolved relationships, not decisions by this document.

- **C1 — Shelter capacity (I.11 vs II.4):** I proposes about 6 places per module; II specifies a basic shelter for up to 4. Confirm whether these are different shelter types or incompatible descriptions.
- **C2 — Shelter recipe (I.11 vs II.4):** I gives baseline 4 poles + 4 hides and biome-specific variants; II gives 4 logs + 6 bough units + 4 dry-grass bundles for a four-person temporary shelter. Confirm whether alternatives, different levels/types or replacement. First housing cannot require mandatory hunting or rare materials. I labels recipes provisional even though it states a baseline.
- **C3 — Tool and torch recipes (I.12 vs II.4):** Both supply different ingredients for axe, spear, knife and torch (§4.5); Part I gives tool labor and torch burn time, II does not. Confirm whether recipes are alternatives and whether I timings apply to II. Part II.4 says “Except for the shelter composition, recipes are provisional,” but II.4’s shelter is explicitly a “current provisional proposal” and II.7 calls it provisional. Do not infer final approval from the exception.
- **C4 — Spoilage scope (I.9, I.19 vs II.5):** I proposes shelf lives and tests spoilage; II proposes no spoilage in the first prototype. Confirm prototype scope and eventual storage effect; these may describe different milestones, but no chosen plan is specified.
- **C5 — Starting season (I.6 vs II.3):** I says player chooses climate and season or they are generated randomly; II proposes first day of local spring if no scenario setting. Confirm precedence and whether a player/random selection counts as a scenario setting.
- **C6 — Transition duration (I.16):** “30 consecutive days” is paired with pausing, not resetting, when conditions fail or during relocation. Confirm whether consecutive means elapsed calendar days or qualifying days accumulated across pauses, and the defeat-counter boundary. Both are source formulations; neither is selected here.
- **C7 — Attack sizing (I.14):** 1–4 predators is the current limit; old combat tables were calculated for 3–5 and need recalculation. Old numerical probabilities are not provided; do not reuse them as if compatible.
- **C8 — Gathering units (I.9 vs II.3):** About 6 berry portions per adult/8-hour day versus 1 person-hour per berry bush, excluding travel and delivery. Neither yield per bush nor inclusion of delivery in the daily baseline is specified. Their compatibility cannot be evaluated from source.
- **C9 — Housing labor and units (I.11):** Biome tables use “h” but do not state elapsed versus person-hours; “boughs,” “bundles of boughs” and Part II “units of boughs” are not explicitly equated. Do not convert.
- **C10 — Fertility and population caps (I.3):** Proposed pregnancy check applies limits before pregnancy, while child counts at birth; simultaneous pregnancies and post-conception deaths/births could affect the limits. No reservation or resolution rule is stated.
- **C11 — Shelter and stored water classification (II.4–5):** Waterskin and shell container appear in the Camp buildings list although II.5 calls them containers; no construction-versus-crafting distinction is specified. Turtle shell capacity and generic intact-shell recipe are not explicitly identified as the same object.
- **C12 — Daily checks (I.2, I.9):** The core loop describes daily-cycle-end checks while meals occur morning/evening and water is visited daily before carrying is learned. Exact check ordering is unspecified, not necessarily a contradiction.
- **C13 — Relocation and new settlements (I.5, I.16, I.19):** New settlements split population and show party/supplies; relocation moves a community and preserves counters, while its test mentions weakening the original settlement. The relationship between these flows and whether all preview rules apply to both is unspecified.
- **C14 — Hunting development and UI (II.2, II.6):** Early hunting may eliminate a range, but orders already require an explored range; tracking development later introduces population estimates. The precise progression from discovery to display/estimate and autonomous conservation is unspecified.
- **C15 — Defeat accounting (I.16):** The source requires both advance warning and an available countermeasure but does not define warning scope, availability, multiple simultaneous deaths, natural-versus-preventable overlap, or classification of deaths after the seven-day relocation search.
- **C16 — Time and calendar (I.6, II.3):** A 30-day month is stated, but year length, relationship of player-facing month names to fixed-length months, the initial year and seasonal daylight formula are not specified. The proposed time rate is not approved.
- **C17 — Child tasks and adult threshold (I.3–4):** Ages 6–11 can choose safe work; the detailed exclusions are a provisional list. Confirm the specific allowable set rather than treating each exclusion as final.
- **C18 — Shaman requirements (I.13 vs II.4):** Shaman appears after housing and fire; II proposes a temporary shaman dwelling. Whether this special dwelling is required for appearance, and whether the shaman is an existing inhabitant, are not specified.
- **C19 — Campfire and night (I.12; II.3):** 5 branches/5 hours and 8/night are both given; the proposed seasonal day/night model gives no night length or fuel-consumption rounding. Do not infer a fixed night duration.
- **C20 — Source coverage caveat (II.7):** The source says its correspondence summary refers to another PDF awaiting funding whose contents were not checked. That other document is not available in the supplied material; no claim is made about its contents.

## 6. Open decisions

Priority is **editorial assessment**, not a priority stated by the source. Whether each blocks a specific prototype depends on the prototype scope chosen.

### Blockers for the prototype — assessment
- Agree on the first prototype slice and compatible shelter capacity/recipe, tool/campfire recipes and whether spoilage is included (C1–C4); otherwise overlapping features have competing data.
- Choose calendar/start-season precedence and, if simulated, time rate, task/status and cancellation scope (C5, C16; II.1–3).
- Define minimum task eligibility/selection, route and inaccessible-resource behavior; exact weights and algorithms are not specified (I.2, I.7).
- Define how victory is evaluated and what counts as preventable, including warnings and available countermeasures; decide transition boundary if defeat is in scope (C6, C15).
- Choose resource unit meanings and housing labor interpretation where used (C8–C9), and clarify the storage/container implementation (C11).

### Needed before balance testing — assessment
- Confirm pregnancy age boundaries/probabilities, capacity changes, child-share edge cases and illness/age risks; finalize child safe-task list (C10, C17).
- Calibrate food, gathering, weather, spoilage, storage, scout provisions, fishing and hunting values; specify effect composition and unit conversions only after confirmation (I.8–10; II.3, II.5–6).
- Recalculate 1–4-predator combat for region-specific species; choose animal population thresholds, capacity, recovery and rounding (C7, C14).
- Set biome shelter recipes, labor and actual protection, stress accumulation/reduction, injury effects and shaman level effects (I.11, I.13, I.15).
- Confirm transition count and relocation behavior, including supply/group preview and seven-day search (C6, C13, C15).
- Select local ecological profiles and species lists for the maps tested, matching region and time (I.6).

### Can be deferred — assessment
- Final icon model, colors, map-scale readability and exact task/top-module layout, subject to retaining required feedback (I.17; II.2).
- Complete skill list, thresholds and community unlock if that system is outside the initial slice; storage effects and container capacities if similarly deferred (II.5).
- Detailed shaman dwelling/appearance relationship, additional settlement founding conditions and original-settlement effects if excluded from the initial slice (C13, C18).
- Save/load and other planned pause menu entries may be inactive when unimplemented (II.2). Future-stage mechanics remain out of scope.

## 7. Prototype test plan

**Provisional plan:** I.19 proposes 20 simulations per scenario, changing one parameter at a time. It is a source-proposed procedure, not a required success target. Use only confirmed rules and explicitly labeled candidate configurations; record which conflicting option each run uses. No numerical pass thresholds are added here.

| Test | Exercise and observe | Source |
|---|---|---|
| Autonomy and handoff | Set a goal/place; observe independent worker choice, zero priority pause, rest, retained progress and continuation or waiting. Check feedback and absence of manual assignments. | I.2, I.7; II.1 |
| Gathering and depletion | Mark free-form area; include reachable and individually inaccessible resources; confirm gathering, delivery, highlight removal, task end, 20-second notice and camera jump. | I.7; II.2–3 |
| Starting food and water | Run 10- and 12-person communities across seasons. Observe consumption, delivery, forecasts, accessible water, preventable hunger and whether start depends on one random roll. | I.9, I.19 |
| Knowledge and skills | Observe three distinct plant encounters versus repeat clicks; if candidate skills are included, exercise different object types/actions/days and display state without manual training. | I.7; II.5 |
| Travel and scout provisions | Exercise terrain routes, understandable detours, forecast and candidate return threshold; check found food is stocked only on delivery. | I.6, I.8 |
| Hunting | Compare prey danger and group sizes using locally valid species; observe risk and whether a larger group is unconditionally best. Check explored-range gate and estimate display. | I.10, I.19; II.6 |
| Fishing | Compare explored safe and dangerous/unknown locations under the candidate model; check advance danger readability and that a catch is not guaranteed. | I.10, I.19 |
| Spoilage | If included, examine shelf life and post-expiry losses and whether planning is useful without most food spoiling before consumption; if omitted, test gathering/storage/consumption separately. | I.9, I.19; II.5 |
| Heat/stress | Observe warning before critical conditions and whether available responses leave time to act; candidate stress effects and accumulation must be identified. | I.15, I.19 |
| Fire, shelter and cave | Test fire discovery/unlock, fuel, weather hazards, safe smoke exit, shelter capacity/occupancy and biome suitability under the selected candidate. | I.5, I.11–12; II.4 |
| Early challenge and watch | Exercise locally appropriate day 20–22 scenarios and 1–4-predator attacks with recalculated test data; inspect preparation and dependence on a single roll. Where applicable observe autonomous night watch after saber-tooth attack. | I.14, I.19 |
| Demographics | Observe births/aging and labor availability with limits and selected provisional pregnancy settings; inspect cap and child-share edge cases without assuming a resolution. | I.3, I.19 |
| Relocation and defeat | Inspect composition, provisions, original-settlement impact, 7-day search, history and counters; check prior warnings/available responses and transition-boundary interpretation. | I.16, I.19 |
| Interface and pause | Exercise menu order, clickable missing requirements, time/season display, notifications, Esc pause/resume and pause-only journal/history; evaluate readability without copying reference interfaces. | II.2, II.4 |

## 8. Change log and completeness check

### Consolidation and terminology
- **Meaning unchanged:** Grouped Part I’s core loop, task handoff, gathering and notification with Part II’s proposed task states; preserved player intent versus autonomous worker choice.
- **Meaning unchanged:** Gathered population, birth, age, child-task and pregnancy tables under one demographic section; explicitly retained candidate status and current age-risk interpretation.
- **Meaning unchanged:** Combined overlapping map, exploration, housing, fire, tools, skills, storage, UI and hunting topics while retaining Part I/II alternatives and source units. “I” and “II” are traceability shorthand; requirement IDs are new editorial identifiers only.
- **Rephrased for clarity, not a new rule:** “Transition to sedentary life” names the period of the six-death condition; its 30-day endpoint is still provisional and the consecutive/pause ambiguity remains unresolved. “Early challenge” distinguishes days 20–22 from the stage end.
- **Meaning not assumed unchanged where sources differ:** Conflicts C1–C20 explicitly identify competing recipes, capacities, prototype scope, timing or unresolved relationships. None has been adjudicated.
- **Editorial assessment, not source approval:** §6 priorities and §7 test organization. The source’s 20 simulations/scenario remain a provisional test procedure.

### Source coverage crosswalk

| PDF source | Representation here |
|---|---|
| Cover, p.1 | Scope, source/status key and control pillar |
| I.1–2, p.2–3 | §§1–3 scope, pillars, control, task feedback; R01–05 |
| I.3, p.3–4 | Demographics; §4.2; R06–08 |
| I.4, p.4 | Child task list in demographics; R07–08 |
| I.5, p.4 | Settlements/caves; R09–11 |
| I.6, p.5 | Map/biomes/resources; R12–13 |
| I.7, p.5 | Exploration/task handoff/depletion; R14–15 |
| I.8, p.6 | Movement/provisions table and rules, §4.3; R16 |
| I.9, p.6–7 | Stocks, ration, spoilage and seasonal tables, §4.3; R17–18 |
| I.10, p.7–8 | Full hunting and fishing data, §4.4; R19–21 |
| I.11, p.8 | Full biome housing table, §4.5; R22–23 |
| I.12, p.8 | Fire and all tool/torch data, §4.5; R24–25 |
| I.13–14, p.8–9 | Shaman thresholds and challenge-by-biome list; R28–29 |
| I.15, p.9 | Fatigue/injury and stress table, §4.6; R30 |
| I.16, p.9–10 | Defeat/relocation and transition ambiguity; R31–33 |
| I.17, p.10 | Map/icon knowledge-state representations; R35 |
| I.18, p.10 | Ordered mechanics consolidated into §§2–3; all 15 steps represented in relevant topic sections |
| I.19, p.10–11 | All eight source test categories, §7; proposed 20-simulation method |
| I.20, p.11 | Open decisions, §6, and detailed conflict/status notes |
| II.1, p.12 | Principles, proposed task states and cancellation; R02, R05 |
| II.2, p.12–13 | Bottom/top bars, controls, pause menu and references; R34–35 |
| II.3, p.13 | Calendar, gathering zone and all resource rates, §§3–4.3; R15, R35 |
| II.4, p.13–14 | All building and tool recipes, shelter UI, §4.5; R23–25, R34 |
| II.5, p.14 | Skill set and thresholds, both container capacities and spoilage option, §4.6; R26–27 |
| II.6, p.14–15 | Range display and full proposed animal balance, §4.4; R19–20 |
| II.7, p.15 | Confirmation list mapped to §6; unchecked external PDF noted in C20 |

**Completeness statement:** All source sections and substantial tables are represented above. The decorative page footer, source sketch’s sample date/time and page whitespace are omitted as non-mechanical presentation; the seasonal module’s information and layout remain represented. No unprovided contents of the separately mentioned PDF are assumed.

## Краткое резюме на русском

«Лагерь» — длительный этап доисторической стратегии: игрок задаёт цель и место, а жители сами выбирают доступные задачи и исполнителей. Стартуют 10–12 человек; важны еда, вода, огонь, подходящее жильё и преодоление раннего испытания на 20–22-й день. В документе отдельно отмечены согласованные правила, предварительные модели и открытые решения; противоречия по вместимости и рецептам жилья, инструментам, порче еды и календарю не разрешаются без подтверждения. Все существенные таблицы исходного PDF включены в спецификацию.
