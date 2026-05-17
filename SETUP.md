# VoidExplorer — Day 1 Setup Guide

This guide walks you through wiring the **core one-touch staging loop** of
VoidExplorer on top of the four scripts shipped in this repo. After
following it, the rocket will: sit on a launch pad, auto-ignite its bottom
stage after a short beat, burn each stage with a visible fuel column and a
green sweet-spot band, jettison stages on tap with a Perfect / Good / Bad
result, coast after the last stage, and auto-reload the scene when it
falls back to the pad.

No art, no audio, no shop, no menu. Pure mechanics. Polish comes next.

---

## 0. The four scripts (and where everything lives)

```
Assets/
  Input/
    GameInput.inputactions      ← New Input System asset, one Tap action
  Scripts/
    RocketController.cs         ← Rigidbody2D wrapper, run-end detection
    StageManager.cs             ← Stages + burn loop + tap + jettison + debris
    FuelBurner.cs               ← Visual driver: fuel fill, flame, green bar
    CameraFollow.cs             ← Smooth Y-only camera follow
```

All four are in `namespace VoidExplorer` and compile into the default
`Assembly-CSharp` (no `.asmdef` files).

---

## 1. Project setup

- **Unity 6** (any 6000.x). The repo is pinned to `6000.0.32f1` in `ProjectSettings/ProjectVersion.txt` — install that exact patch via Unity Hub, or edit the file to match the patch you have.
- `Packages/manifest.json` already declares Input System, URP, 2D feature, UGUI, etc., so Hub restores them on first open.
- **Active Input Handling:** `Edit → Project Settings → Player → Other Settings → Active Input Handling = Input System Package (New)`. Editor will restart.
- **Physics 2D:** `Edit → Project Settings → Physics 2D → Gravity = (0, -9.81)`. RocketController dampens this per-body, so leave the world value realistic.
- **Time:** `Fixed Timestep = 0.0166667` (60 Hz).
- **Player → Default Screen Orientation:** `Portrait`.
- **Game view aspect:** `9:16 Portrait`.
- **Layers** (`Edit → Project Settings → Tags and Layers`): add a User Layer named **`JettisonedDebris`** (e.g. slot 8). Then `Physics 2D → Layer Collision Matrix`: uncheck the box where `JettisonedDebris` meets the layer your rocket lives on (`Default` is fine for Day 1). This stops detached stages from punching the live rocket on their way down.

---

## 2. Input

The Input Action asset at `Assets/Input/GameInput.inputactions` already
defines a single action map (`Gameplay`) with one action (`Tap`) bound to:

- `<Mouse>/leftButton`
- `<Touchscreen>/primaryTouch/press`
- `<Keyboard>/space` (handy in the Editor)

You don't need to open the asset in the editor. We expose it to scripts
via an `InputActionReference` that you'll drag into `StageManager` in §4.

---

## 3. Build one Stage prefab

This is the shape of one rung of the rocket. We'll build it once and
instance it three times in §4.

### 3a. Empty parent
1. In an empty scene, `GameObject → Create Empty`. Name it **`Stage`**. Reset Transform.

### 3b. Body sprite
1. Right-click `Stage → 2D Object → Sprites → Square`. Name it **`Body`**.
2. Sprite Renderer color: `#B4B7BD` (metallic grey).
3. Local position: `0, 0, 0`. Scale: `X=0.6, Y=1.0, Z=1`. (Body spans local Y `-0.5` to `+0.5`.)
4. Order in Layer: `10`.

### 3c. FuelFill
1. `Stage → 2D Object → Sprites → Square`. Name **`FuelFill`**.
2. Color: `#F2A23B` (orange).
3. **Local position: `0, 0, -0.01`. Scale: `X=0.5, Y=1.0, Z=1`** — at this scale the default unit-square spans the full column. `FuelBurner` rewrites both `localPosition.y` and `localScale.y` every frame so the top edge stays pinned at `topLocalY = 0.5` while the bottom rises with the flame.
4. Order in Layer: `11`.

### 3d. Flame
1. `Stage → 2D Object → Sprites → Square`. Name **`Flame`**.
2. Color: `#FFE066` (bright yellow-white).
3. Local position: `0, -0.5, -0.02`. Scale: `X=0.55, Y=0.08, Z=1` (thin sliver). FuelBurner moves it up the column every frame.
4. Order in Layer: `12`.

### 3e. SweetSpotVisual
1. `Stage → 2D Object → Sprites → Square`. Name **`SweetSpotVisual`**.
2. Color: `#3DDC84`, alpha = 160 (translucent green band).
3. Local position: `0, 0, -0.005`. Scale: `X=0.55, Y=0.1, Z=1`. FuelBurner repositions and Y-scales this at runtime; the prefab values are only what you see in the editor before Play.
4. Order in Layer: `10`.

### 3f. Components on the `Stage` root
With the **`Stage`** root selected:

**`Box Collider 2D`** — Size `0.6, 1.0`, Offset `0, 0`. Used only after detachment (the StageManager moves the piece onto the `JettisonedDebris` layer so it cannot hit the live rocket).

**`FuelBurner` (script)**:
- Bottom Local Y: `-0.5`
- Top Local Y: `0.5`
- Fuel Fill: drag the **`FuelFill`** child.
- Flame: drag the **`Flame`** child.
- Sweet Spot Bar: drag the **`SweetSpotVisual`** child.
- Flame Jitter: `0.02`.

### 3g. Save as prefab
1. Drag **`Stage`** into `Assets/Prefabs/`. Name the prefab **`Stage`**.
2. Delete the in-scene instance.

---

## 4. Build the Rocket prefab

The Rocket is a Rigidbody2D parent with three `Stage` instances stacked on
top of it and a cosmetic nose cone. **There is no Stage script** — each
stage's gameplay parameters live in the StageManager's `Stages` list, with
references back to the Stage instance's `Body` Transform and its
`FuelBurner` component.

### 4a. Root
1. `GameObject → Create Empty`. Name **`Rocket`**. Reset Transform.

### 4b. Stack three Stage instances
Drag the `Stage` prefab onto `Rocket` three times. Set local Y so they touch (each is 1 unit tall):

| Child name | Local Y |
| --- | --- |
| `Stage_1` (bottom) | `0` |
| `Stage_2` (middle) | `1` |
| `Stage_3` (top)    | `2` |

### 4c. Nose cone
1. `Rocket → 2D Object → Sprites → Triangle` (or Square). Name **`NoseCone`**.
2. Color `#E54B4B`. Local position `0, 2.75, 0`. Scale `0.6, 0.5, 1`. Order in Layer `10`.

### 4d. Components on the `Rocket` root

**`Rigidbody2D`**
- Body Type: `Dynamic`
- Gravity Scale: `0.3` (RocketController overwrites in Awake, that's fine)
- Linear Drag: `0.05`, Angular Drag: `0.05`
- Collision Detection: `Continuous`
- Interpolate: `Interpolate`
- Constraints → Freeze Rotation Z: ✔

**`Capsule Collider 2D`**
- Size: `0.6, 3.2`, Offset: `0, 1.1`, Direction: `Vertical`.

**`RocketController` (script)** — defaults are fine. Tweak `Max Vertical Speed`, `Fail Height`, `Auto Restart Delay` later.

**`StageManager` (script)**
- **Tap Action:** drag in `Assets/Input/GameInput.inputactions` → expand → drag the `Tap` action onto the field. (Or use the small ⊕ → `GameInput → Gameplay → Tap`.)
- **Auto Launch:** ✔
- **Auto Launch Delay:** `0.4`
- **Debris Layer Name:** `JettisonedDebris` (matches the layer you added in §1).
- **Stages:** click ⊕ three times. Configure each entry:

  | Element | Body (drag from hierarchy) | Fuel Burner            | Burn Duration | Thrust Force | Sweet Spot Start | Sweet Spot End | Good Tolerance | Perfect Boost | Good Boost |
  | ------- | -------------------------- | ---------------------- | ------------- | ------------ | ---------------- | -------------- | -------------- | ------------- | ---------- |
  | 0       | `Rocket/Stage_1`           | `Stage_1`'s FuelBurner | 3.0           | 22           | 0.82             | 0.95           | 0.08           | 16            | 8          |
  | 1       | `Rocket/Stage_2`           | `Stage_2`'s FuelBurner | 2.6           | 26           | 0.82             | 0.95           | 0.08           | 20            | 10         |
  | 2       | `Rocket/Stage_3`           | `Stage_3`'s FuelBurner | 2.2           | 30           | 0.80             | 0.93           | 0.07           | 24            | 12         |

  Burns get shorter and boosts grow as you climb — keeps the difficulty rising.

### 4e. Save as prefab
1. Drag **`Rocket`** into `Assets/Prefabs/`. Name it **`Rocket`**.
2. Delete the in-scene instance.

---

## 5. Build the gameplay scene

### 5a. Create the scene
1. `File → New Scene → 2D (URP)`. Save as `Assets/Scenes/Game.unity`.
2. Add to **Build Settings → Scenes In Build** (required for `SceneManager.LoadScene` auto-restart to work).

### 5b. Hierarchy
```
Game (scene)
├─ Main Camera          (Orthographic + CameraFollow)
├─ Rocket               (Rocket prefab instance — has RocketController + StageManager)
└─ LaunchPad            (visual platform under the rocket)
```

That's it. No GameManager, no HUD canvas, no EventSystem (unless you add UI later).

### 5c. Main Camera
- Position: `0, 4, -10`.
- Projection: `Orthographic`. Size: `7`.
- Clear Flags: `Solid Color`. Background: `#0B0E1A`.
- Add `CameraFollow`:
  - Target: drag the `Rocket` instance.
  - Vertical Offset: `2.5`
  - Smooth Time: `0.18`
  - Clamp To Start Y: ✔

### 5d. Rocket
Drag the `Rocket` prefab into the scene. Position: `0, 1.6, 0` (places `Stage_1`'s bottom at world Y ≈ 1.1, just above the pad).

### 5e. LaunchPad
1. `GameObject → 2D Object → Sprites → Square`. Name `LaunchPad`.
2. Position: `0, 0.5, 0`. Scale: `3, 1, 1`. Color: `#3A3F4B`.
3. **No collider** — purely visual; the rocket lifts off untouched.

---

## 6. Press Play — what should happen

1. Rocket sits on the launch pad. After `Auto Launch Delay` (0.4 s) the bottom stage auto-ignites.
2. Watch the orange FuelFill shrink (top pinned), the yellow Flame ride the rising bottom edge, and the green band sit between ~82 % and ~95 % of the column. The rocket starts to rise; the camera glides up with it.
3. **Tap when the flame is inside the green band** → console logs `Stage 0 -> Perfect (boost 16)`, the rocket gets a punchy velocity kick, `Stage_1` detaches and tumbles off-screen, `Stage_2` ignites.
4. **Tap too early/late** → logs `Bad (boost 0)`, no boost, stage detaches with extra spin/sideways kick.
5. **No tap until burn ends** → logs `BurnedOut (boost 0)`, stage detaches without boost, next stage ignites automatically.
6. After all three stages, the rocket coasts, decelerates, peaks, falls. When it crosses back below `failHeight` (default `0` m above the pad), `RocketController` logs the apogee and reloads the scene after 2 s.

Editor shortcut: **Space** is bound to the same Tap action.

---

## 7. The knobs you'll touch first

| Where | Field | Effect |
| --- | --- | --- |
| `StageManager → Stages[i]` | `Burn Duration` | Lower = less time to read the sweet spot. |
| `StageManager → Stages[i]` | `Sweet Spot Start / End` | Tighter window = harder. |
| `StageManager → Stages[i]` | `Good Tolerance` | Bigger = forgives near-misses. |
| `StageManager → Stages[i]` | `Perfect Boost / Good Boost` | Tune the "wow" on a clean tap. |
| `RocketController` | `Max Vertical Speed` | Caps how fast the camera has to chase. |
| `RocketController` | `Fail Height` | Where "falling back" counts as run-over. |
| `RocketController` | `Auto Restart Delay` | Pause between death and scene reload. |
| `Main Camera` | `Orthographic Size` | Zoom — smaller = more drama. |
| `CameraFollow` | `Smooth Time` | Lower = snappier, less floaty. |

---

## 8. Intentional non-goals (Day 1)

- No particles, no audio, no menu, no shop, no currency, no skins.
- No on-screen height readout — apogee prints to the console for now.
- No "explosion" art on Bad jettisons — the detached piece just tumbles harder.
- No background parallax.
- No persistent best-height save.

Build these in Day 2 once the core feels right.

---

## 9. Troubleshooting

- **Tap does nothing:** check that *Active Input Handling* is set to *Input System Package*, and that `StageManager → Tap Action` is wired to `GameInput → Gameplay → Tap`.
- **`Stage 0 -> Perfect` never fires:** verify the `Stages[0]` entry's `Sweet Spot Start/End` aren't both `0` or both `1`. Defaults: `0.82` and `0.95`.
- **Green bar appears in the wrong place / off-stage:** check that the FuelBurner's `Bottom Local Y / Top Local Y` (default `-0.5` / `0.5`) match the actual vertical bounds of your `Body` sprite at scale 1.
- **Dropped stage knocks the rocket sideways:** the `JettisonedDebris` layer collision matrix isn't unticked against the rocket's layer (§1).
- **Run never ends:** the rocket isn't falling below `failHeight` because of horizontal drift. Lower `RocketController → Max Horizontal Speed`, or raise `Fail Height` to make the trigger more forgiving.
- **Scene reload throws "scene not in build settings":** add `Game.unity` to *File → Build Settings → Scenes In Build*.
