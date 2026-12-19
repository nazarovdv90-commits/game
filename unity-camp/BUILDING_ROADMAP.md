# Building and social development — research and implementation status

## Agreed user decisions

- Setting: Europe, with a provisional British historical trajectory for the current prototype, not an approved precise cultural reconstruction.
- Minimum 15 elapsed real-world days from the beginning of a playthrough before access to the modern era, including time outside the game. Gameplay achievements are also required; additional duration depends on the player.
- Keep older buildings; the player chooses where to build or upgrade, while inhabitants autonomously choose and carry out work.
- Full requested endpoint: development from early prehistoric shelters to modern society, with high-quality photorealistic models and materials.

## Historical context (not game thresholds)

- Archaeological findings show substantial regional variation. A British Mesolithic example, Star Carr, has a timber post structure dated to roughly 9335–9275 BCE. Its roof and walls are uncertain: hides, thatch, turf or bark are possibilities, not confirmed materials. [Source](https://en.wikipedia.org/wiki/Star_Carr).
- British early Neolithic buildings include rare rectangular examples; Bronze Age roundhouses became common. See [English Heritage: Prehistory architecture](https://www.english-heritage.org.uk/learn/story-of-england/prehistory/architecture/) and [BBC timeline](https://www.bbc.co.uk/history/british/timeline/neolithic_timeline_noflash.shtml).
- Bronze working in Britain is evidenced around 2200 BCE ([English Heritage](https://www.english-heritage.org.uk/learn/story-of-england/prehistory/introduction/)); Iron Age chronologies vary across regions ([Britannica](https://www.britannica.com/event/Iron-Age)).
- The Industrial Revolution began in Britain in the 18th century and spread later. [Britannica: Industrial Revolution](https://www.britannica.com/event/Industrial-Revolution).

The prototype shelters are illustrative, not a verified reconstruction of Star Carr or a particular culture. No Levantine site is represented as European.

## Implemented now

Seven labeled prototype stages, two early-camp shelter types, simplified placeholder buildings for later stages, player-directed upgrades, material consumption, placement validation, autonomous adult builders, seasonal roof snow, and a versioned local save slot with world state and start timestamp (not yet editor-tested). Generated materials and procedural geometry are stylized, **not photorealistic**. Building costs, work durations and placement margins are provisional game values. Structures currently have no housing, storage or production effect; later-stage building variants share geometry.

## Not implemented / open decisions

- Integration-test save/load of the world and implement migrations when the generator or schema changes. The current local save has not been tested in Unity.
- Trusted elapsed-time tracking: local clocks can be manipulated; a guaranteed minimum needs a trusted time source, including explicit offline/error handling. The current modern-era unlock checks the local device clock and cannot guarantee the minimum if that clock is changed.
- Detailed source-backed reconstruction of a consistent British regional trajectory through the modern day; current stage dates and shapes are broad illustrations.
- Full research and production chains and meaningful social-development simulation; current transitions use provisional counts and resource costs, not approved historical rules.
- Photorealistic 3D assets, an appropriate pipeline, high-quality lighting, tests, and performance validation in the target Unity editor.
- Habitation, navigation, construction collision, cancellation/refunds and a building-specific inspect/upgrade panel.
