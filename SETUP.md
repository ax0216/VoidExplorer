# VoidExplorer — Day 1 Setup Guide

This guide walks you through building the **core one-touch staging loop** of
VoidExplorer from a fresh Unity 6 2D (URP) project. After completing it, the
rocket will: sit on a launch pad, auto-ignite its bottom stage after a short
beat, burn each stage with a visible fuel column and a green sweet-spot band,
jettison stages on tap with a Perfect / Good / Bad result, coast after the
last stage, and end the run when it falls back down.

No art, no audio, no shop, no menu. Pure mechanics. Polish comes next.

---

## 0. Project assumptions

- **Unity 6** (any 6000.x). The repo is pinned to `6000.0.32f1` in `ProjectSettings/ProjectVersion.txt`; if you have a different Unity 6 patch installed, either install that exact version via Unity Hub *or* edit the version string in that file to your installed patch.
- **Repo layout:** this repo ships the minimum Unity project skeleton:
  - `Assets/` — scripts + the Input Actions asset.
  - `Packages/manifest.json` — pre-declares Input System, URP, 2D feature, UGUI, etc., so Unity restores them automatically on first open.
  - `ProjectSettings/ProjectVersion.txt` — lets Unity Hub recognize the folder as a Unity project.
  - Unity will generate the rest (`Library/`, the remaining `ProjectSettings/*.asset` defaults) on first launch.
- **How to open it** (two equivalent paths):
  - *Unity Hub → Add project from repository:* point it at this repo + branch. It will clone and recognize the project (the "No Unity projects found" error is what happens when `ProjectSettings/ProjectVersion.txt` is missing).
  - *Unity Hub → Add → Add project from disk:* clone the repo yourself and point Hub at the folder.
- **Active Input Handling:** the *only* Project Settings change you must make on first open is `Edit → Project Settings → Player → Other Settings → Active Input Handling = Input System Package (New)`. The editor will restart. (All other settings — Physics 2D values, the `JettisonedDebris` layer, portrait orientation — are covered in §1.)
- **TextMeshPro essentials:** import on first prompt or via `Window → TextMeshPro → Import TMP Essentials`. The HUD uses TMP.

The scripts in `Assets/Scripts/` are namespaced under `VoidExplorer.*` and
compile into the default `Assembly-CSharp`. No `.asmdef` files are needed.

---

## 1. Project Settings

### 1a. Physics 2D
`Edit → Project Settings → Physics 2D`
- **Gravity:** `X = 0`, `Y = -9.81` (we tame it on each Rigidbody via `gravityScale`, so leave the world value realistic).
- **Default Contact Offset:** `0.01`
- **Velocity Iterations:** `10`
- **Position Iterations:** `4`

### 1b. Time
`Edit → Project Settings → Time`
- **Fixed Timestep:** `0.0166667` (60 Hz). Critical for thrust to feel consistent.

### 1c. URP 2D Renderer
The default 2D (URP) template already ships with a `Renderer2D`. Confirm:
- `Assets/Settings/Renderer2D.asset` exists.
- `Assets/Settings/UniversalRP.asset` references it.
- `Edit → Project Settings → Graphics → Scriptable Render Pipeline Settings` is set to `UniversalRP.asset`.
- `Edit → Project Settings → Quality → Render Pipeline Asset` is set per quality level.

### 1d. Player
`Edit → Project Settings → Player`
- **Resolution and Presentation → Default Screen Orientation:** `Portrait`.
- **Resolution and Presentation → Allowed Orientations for Auto Rotation:** Portrait + Portrait Upside Down only.
- **Aspect ratio:** in the Game view, pick **9:16 Portrait** (or **Free Aspect** while iterating).

### 1e. Layers
`Edit → Project Settings → Tags and Layers`
- Add a **User Layer** named **`JettisonedDebris`** (any free slot, e.g. 8).
- Then `Edit → Project Settings → Physics 2D → Layer Collision Matrix`:
  - Uncheck the box where `JettisonedDebris` intersects the rocket's layer (`Default` is fine for Day 1).
  - This stops dropped stages from re-colliding with the live rocket.

---

## 2. Input

The Input Action asset is already on disk at `Assets/Input/GameInput.inputactions`.

It defines a single action map (`Gameplay`) with one action (`Tap`) bound to:
- `<Mouse>/leftButton`
- `<Touchscreen>/primaryTouch/press`
- `<Keyboard>/space` (handy in the Editor)

You will not need to open the editor for it. We expose it to scripts via an
**InputActionReference** that you'll drag into the StageManager Inspector
(see §5).

> **If the file does not show up in the editor:** select it in the Project
> window, in the Inspector enable **Generate C# Class** (optional), and
> click **Apply**. Then re-import.

---

## 3. Folder layout

Everything below is already created. Verify your Project window matches:

```
Assets/
  Input/
    GameInput.inputactions
  Scripts/
    Camera/
      CameraFollow.cs
    Game/
      GameManager.cs
      HUDController.cs
    Rocket/
      FuelBurner.cs
      JettisonedStagePiece.cs
      RocketController.cs
      Stage.cs
      StageManager.cs
      SweetSpotBar.cs
  Prefabs/    (you'll create these in §4-5)
  Scenes/
    Game.unity   (you'll create this in §6)
```

---

## 4. Build the Stage prefab

A single Stage is a small hierarchy. We'll build it once and instance it
three times for a 3-stage rocket.

### 4a. Empty parent
1. In an empty scene, `GameObject → Create Empty`. Name it **`Stage`**.
2. Reset its Transform.

### 4b. Body sprite (the visible chunk of rocket)
1. Right-click `Stage → 2D Object → Sprites → Square`. Name it **`Body`**.
2. Set the Sprite Renderer color to a metallic grey (e.g. `#B4B7BD`).
3. Set its scale to `X=0.6, Y=1.0, Z=1`. (Stages are ~0.6 units wide × 1 unit tall.)
4. Sorting Layer: `Default`, Order in Layer: `10`.

### 4c. Fuel column (the burnable rectangle)
1. Right-click `Stage → 2D Object → Sprites → Square`. Name it **`FuelFill`**.
2. Color: yellow-orange (`#F2A23B`).
3. Scale: `X=0.5, Y=1.0, Z=1` — at this scale a default 1-unit-tall Square spans the full stage height (`-0.5` to `+0.5` in local Y).
4. **Local position:** `X=0, Y=0, Z=-0.01` (just in front of the body, centered on the stage). At runtime `FuelBurner` adjusts both `localScale.y` and `localPosition.y` so the top edge stays pinned at `topLocalY` while the bottom edge rises with the flame.
5. Order in Layer: `11`.

### 4d. Flame marker (rides the rising burn front)
1. Right-click `Stage → 2D Object → Sprites → Square`. Name it **`Flame`**.
2. Color: bright white-yellow (`#FFE066`).
3. Scale: `X=0.55, Y=0.08, Z=1` (a thin horizontal sliver).
4. Local position: `X=0, Y=-0.5, Z=-0.02` — the flame starts at the bottom of the stage. `FuelBurner` updates `localPosition.y` every frame so it rides upward along the burn front.
5. Order in Layer: `12`.

### 4e. Sweet-spot bar (green target band)
1. `Stage → 2D Object → Sprites → Square`. Name it **`SweetSpotVisual`** (the *script* `SweetSpotBar` will live on the Stage root in §4f — keeping the visual's name distinct avoids confusion).
2. Color: emerald green (`#3DDC84`), Alpha = 160/255 so it reads as a translucent band.
3. Local position: `X=0, Y=0, Z=-0.005` (FuelBurner draws in front, SweetSpotVisual behind it).
4. Scale: `X=0.55, Y=0.1, Z=1` (the script overwrites `localScale.y` and `localPosition.y` at runtime to span the sweet-spot window).
5. Order in Layer: `10` (behind the fuel/flame, in front of the body).

### 4f. Components on `Stage` root
With the `Stage` root selected, add these components:

**`Box Collider 2D`**
- Size: `X=0.6, Y=1.0`
- Offset: `0, 0`
- Used only by the jettisoned piece (so the dropped stage has a collider). It does **not** collide with the rocket because of the layer matrix from §1e.

**`Stage` (script)**
- Burn Duration: `3`
- Thrust Force: `22`
- Sweet Spot Start: `0.82`
- Sweet Spot End: `0.95`
- Good Tolerance: `0.08`
- Perfect Boost Velocity: `18`
- Good Boost Velocity: `9`
- Fuel Burner: *(drag the **FuelBurner** component you'll add next)*
- Sweet Spot Bar: *(drag the **SweetSpotBar** component you'll add next)*

**`FuelBurner` (script)** — add to the Stage root.
- Fuel Fill: drag the **`FuelFill`** child Transform.
- Bottom Local Y: `-0.5`
- Top Local Y: `0.5`
- Flame: drag the **`Flame`** child Transform.
- Flame Jitter: `0.02`

**`SweetSpotBar` (script)** — add to the Stage root.
- Bar: drag the **`SweetSpotVisual`** child Transform.
- Bottom Local Y: `-0.5`
- Top Local Y: `0.5`

Now hook the two component references back into the `Stage` script:
- Stage → Fuel Burner = the FuelBurner you just added.
- Stage → Sweet Spot Bar = the SweetSpotBar you just added.

### 4g. Save as prefab
1. Drag the **`Stage`** GameObject into `Assets/Prefabs/`. Name the prefab **`Stage`**.
2. Delete the in-scene instance.

---

## 5. Build the Rocket prefab

The Rocket is a parent with a Rigidbody2D, a stack of three Stage instances,
and a small "nose cone" on top. The StageManager will auto-collect the
Stages in the rocket's children, sorted bottom-to-top by Y.

### 5a. Root
1. `GameObject → Create Empty`. Name it **`Rocket`**. Reset Transform.

### 5b. Stack three Stage instances
Drag the `Stage` prefab from `Assets/Prefabs/` onto the `Rocket` three times.
Rename them and set local Y positions so they touch (each is 1 unit tall):

| Child name | Local Y |
| --- | --- |
| `Stage_1` (bottom) | `0` |
| `Stage_2` (middle) | `1` |
| `Stage_3` (top)    | `2` |

Tip: optionally tune per-stage values so later stages give bigger boosts but
have shorter burns. A nice starting curve:

| Stage | Burn Duration | Thrust Force | Perfect Boost |
| --- | --- | --- | --- |
| `Stage_1` | 3.0 | 22 | 16 |
| `Stage_2` | 2.6 | 26 | 20 |
| `Stage_3` | 2.2 | 30 | 24 |

### 5c. Nose cone (cosmetic)
1. Right-click `Rocket → 2D Object → Sprites → Triangle` (or Square, if you prefer). Name it **`NoseCone`**.
2. Color: deep red (`#E54B4B`).
3. Local position: `X=0, Y=2.75, Z=0` (sitting on top of `Stage_3`).
4. Scale: `X=0.6, Y=0.5, Z=1`.
5. Order in Layer: `10`.

### 5d. Root physics
On the **`Rocket`** root add:

**`Rigidbody2D`**
- Body Type: `Dynamic`
- Material: none
- Gravity Scale: `0.3` (RocketController will overwrite this in Awake — that's fine).
- Linear Drag: `0.05`
- Angular Drag: `0.05`
- Collision Detection: `Continuous`
- Interpolate: `Interpolate`
- Constraints → Freeze Rotation Z: ✔

**`Capsule Collider 2D`** (optional but recommended)
- Size: `X=0.6, Y=3.2`
- Offset: `0, 1.1` (centers it on the stack of three stages).
- Direction: `Vertical`.

**`RocketController` (script)** — leave the defaults from the script.

**`StageManager` (script)**
- Stages: leave the list **empty** (the script auto-fills it from children on Awake).
- Tap Action: drag in `Assets/Input/GameInput.inputactions` → expand → drag the **`Tap`** action reference into this slot. (If you don't see it as a draggable reference, click the small ⊕ next to the field and pick `GameInput → Gameplay → Tap`.)
- Auto Launch: **on** — the bottom stage ignites on its own, just like Space Frontier. Every tap from then on jettisons the active stage.
- Auto Launch Delay: `0.4` seconds (a tiny beat before the rocket fires so the player has time to read the scene).

### 5e. Save as prefab
1. Drag the **`Rocket`** root into `Assets/Prefabs/`. Name it **`Rocket`**.
2. Delete the in-scene instance.

---

## 6. Build the gameplay scene

### 6a. Create the scene
1. `File → New Scene → 2D (URP)`. Save as `Assets/Scenes/Game.unity`.
2. Add `Game.unity` to **Build Settings → Scenes In Build**.

### 6b. Hierarchy
The final hierarchy should look like this:

```
Game (scene)
├─ Main Camera
├─ Rocket           (Rocket prefab instance)
├─ LaunchPad        (visual platform under the rocket)
├─ GameSystems
│   └─ GameManager  (empty GO + GameManager script)
└─ HUD              (Canvas)
    ├─ HeightLabel  (TMP UGUI)
    └─ MessageLabel (TMP UGUI)
```

### 6c. Main Camera
Select **Main Camera**:
- Position: `X=0, Y=4, Z=-10`
- Projection: `Orthographic`
- Size: `7` (frames the launch pad + first stage; tune to taste)
- Clear Flags: `Solid Color`, Background `#0B0E1A` (deep space)
- Add component: **`CameraFollow`**
  - Target: (drag the `Rocket` instance from the Hierarchy)
  - Vertical Offset: `2.5`
  - Smooth Time: `0.18`
  - Clamp To Start Y: ✔

### 6d. Rocket
Drag the **`Rocket`** prefab into the scene. Place it at `X=0, Y=1.6, Z=0`
so its bottom (`Stage_1`'s bottom edge at local Y = -0.5) sits at world
Y ≈ 1.1 — just above the launch pad you're about to make.

### 6e. Launch pad
1. `GameObject → 2D Object → Sprites → Square`. Name it **`LaunchPad`**.
2. Position: `X=0, Y=0.5, Z=0`.
3. Scale: `X=3, Y=1, Z=1`.
4. Color: `#3A3F4B`.
5. **No collider** — the rocket lifts off untouched; the pad is purely visual.

### 6f. GameSystems / GameManager
1. `GameObject → Create Empty`. Name **`GameSystems`**.
2. Child empty **`GameManager`**. Add component **`GameManager`** (script).
3. Inspector wiring on the `GameManager`:
   - Rocket: drag the `Rocket` instance.
   - Hud: leave empty for now (we'll wire it in 6g).
   - Fall To End Meters: `8`
   - Auto Restart Delay: `2.5`

### 6g. HUD (Canvas)
1. `GameObject → UI → Canvas`. Name **`HUD`**.
   - Render Mode: `Screen Space - Overlay`.
   - Canvas Scaler: `Scale With Screen Size`, Reference Resolution `1080 × 1920`, Match `0.5`.
2. Right-click `HUD → UI → Text - TextMeshPro`. Name **`HeightLabel`**.
   - Anchor: top-center.
   - Pos Y: `-80`. Width `600`, Height `120`.
   - Font Size: `90`, Alignment: center, Color: white.
   - Text: `0 m`.
3. Right-click `HUD → UI → Text - TextMeshPro`. Name **`MessageLabel`**.
   - Anchor: middle-center.
   - Pos Y: `+200`. Width `900`, Height `160`.
   - Font Size: `120`, Alignment: center, Color: `#3DDC84`.
   - Text: empty.
4. Add the **`HUDController`** component to the **`HUD`** GameObject itself.
   - Height Label: drag `HeightLabel`.
   - Message Label: drag `MessageLabel`.
   - Flash Seconds: `0.6`.
5. Go back to `GameManager` and set its **Hud** field to the **`HUD`** GameObject.

### 6h. EventSystem
A Canvas auto-creates an `EventSystem`. With the new Input System, Unity may
prompt you to replace its `Standalone Input Module` with **`Input System UI Input Module`** — accept. (Even though we don't use UI buttons yet, this avoids a runtime warning.)

---

## 7. Press Play — what should happen

1. Scene loads. Rocket sits on the launch pad. HUD reads `0 m`.
2. After the `Auto Launch Delay` (default 0.4 s) the **bottom stage auto-ignites**. You should see:
   - The orange `FuelFill` shrinking from the bottom up (top edge pinned).
   - The yellow `Flame` sliver riding the rising bottom edge.
   - The green sweet-spot band sitting between ~82% and ~95% of the stage's height.
   - The rocket starting to rise; the camera following smoothly.
3. **Tap when the flame is inside the green band:** `PERFECT!` flashes, the rocket gets a big velocity kick, the spent stage detaches and tumbles off-screen, and the next stage ignites.
4. **Tap too early/late:** `Too early!` flashes, no boost, the stage detaches violently.
5. **No tap until burn ends:** `Burned out` flashes, the stage detaches without boost, and the next stage ignites automatically.
6. After all three stages: rocket coasts, decelerates, peaks, falls. Once it has fallen `8 m` from its apogee, the run ends, the apogee height is shown, and the scene auto-reloads after `2.5 s`.

Editor shortcut: **Space** is bound to the same `Tap` action, so you can play the whole game with one key on desktop.

---

## 8. Tuning knobs (the ones you'll touch first)

| Where | Field | Effect |
| --- | --- | --- |
| `Stage` prefab | `Burn Duration` | How long the player has to read the sweet spot. Lower = harder. |
| `Stage` prefab | `Sweet Spot Start / End` | Tighter window = harder. Default `0.82–0.95` is forgiving. |
| `Stage` prefab | `Good Tolerance` | Bigger = forgives near-misses. |
| `Stage` prefab | `Perfect Boost Velocity` | Punch on a clean tap. Tune for "wow". |
| `Rocket` root | `RocketController → Max Vertical Speed` | Caps how fast the camera has to chase. |
| `Rocket` root | `Rigidbody2D → Linear Drag` | Higher = rocket loses speed faster after the last stage. |
| Scene | `Physics2D.gravity` (Project Settings) | Global feel of falling. |
| `Main Camera` | `Orthographic Size` | Zoom. Smaller = tighter framing, more drama. |
| `CameraFollow` | `Smooth Time` | Lower = snappier follow, less floaty. |

---

## 9. Known intentional non-goals (do not add yet)

- No particles, no audio, no menu, no shop, no currency, no skins.
- No "explosion" art on Bad jettisons — the detached piece just tumbles harder for now.
- No background parallax — that's its own pass once the core feels right.
- No save/load of best height — pure session-level for Day 1.

These are explicitly out of scope per the project brief. Build them in Day 2
once the core loop "feels exactly like Space Frontier".

---

## 10. Troubleshooting

- **Rocket falls through the launch pad on Play:** the pad has no collider — that's intentional. If you don't want any drop at all, set the `Rocket`'s starting position so its bottom is already above the pad surface (Y ≥ 1.1).
- **Tap does nothing:** check that **Active Input Handling** is set to *Input System Package*, and that the `StageManager → Tap Action` field is wired to `GameInput → Gameplay → Tap`.
- **`PERFECT!` never fires:** verify the `Stage` prefab's `Sweet Spot Start/End` aren't both `0` or both `1`. Defaults: `0.82` and `0.95`.
- **Green bar appears in the wrong place:** make sure `FuelBurner.bottomLocalY / topLocalY` and `SweetSpotBar.bottomLocalY / topLocalY` are identical on the prefab. Both should be `-0.5` and `0.5` with the suggested stage scale.
- **Camera shoots way past the rocket:** lower `CameraFollow.verticalOffset` or raise `Smooth Time`.
- **Dropped stage knocks the rocket sideways:** the `JettisonedDebris` layer collision matrix isn't unticked against the rocket's layer. Re-check §1e.
