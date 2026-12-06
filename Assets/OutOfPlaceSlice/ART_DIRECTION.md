# Out of Place — visual direction

## Direction

Surreal storybook architecture that feels quiet, weathered, and slightly impossible. The player moves through two large interiors built around a central drowned void. Turning a room should read as a physical memory: a wall becomes a shelf walk, pale memory lights mark the route, and a fixed doorway stays visible across the gap until the room is aligned.

## Rooms

- **The Drowned Index:** a warm, abandoned archive. Wet paper, worn jade stone, dark reflecting water, and aged brass. The memory lights are amber.
- **The Unremembered Conservatory:** a cool glasshouse reclaimed by roots. Moss, muted green light, weathered timber, and still water. Its memory lights are mint green.

## Palette

Deep jade `#304C47`, worn floor `#42574F`, aged timber `#574733`, old paper `#C2B89C`, brass `#9C7038`, drowned water `#1F4042`, archive memory `#D1A357`, conservatory memory `#75E0B0`.

## Lighting and composition

Keep the roof broken open so daylight and the room’s tall scale remain visible. Use a soft warm key light, cool ambient fill, restrained fog, and small pools of colored light at story objects. The still pools are level with the galleries and act as safe crossings; the turned wall remains the visual route to each memory. Three small memory slabs are inset into that wall, become floor markers when it turns, and dim as each memory is collected. Keep the HUD to a quiet room label, memory count, and one short prompt.

The player already uses the Starter Assets humanoid `Armature.fbx` with a Humanoid Avatar and the `StarterAssetsThirdPerson` Animator Controller. Keep that working rig in place unless replacing it with another compatible humanoid model.

## Asset sourcing / import notes

The levels currently use generated geometry and palette materials. Public CC0 downloads were located, but downloading from the current machine failed; no external pack has been imported yet. The handoff folder is `Assets/ExternalAssets/` (see its README). Extract the downloads before placing them there.

Recommended first art pack: [Quiet Grove: Low-Poly Nature Kit (CC0)](https://polyhangar.itch.io/quiet-grove-low-poly-nature-kit-cc0) for small amounts of foliage that can break up the Conservatory silhouettes without changing puzzle readability. [Quaternius Ultimate Modular Ruins](https://quaternius.com/packs/ultimatemodularruins.html) is another option for architectural pieces. [Qvantor Whooshes, Transitions & Wind](https://qvantor.itch.io/whooshes-transitions-wind) is a CC0 sound pack with turn and room-transition effects.

Import static models, textures, and audio only; do not import third-party scripts or replace the existing rotation systems.
