# UITemplate UI coordination record

## Requested behavior

- Apply step two of the UI optimization plan to `UITemplate_New`, without
  modifying scenes.
- Use the most recently opened screen for Back, returning to its parent.
- Preserve the existing dialogue dismissal behavior.
- Gate shared-script behavior so the new coordination applies only when
  `UITemplate_New` is in use.
- Use the remappable Menu action for Back and Interact for Confirm, while
  retaining mouse and controller UI controls.
- Extend the existing `UITemplateSwapTool` workflow.

## Investigation

1. Inspected the new prefab, the existing swap tool and `UISceneSetup`.
2. Traced the escape, inventory, status, aspect, travel, tutorial, settings,
   prompt and dialogue controllers.
3. Found independent Back handling in multiple controllers and separate
   navigation and pointer-raycast paths in the UI navigators.
4. Found direct player-control writes in menu and dialogue code, as well as
   independent writes in gameplay systems. Settings directly changes time
   scale and player components; tutorials use `GamePauseController`.
5. Confirmed settings and dialogue scripts are not components directly on
   `UITemplate_New`, so gating changes to the prefab alone is insufficient to
   coordinate their behavior.
6. Ran `dotnet restore Assembly-CSharp.csproj --ignore-failed-sources -v:q`
   and `dotnet build Assembly-CSharp.csproj --no-restore -v:q`. The baseline
   build succeeded with warnings.

## Implementation

The coordination flag is enabled on
[`UITemplate_New.prefab`](Assets/Prefabs/UI/UITemplate_New.prefab). Shared
scripts use the coordinated path only while an enabled coordinator exists;
the old template keeps its legacy paths. The implementation uses the same
settings and dialogue workflows rather than replacing them.

1. `GlobalUIController` keeps a stack of screen owners. The most recent owner
   receives Back, and underlying screens' `CanvasGroup` input is blocked.
   Nested top screens can still receive input. Opening and Back on the same
   frame cannot immediately close a newly opened screen.
2. Screen owners independently request a player-control block and/or a pause.
   The last pause owner restores the previous time scale, accounting for
   `GamePauseController` requests made while UI is open. Player control
   requested by gameplay is kept separately from temporary UI blocking, so
   closing a screen does not override a gameplay request to keep control off.
3. Menu uses the saved Menu binding for Back; Interact is used for
   confirmation and dialogue advancement. Existing keyboard submit and
   controller submit/cancel controls remain available. A controller button
   remapped to the opposite action does not simultaneously execute its
   default action. Prompt text displays the current keyboard binding.
4. Escape, inventory, status, equipment selection, aspect, travel, tutorials,
   settings, dialogue and pickup confirmations enter and leave the stack.
   Settings retains its nested rebinding, slider and confirmation handling;
   dialogue and pickup confirmation keep their existing non-Back dismissal.
   Inventory/status can return to the escape menu when opened from it.
5. Navigators share coordinated keyboard/controller input, and pointer hover
   selects the same navigation entries. Dialogue choices use their existing
   button callbacks. Inventory outside-click handling remains a raycast, but
   no longer acts when another coordinated screen has focus.
6. World prompts, NPCs and room transitions use the coordinated player
   Interact event when enabled. Pickup confirmation ignores the opening
   input frame and cannot accidentally activate a world prompt behind it.
7. `UITemplateSwapTool` validates the new prefab's coordination flag, swaps
   old instances, and enables the flag on already-swapped instances if it was
   overridden off. It only changes an open scene when explicitly run, marks
   it dirty and leaves saving to the user; it was not run for this work.

## Changed scripts

The following paths are relative to the project root. New files are marked.

### Coordination, input and player control

- [`GlobalUIController.cs`](Assets/Scripts/UI/GlobalUIController.cs): screen
  stack, focus, Back/Interact dispatch, pause and control ownership.
- [`PlayerData.cs`](Assets/Scripts/CombatSystem/PlayerData.cs): preserves
  requested control separately from a UI block.
- [`PlayerControllerNew.cs`](Assets/Scripts/CombatSystem/PlayerControllerNew.cs):
  dispatches coordinated Interact through the existing player event.
- [`DisableWhenInMenus.cs`](Assets/Scripts/PLAYER_Movment/DisableWhenInMenus.cs):
  saves the requested control state rather than a temporary UI block.
- [`GamePauseController.cs`](Assets/Scripts/UI/GamePauseController.cs):
  reports a coordinator-owned pause and routes pause/resume requests through it.
- [`SettingsKeybindManager.cs`](Assets/Scripts/Menus/Settings/Keybinding/SettingsKeybindManager.cs):
  exposes saved runtime keyboard bindings and their display labels.

### Menus and navigation

- [`EscMenuController.cs`](Assets/Scripts/UI/UI_EscMenu/EscMenuController.cs):
  registers the escape screen and releases it on close.
- [`InventoryController.cs`](Assets/Scripts/UI/UI_Inventory/InventoryController.cs):
  registers inventory and restores its parent when appropriate.
- [`Inventory_ItemSlot.cs`](Assets/Scripts/UI/UI_Inventory/Inventory_ItemSlot.cs):
  uses coordinated slot input and focus.
- [`RightClickOptions.cs`](Assets/Scripts/UI/UI_Inventory/RightClickOptions.cs):
  gates outside clicks by focused screen.
- [`StatusPanelController.cs`](Assets/Scripts/UI/UI_Status/StatusPanelController.cs):
  coordinates status focus and escape-menu return.
- [`StatusEquipmentSelection.cs`](Assets/Scripts/UI/UI_Status/StatusEquipmentSelection.cs):
  routes coordinated equipment selection through the existing slot event.
- [`AspectController.cs`](Assets/Scripts/UI/UI_Aspect/AspectController.cs)
  and [`TravelMenuController.cs`](Assets/Scripts/UI/UI_Aspect/Travel/TravelMenuController.cs):
  register screens without replacing their transitions.
- [`TutorialController.cs`](Assets/Scripts/UI/UI_Tutorial/TutorialController.cs):
  owns focus, pause and control until closed.
- [`EscMenuNavigation.cs`](Assets/Scripts/UI/UI_Navigations/EscMenuNavigation.cs),
  [`UIInventoryNavigator.cs`](Assets/Scripts/UI/UI_Navigations/UIInventoryNavigator.cs)
  and [`UINavigator.cs`](Assets/Scripts/UI/UI_Navigations/UINavigator.cs):
  coordinate focus and navigation input.
- **New** [`UIPointerSelection.cs`](Assets/Scripts/UI/UI_Navigations/UIPointerSelection.cs):
  connects pointer selection to the existing navigators and shares dialogue
  choice navigation.

### Settings and dialogue

- [`SettingsPrefabSpawner.cs`](Assets/Scripts/Menus/Settings/SettingsPrefabSpawner.cs):
  registers settings and delegates Back to its existing nested flows.
- [`SettingsMenuNavigator.cs`](Assets/Scripts/Menus/Settings/SettingsMenuNavigator.cs)
  and [`SettingsGamePageDisplay.cs`](Assets/Scripts/Menus/Settings/SettingsGamePageDisplay.cs):
  use coordinated input while preserving rebinding and confirmation behavior.
- [`DialogueSpawner.cs`](Assets/Scripts/Dialogue%20Scripts/DialogueSpawner.cs),
  [`Textbox.cs`](Assets/Scripts/Dialogue%20Scripts/Textbox.cs),
  [`SideBar.cs`](Assets/Scripts/Dialogue%20Scripts/SideBar.cs) and
  [`SideBarButton.cs`](Assets/Scripts/Dialogue%20Scripts/SideBarButton.cs):
  coordinate dialogue focus, choices and Interact without adding Back dismissal.

### Prompts, interactions and tooling

- [`TooltipManager.cs`](Assets/Scripts/UI/UI_Tooltips/TooltipManager.cs),
  [`NormalItemPickup.cs`](Assets/Scripts/UI/UI_Tooltips/NormalItemPickup.cs),
  [`SpecialItemPickup.cs`](Assets/Scripts/UI/UI_Tooltips/SpecialItemPickup.cs)
  and [`PromptUI.cs`](Assets/Scripts/UI/UI_Tooltips/PromptUI.cs): coordinate
  pickup confirmation, event ordering and binding labels.
- [`NPCManager.cs`](Assets/Scripts/NPC/InteractableNPC/NPCManager.cs) and
  [`RoomTransitionInteractable.cs`](Assets/Scripts/Interactable_Objects/RoomTransitionInteractable/RoomTransitionInteractable.cs):
  receive remapped Interact through the coordinated player event while
  retaining their prior input when coordination is disabled.
- [`UITemplateSwapTool.cs`](Assets/Editor/UITemplateSwapTool.cs): validates
  and configures coordination during an explicit swap.
- **New** [`UITemplateCoordinationTests.cs`](Assets/Editor/UITemplateCoordinationTests.cs):
  focused Unity tests for overlapping focus/pause and control requests.

New Unity scripts have corresponding `.meta` files. Comments were added around
non-obvious ownership and interaction behavior.

## Validation and remaining work

- `dotnet build Assembly-CSharp-Editor.csproj --no-restore -v:q`, with a
  temporary session-local MSBuild targets file to include the new source and
  test files in the generated projects: succeeded with 429 warnings and no
  errors. These generated projects do not replace Unity compilation.
- An isolated .NET harness compiled the real coordinator against Unity stubs
  and passed checks for focus, nested ownership, Back consumption, pause
  restoration, player control and conflicting remapped controller buttons.
  Stubs cannot validate actual Unity event ordering or rendering.
- Unity was left open. No scene was edited or saved by this work, and the swap
  tool was not run. The working tree already contained unrelated scene,
  prefab and sprite metadata changes, which were left untouched.
- The Unity tests have **not** been run, and no Play Mode/end-to-end UI test
  was performed. Before relying on the change, test screen nesting and Back,
  settings rebinding/sliders/confirmation, dialogue choices and advancement,
  pickup queues, room transitions, mouse and controller navigation, and
  swapping/undoing in a disposable scene.

## Menu input follow-up

- Directional keyboard and controller input repeats while held, using the
  existing unscaled navigation cooldowns.
- East remains a Back button for open screens but no longer opens the escape
  menu by default during gameplay. An explicitly remapped Menu button still
  opens it.
- The settings spawner now participates in coordinated focus and pause
  ownership, returning to the underlying menu on close. Its nested Back
  handling still covers confirmation, rebinding and slider adjustment.

## Follow-up UI behavior

- Screen-space canvases use the project's top `UI` sorting layer, including
  canvases opened after scene setup.
- Combat HUD fades are suppressed while a coordinated screen is open.
- Settings screens register with the UI coordinator, and inventory submit
  selects an item just like its regular click action.
