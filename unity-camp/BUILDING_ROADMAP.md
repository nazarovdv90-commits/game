# Building and social development — research and implementation status

## Agreed user decisions

- Setting: Europe, with a specific European cultural and geographic trajectory to be selected before later-era assets are made.
- Minimum 15 elapsed real-world days from the beginning of a playthrough before access to the modern era, including time outside the game. Gameplay achievements are also required; additional duration depends on the player.
- Keep older buildings; the player chooses where to build or upgrade, while inhabitants autonomously choose and carry out work.
- Full requested endpoint: development from early prehistoric shelters to modern society, with high-quality photorealistic models and materials.

## Historical context (not game thresholds)

- Archaeological findings show substantial regional variation. A British Mesolithic example, Star Carr, has a timber post structure dated to roughly 9335–9275 BCE. Its roof and walls are uncertain: hides, thatch, turf or bark are possibilities, not confirmed materials. [Source](https://en.wikipedia.org/wiki/Star_Carr).
- The introduction of agriculture and the Neolithic did not happen everywhere at once. See [Britannica: Early development of agriculture](https://www.britannica.com/topic/agriculture/Early-development).
- The Iron Age began at different times in different regions, so a single European transition date would be misleading. [Britannica: Iron Age](https://www.britannica.com/event/Iron-Age).
- The Industrial Revolution began in Britain in the 18th century and spread later. [Britannica: Industrial Revolution](https://www.britannica.com/event/Industrial-Revolution).

The prototype shelters are illustrative, not a verified reconstruction of Star Carr or a particular culture. No Levantine site is represented as European.

## Implemented now

Two early-camp shelter types, material consumption, placement validation, autonomous adult builders, seasonal roof snow, and a versioned local save slot with world state and start timestamp (not yet editor-tested). Generated materials and procedural geometry are stylized, **not photorealistic**. Building costs, work durations and placement margins are provisional game values. Structures currently have no housing, storage or production effect; the second option is an alternate shelter, not functioning storage.

## Not implemented / open decisions

- Integration-test save/load of the world and implement migrations when the generator or schema changes. The current local save has not been tested in Unity.
- Trusted elapsed-time tracking: local clocks can be manipulated; a guaranteed minimum needs a trusted time source, including explicit offline/error handling. There is currently no guarantee or era unlock.
- A concrete regional trajectory within Europe, detailed source-backed chronological ranges, cultural changes, and transitions through the modern day.
- Actual research, social-development conditions, resources, building upgrade UI and construction chains for later stages; none have been invented as approved rules.
- Photorealistic 3D assets, an appropriate pipeline, high-quality lighting, tests, and performance validation in the target Unity editor.
- Habitation, navigation, construction collision, cancellation/refunds and a building-specific inspect/upgrade panel.
