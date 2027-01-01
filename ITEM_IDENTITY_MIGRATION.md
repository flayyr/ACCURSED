# Item identity and pickup migration

## What changed

- `ItemPickupSO` is the item definition used by inventory, equipment and pickup UI. It retains the item's name, description, sprite, category and other item properties. The old `Inventory_ItemSO` asset type and its unused UI path were removed. The only asset of that type, `TestItem`, had no serialized references; it was converted in place, retaining its asset GUID, name, description, sprite, category and maximum stack size.
- An item ID identifies the definition; it is not the ID of an individual world pickup. Existing nonempty item IDs were retained. Crab Eggs received `crab-eggs`; the converted test item received `test-item`.
- `WorldItemPickup` now has its own quantity and world pickup ID. The shared prefab has no world ID. When a scene is saved, missing IDs and duplicate IDs within that scene are assigned new IDs, which are serialized as scene overrides. Existing unique IDs are preserved. Save the scene before testing newly placed pickups.
- At runtime, a pickup must register a nonempty ID with `ItemManager` before it can be collected. A second loaded pickup with the same ID is rejected rather than collecting the wrong object. Inventory and the normal pickup notification receive the placed pickup's actual quantity; recoverable drops also show their actual quantity.
- The special pickup UI instance is stored by its controller rather than on the shared item definition. List-based debug notifications group by item ID, count each list entry once, and no longer create temporary item definitions.
- The item inspector warns about missing or duplicated item IDs, missing names or sprites, invalid stack sizes and invalid skill abilities. The **Generate New Item ID** button creates a new ID; it confirms before changing an existing one. **Tools > Items > Validate Item Definitions** reports the same issues across item assets.
- Build validation rejects missing or duplicate world pickup IDs across processed build scenes and duplicate IDs on different item definitions referenced by those pickups. Incomplete item definitions and invalid quantities produce warnings so existing placeholders do not prevent a build. Runtime collection still rejects missing item IDs and invalid quantities.

The inventory and tooltip scripts are shared with other UI prefabs. `UITemplate_New` uses the shared inventory prefab, so it receives these changes without changing its layout or prefab overrides. Other users of those scripts receive the same behavior. No new-item creation tool was added.

## Adding an item

1. Duplicate an existing `ItemPickupSO` or `SkillItemSO`. Edit its name, description, sprite, category and other properties.
2. Select the new asset and use **Generate New Item ID**. Resolve the inspector warnings, including any skill ability/category mismatch. Do not change an established item ID casually: inventory and equipment use it to identify the item.
3. Place `WorldItemPickup` in the scene, assign the definition and set the quantity on that instance. Save the scene to generate its world ID. Each placed copy can use the same definition but needs its own world ID. Do not manually reuse an existing world ID.
4. Run **Tools > Items > Validate Item Definitions** when checking the project. Build validation also checks world IDs across build scenes. The automatic save-time duplicate repair only checks the scene being saved, so a duplicate copied between different scenes is caught by build validation rather than automatically repaired.

## Migration record and limits

Before removing the old definition quantity, the Unity editor migrated 46 placed pickups in six scenes under `Assets/Scenes`. Each pickup received its former definition quantity, including the five-item Veil Fragment pickups. Missing or conflicting world IDs were assigned distinct IDs; one of the two Vita pickups previously called `P11P` retained that ID and the other received a new one. An existing collected record for `P11P` therefore applies only to the pickup retaining it. Backups under `Assets/_Recovery` were not migrated; their pickups need their quantities checked before those scenes are reused.

The shared prefab has no world ID, so a `WorldItemPickup` instantiated at runtime cannot be collected without a separate stable-ID assignment mechanism. The existing recoverable-drop component uses its own path.

Some existing placeholder definitions are incomplete, including the blank default item used by `vita_fountain_special_eulogy`. They are reported by validation and still cannot be collected until an item ID is provided. They were not given invented display data.

Unity edit-mode tests cover ID repair and stability, migrated Vita scene IDs and a five-item fragment pickup, per-pickup quantities, duplicate registration and definitions, invalid skill validation, legacy asset data, list notification grouping and the new UI prefab's inventory components. All eight focused tests passed. A full player build and interactive gameplay/visual verification were not performed. Unity also reported pre-existing missing prefab references while scanning other scenes.
