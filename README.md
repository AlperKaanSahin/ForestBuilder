# Forest Builder

Forest Builder is a 3D mobile incremental game currently being developed with Unity and C#.

Players harvest resources, collect and sell them, upgrade their abilities, and unlock new opportunities as they progress through an expanding world.

The project focuses on building a complete gameplay experience with resource gathering, procedural world generation, progression systems, and eventually automation and production mechanics.

This is an active personal project that I intend to release on mobile platforms. It also serves as an opportunity to improve my Unity, C#, software architecture, and game development skills by building a complete game rather than isolated prototypes.

## Gameplay

The core gameplay loop is:

**Harvest → Collect → Sell → Upgrade → Progress**

The current game supports:

- Harvesting trees, rocks, and mineral deposits
- Collecting six resource types: Wood, Stone, Copper, Iron, Gold, and Crystal
- Resource-specific pickup models with randomized visual variations
- Carrying multiple resource types with limited inventory capacity
- Visualizing collected resources as a stack on the player's back
- Selling collected resources for coins
- Unlocking resources through progression
- Upgrading Carry Capacity, Harvest Power, and Movement Speed

Each upgrade has configurable costs, level limits, and progression indicators.

## Resources and Procedural Visuals

The resource system uses a shared architecture to support different resource types without requiring separate implementations of every gameplay mechanic.

The current resources are:

- **Wood** — harvested from trees
- **Stone** — collected from rocks
- **Copper** — obtained from copper deposits
- **Iron** — obtained from iron deposits
- **Gold** — obtained from gold deposits
- **Crystal** — obtained from crystal deposits

Resources use ScriptableObject definitions for their configuration, including resource values and carrying visuals.

### Procedural Mesh Generation

Resource visuals are generated using custom C# mesh builders.

The current implementation includes:

- Procedural mesh generation for resource nodes and pickups
- Five baked pickup mesh variants per resource type
- 30 baked pickup mesh variants across six resources
- Randomized visual selection for resource pieces
- Resource-specific materials and low-poly geometry
- Editor tools for baking generated meshes into reusable Unity assets

Baking meshes allows the game to use reusable assets instead of generating every visual at runtime.

### Carry Visuals

Collected resources are displayed on the player's back using a stacking system.

Each resource can define its own carry prefab, rotation, and position offset. This allows different shapes, such as logs, rocks, and crystals, to be positioned independently while using the same stacking logic.

Ground pickups and carried resources use separate visual prefabs, allowing their appearances and orientations to differ without changing the underlying resource data.

## World Generation

Forest Builder uses a procedural region generation system instead of relying entirely on manually placed resources.

The world is divided into hexagonal regions. Each region contains reserved gameplay spaces and procedurally placed resource clusters.

The generator searches for valid cluster positions while respecting region boundaries and avoiding overlaps with reserved areas and other clusters.

### Biome System

The world generation system has been expanded to support multiple biome configurations.

The current biome assets include:

- Forest
- Rocky
- Desert
- Crystal Caverns

Biome definitions allow regions to use different terrain materials and resource cluster configurations.

The current world generation features include:

- Hexagonal region boundaries
- Biome-specific ground materials
- Configurable resource cluster types and counts
- Procedural resource placement
- Reserved gameplay areas
- Cluster overlap prevention
- Region generation settings
- Support for multiple resource types within the world

The system is designed to be extended with additional environments, resources, and region progression mechanics.

## Architecture

As the project grows, I am working to keep gameplay systems modular and maintainable.

The goal is to introduce abstractions where they provide practical benefits, while avoiding unnecessary complexity.

Some of the current systems include:

### Resources

- `ResourceDefinition` — ScriptableObject containing resource configuration, values, and carry visual settings
- `ResourceNode` — shared behaviour for harvestable resource nodes
- `ResourceDropper` — spawns resource pieces when a node is depleted
- `ResourcePiece` — represents collectible resource drops
- `MineralSpawner` — handles mineral resource spawning
- `ResourceUnlockSystem` — controls progression-based resource access

### Visuals

- `ResourcePieceVisualDefinition` — stores visual variants for resource pickups
- `RandomPieceVisualSelector` — selects randomized resource visuals
- `ResourcePieceMeshFactory` — provides procedural pickup mesh generation
- `CarryStackVisual` — manages the visual stack of collected resources
- Custom mesh builders — generate low-poly geometry for different resource shapes
- Editor mesh bakers — save generated meshes as reusable assets

### World Generation

- `BiomeDefinition` — defines biome-specific generation configuration
- `ResourceCluster` — represents a resource area inside a region
- `RegionGenerator` — coordinates procedural region generation
- `RegionCandidateGenerator` — generates candidate positions for region content
- `RegionFactory` — creates region instances
- `HexGround` — handles hexagonal ground representation

### Player and Progression

- `PlayerInventory` — manages collected resources and carrying capacity
- `RepeatableUpgrade` — base implementation for multi-level upgrades
- Player movement and mobile joystick controls
- Resource selling and coin economy
- Developer tools for testing resource unlocks and gameplay systems

The architecture continues to evolve as new gameplay requirements are introduced. One of the main goals of this project is learning how to apply maintainable software design principles in an actual game development workflow.

## Tech Stack

- Unity 6
- C#
- Universal Render Pipeline (URP)
- ScriptableObjects
- Procedural Mesh Generation
- Unity Physics
- TextMesh Pro
- Git
- GitHub
- Visual Studio

### Target Platforms

- Android
- iOS

Development and testing currently focus on Android. iOS support is planned using the same Unity project.

## Development Status

Forest Builder is under active development and is not yet a finished game.

### Implemented

- Player movement and mobile controls
- Resource harvesting and collection
- Six resource types
- Resource drops and randomized pickup visuals
- Procedural mesh generation and editor mesh baking
- Resource-specific carrying visuals
- Inventory and carrying capacity
- Resource selling and coin economy
- Resource unlocking
- Hexagonal procedural regions
- Multiple biome configurations
- Resource cluster placement
- Player upgrade progression
- Developer tools for gameplay testing

### Planned

- Region expansion and progression
- Additional resource types and environments
- Workers and automation
- Production and crafting systems
- Visual changes for selected upgrade levels
- Improved UI and gameplay feedback
- Sound and visual effects
- Mobile performance profiling and optimization
- Android release preparation
- iOS testing and support

The development roadmap may change as the gameplay is tested and new requirements emerge.

## Seeded runs

- The main menu displays a run seed. Players can replace it to replay a known run or clear it to generate a new seed. Starting `SampleScene` directly in the Editor uses seed `12345`.
- Generate each offer from the run seed, destination hex coordinates, and that hex's reroll index. Generate each candidate's layout from its own derived seed. Unchosen candidates are generated on demand.
- The same seed and generation version must reproduce card order, cluster and resource node types, exact positions, health, and drop counts. Keep those calculations independent of global random state and the live physics scene.
- The current run ends at 10 regions including the starter and 500 coins held. Active time is the only score for now. Best times are stored locally per seed, generation version, scoring version and victory requirements.
- Scoring is provisional and should be revisited after playtesting. Increment the score rules version when changes affect record comparability.

## Local run save

- Continue restores the seed, elapsed active time, coins, inventory, upgrades, resource unlocks, unlocked hexes and the player's position. Each purchased hex is regenerated from its original offer and selected card. The remaining rerolls and the current offer index for each rerolled frontier are restored.
- Damaged nodes retain their remaining health. Depleted nodes stay removed, and uncollected resource pieces return with their original quantity, visual variant, pose and physics state.
- The results screen displays the run seed and can copy it to the clipboard.
- The game writes a single versioned save during play and on application pause, focus loss and exit. Pending sales are settled once on resume. A completed run leaves its seed record and clears Continue.
- In the Unity Editor, run **Forest Builder > Verify Local Save** outside Play Mode. The check uses a temporary slot separate from the player's save.

## Resource unlocks

New runs start with wood only. Buy other harvesting permissions individually in the upgrade menu. Continue keeps the unlocks stored in the run, including resources granted by earlier versions.

## Biome design

The [20-biome plan](Docs/Biomes.md) covers proposed resources, visible equipment and permanent biome unlocks.

## Visual backlog

- Soften abrupt terrain changes between unlocked neighboring hexes. Prototype a narrow, irregular blend of the two ground materials along shared edges. Check the Desert, Forest and Snowfield junction from the gameplay camera and profile on mobile. Keep hex geometry, seeded resource placement, fences and fog at locked edges unchanged.

## Screenshots

Gameplay screenshots and videos will be added as the visual side of the project develops further.
