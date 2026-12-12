# Port plan: old entity API -> scene system

Branch `scene-port`. `main` is untouched upstream. The editor compiles `code/` with 0 errors (5 warnings: `CitizenAnimationHelper` and `Networking.CreateLobby()` are obsolete; move to an AnimGraph2 graph and `LobbyConfig` later). Nothing has been run in play mode yet.

## Phase 1 (this commit): core

Live in `code/` (assets live under `Assets/`, which the editor requires; reopen the project after moving folders):

| Area | Files | Notes |
| --- | --- | --- |
| Bootstrap/networking | `game/GameBootstrap.cs` | Replaces `CinemaGame : GameManager`. `Component.INetworkListener`; creates the lobby, spawns a player per connection at a random `SpawnPoint`, gives 500 starting money (the old `@TEMP`). |
| Player | `player/Player*.cs` | `Player : Component`, owner-driven. `[Sync]` replaces `[Net]`; `Player.Local` replaces `Game.LocalPawn`. Built from code (`Player.Build`) unless `PlayerPrefab` is set. |
| Use system | `entities/ICinemaUse.cs`, `player/Player.Use.cs` | `IUse` is gone. `ICinemaUse` is now a component interface (`IsUsable`, `OnUse`, `OnStopUse`...). Search walks up the `GameObject` parents like the old entity-parent walk. |
| Eyes/camera | `entities/IEyes.cs`, `Player.Eyes.cs`, `Player.Camera.cs` | Eye state is derived from synced `EyeAngles`; getters only. First/third person, shoulder swap and zoom kept. |
| Util | `Settings`, `Helpers`, `MathUtil`, `AnglePosition`, `ScreenHelper`, `EasingExtension` | `Settings` uses `FileSystem.Data`; `ScreenHelper` takes a `CameraComponent`. |
| HUD | `ui/hud/*` | `Hud` is a `PanelComponent` (needs `ScreenPanel`). Crosshair, interact prompt/border, money/status card. |
| Test scene | `Assets/scenes/test.scene` | Ground, sun, spawn point, `GameBootstrap`, HUD. Hand-written JSON, not yet loaded in the editor: if it is rejected, rebuild the same 5 objects by hand. |

Input actions were migrated into `ProjectSettings/Input.config` by the editor (and stripped from `.sbproj`).

### Decisions

- **Movement is simplified.** The old `PlayerBodyController` plus mechanics (Walk/Sprint/Sneak/Crouch/Jump/AirMove/AntiStuck)
  became one `CharacterController`-based `Player.Movement.cs` with the old speeds. The mechanic classes stay in
  `_pending/player/controllers` as reference.
- **Authority:** use/input run on the owning client. Interactables that change shared state must forward to the host
  themselves (`[Rpc.Host]`), and `Money` is `FromHost`. Nothing validates this yet.
- **Menus:** `IMenuScreen` and `Player.OpenMenu/CloseMenu/ToggleMenu` are kept; the key bindings (reload, jobmenu, Score, Chat)
  are not wired until those screens are ported.
- **Dropped for now:** `noclip` is a plain ConCmd with no admin check (`TODO`); footsteps (`Footstepper`), game events,
  the `Carriable`/active-child model and the `AvatarPanel` are absent.
- Old player partials are kept under `_pending/player/legacy/` and the old `Hud.cs` as `_pending/ui/Hud.legacy.cs`;
  the old `CinemaGame` is `_pending/game/Game.OldGameManager.cs`.

## Still in `_pending/` (later phases)

1. **Inventory** (`inventory/` Conna system, handhelds, items) - needs a component-based container and a new networking story.
2. **Jobs** (`jobs/`, `Player.Jobs.cs`, `Player.Clothing.cs`, `ClothingContainer`) and the job menu.
3. **UI screens**: chat, scoreboard, name tags, store, item menu, movie queue, poop game, avatar panel.
4. **Entities**: chairs, cooking, soda fountain and the rest of `entities/`, `mediacontrol/`, `menu/`, `graphics/`.
5. **Player extras**: controller mechanics, footsteps, carriables, the remaining `util/` (DebugDraw, MoveHelper...), sound helpers
   (`AdjustableSound`, `WeightedSound`), `ModelExtension`, `BaseInteractable`.

Each module should be ported by implementing `ICinemaUse` as a component and replacing `[Net]`/`[ClientRpc]` with `[Sync]`/`[Rpc.*]`.

## First-open checklist

1. Open the project; fix compile errors in `code/` (the API calls most likely to need adjusting: `Networking.CreateLobby`,
   `CharacterController` methods, `Preferences.FieldOfView`, `ModelRenderer.RenderType`).
2. Load `Assets/scenes/test.scene`; set it as the startup scene in project settings.
3. Check: spawn, WASD/jump/crouch/sprint, `view` toggles third person, `use` prompt on an `ICinemaUse` object, a second client joining.
