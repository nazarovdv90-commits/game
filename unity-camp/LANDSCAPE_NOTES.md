# Landscape and water, version T

## References and scope
The landscape is an invented 2.048 km × 2.048 km game map, not an imported real-world heightmap or a geographic reconstruction. The higher ridges and broad U-shaped trough are **inspired by**, not copied from, the Lake District: the British Geological Survey describes Wasdale, Eskdale and Great Langdale as glacial valleys and notes the contrast between rugged fells and lower ground around Windermere: https://webapps.bgs.ac.uk/Memoirs/docs/B01517.html. The elongated large lake is loosely inspired by the contrast between lochs and uplands at Loch Lomond: https://ecn.ac.uk/sites/site/lakes/loch-lomond. The map is much too small to reproduce Loch Lomond, a sea, or a full mountain region at real scale; the larger waterbody is a lake, not a sea. Positions and dimensions remain procedural and provisional.

The flow texture is a water normal map already used in the open-source fishing3d project, not a photograph or scan of an actual river: https://github.com/lisa-1002/fishing3d/blob/main/textures/waternormals.jpg. Its author 刘子峻 provides it as CC0; upstream credits and SHA-256: https://github.com/lisa-1002/fishing3d/blob/main/CREDITS.md. It is used in a simple two-layer scrolling normal shader. No real river imagery or real-world elevation data has yet been imported. Water reflections/refraction, shoreline foam and hydrological connectivity are not simulated realistically.

Seasonal ground snow blends in 40 steps and reaches zero at the **start of spring day 10**, including the mountain tops; it is visual only. The water shader uses the built-in render pipeline and needs to be checked in Unity. The river solver is still a simplified independent 1D flow approximation; lakes and streams do not exchange water. Actual lake placement, height transitions, snow appearance and performance have not been visually tested in Unity.

## Saves
The terrain generator changed. Previous saves are rejected before modifying them rather than silently placing saved objects on a different terrain. Starting a new game overwrites the normal save slot (the existing save mechanism creates a backup when replacing a save). Back up the old save first if it is important; it cannot be loaded with this generator.

Version V adds four small tributary channels; their procedural confluences and appearance have not been verified in Unity. The generator version is now 3, so saves from version T or earlier are rejected before loading and must be backed up separately before starting a new game.
