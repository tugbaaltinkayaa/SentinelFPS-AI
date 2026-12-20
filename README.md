# Sentinel FPS AI

> Öğrenci portföy projesi. Unity 6 (6000.5.6f1) için ayarlanmıştır. İlk açılışta aşağıdaki sahne oluşturma adımı gereklidir.

A small first-person shooter arena built in **Unity** to explore **enemy AI**.
Enemies use **NavMesh pathfinding**, a shared **perception system** (vision, hearing, memory) and two interchangeable decision-making brains:

- a **Finite State Machine (FSM)**
- a **Behavior Tree (BT)**

Both brains control the same enemy body and are spawned side by side (red = FSM, blue = BT), so you can watch, measure and compare them in the same fight.

> Add a GIF or screenshots to `docs/screenshots/` and link them here. A 10-second GIF of enemies chasing, searching and fleeing makes the repo much more convincing.

## Features

- **Perception**: vision cone, line-of-sight raycasts, close-range awareness, hearing (sprinting and gunshots are loud), and a "last known position" memory
- **Squad awareness**: an enemy that spots the player alerts nearby allies; being shot from behind reveals the shooter
- **Five behaviours**: Patrol, Chase, Attack, Search, Flee (flee-and-heal when low on health)
- **Two brains, one body**: `EnemyFSMBrain` and `EnemyBTBrain` are drop-in replacements for each other
- **Wave survival** with growing enemy count and accuracy
- **Live comparison HUD**: kills and damage dealt per AI type
- **Debug tooling**: floating state labels (F1), FOV gizmos, patrol route gizmos
- **Unit tests** for the FSM and Behavior Tree frameworks (pure C#, no scene needed)
- **No binary assets in Git**: the arena, player and enemy prefab are generated from code, and the NavMesh is baked at runtime

## Getting started

**Requirements:** Unity **6 (6000.5.6f1)**. The project uses AI Navigation 2.0.9.

1. Clone the repo and add the folder in **Unity Hub**, then open it. Unity Hub'da **Add project from disk** ile bu klasörü seçebilirsin.
2. In the menu bar choose **Sentinel ▸ Build Demo Scene**. This creates `Assets/Scenes/Sentinel_Arena.unity`, the enemy prefab and materials.
3. Press **Play**.

The project uses Unity's legacy `Input` API. If you see `InvalidOperationException: You are trying to read Input using the UnityEngine.Input class`, set *Edit ▸ Project Settings ▸ Player ▸ Active Input Handling* to **Both** (or Input Manager (Old)) and restart the editor.

### Controls

| Key | Action |
| --- | --- |
| `W A S D` | Move |
| `Shift` | Sprint (makes noise that enemies can hear) |
| `Space` | Jump |
| Mouse | Look |
| Left mouse button | Shoot (loud) |
| `R` | Reload (or restart after dying) |
| `F1` | Toggle AI state labels |
| `Esc` | Release / recapture the mouse |

### Running the tests

*Window ▸ General ▸ Test Runner ▸ EditMode ▸ Run All*. The current tests cover the FSM and Behavior Tree framework only; they do not validate NavMesh baking, generated scene wiring, or gameplay in Play Mode.

## How the AI works

### Architecture

```mermaid
flowchart LR
    Noise[NoiseSystem] --> Sensor
    Player[Player] -->|visible?| Sensor[EnemySensor<br/>vision · hearing · memory]
    Sensor --> FSM[EnemyFSMBrain]
    Sensor --> BT[EnemyBTBrain]
    FSM -->|commands| Body[EnemyAgent<br/>NavMeshAgent · shooting · health]
    BT -->|commands| Body
```

`EnemyAgent` is the enemy's **body** and contains no decisions. `EnemySensor` provides **facts** ("can I see the player?", "where did I last notice something?"). A **brain** combines facts into **commands** (`MoveTo`, `Stop`, `TryShoot`, ...). Only one brain is enabled per enemy.

### Finite State Machine

```mermaid
stateDiagram-v2
    [*] --> Patrol
    Patrol --> Chase: sees player
    Patrol --> Search: heard noise / alerted / shot
    Chase --> Attack: in range with line of sight
    Chase --> Search: lost sight
    Attack --> Chase: out of range
    Attack --> Search: lost sight
    Chase --> Flee: low health
    Attack --> Flee: low health
    Search --> Flee: low health
    Search --> Chase: sees player
    Search --> Patrol: nothing found
    Flee --> Search: recovered
    Flee --> Patrol: recovered, no lead
```

Each state is a small class (`Enter`, `Tick`, `Exit`) in `Assets/Scripts/Enemies/FSM/EnemyStates.cs`.

### Behavior Tree

```mermaid
flowchart TD
    Root{{Selector: Root}} --> Flee[Sequence: Flee]
    Root --> Combat[Sequence: Combat]
    Root --> Investigate[Sequence: Investigate]
    Root --> Patrol([Action: Patrol])
    Flee --> F1(Condition: ShouldFlee?)
    Flee --> F2([Action: Flee])
    Combat --> C1(Condition: CanSeePlayer?)
    Combat --> Engage{{Selector: Engage}}
    Engage --> Shoot[Sequence: Shoot]
    Engage --> Chase([Action: Chase])
    Shoot --> S1(Condition: InAttackRange?)
    Shoot --> S2([Action: Attack])
    Investigate --> I1(Condition: HasLead?)
    Investigate --> I2([Action: Search])
```

The tree is **re-evaluated from the root every frame**, so a higher-priority branch (flee, combat) can interrupt a lower one (patrol) immediately. The node framework (`Selector`, `Sequence`, `Inverter`, `ConditionNode`, `ActionNode`) is plain C# in `Assets/Scripts/Enemies/BehaviorTree/`.

### FSM vs Behavior Tree (in this project)

| | FSM | Behavior Tree |
| --- | --- | --- |
| Structure | Explicit states with explicit transitions | Priority-ordered tree of conditions and actions |
| Adding a behaviour | Write a state and wire its transitions to/from every related state | Add a branch at the right priority; no other node changes |
| Transitions | Spread across many states (easy to miss one) | Implicit: the tree re-checks conditions every tick |
| Per-behaviour state | Natural (`Enter`/`Exit`, fields per state) | Awkward: leaves keep flags and timers (see `EnemyBTBrain`) |
| Hysteresis (e.g. flee until healed) | Natural: stay in `Flee` until recovered | Needs an extra flag (`fleeing`) |
| Readability as it grows | Becomes a web of arrows | Stays a readable hierarchy |

Use the HUD (kills and damage per AI) to see how they behave. The two brains are intentionally written to behave almost identically, so differences you see come from code structure, not tuning.

## Project structure

```
Assets/
├── Scripts/
│   ├── Core/            Health, IDamageable, NoiseSystem, Tracer
│   ├── Player/          PlayerController, PlayerShooter
│   ├── Enemies/
│   │   ├── EnemyAgent.cs, EnemySensor.cs, PatrolRoute.cs, EnemyDebugOverlay.cs
│   │   ├── FSM/             State, StateMachine, EnemyFSMBrain, EnemyStates
│   │   └── BehaviorTree/    BTNode, composites, leaves, EnemyBTBrain
│   └── Game/            GameManager, EnemySpawner, HUD, NavMeshBootstrap
├── Editor/              SentinelSceneBuilder (Sentinel ▸ Build Demo Scene)
└── Tests/EditMode/      FSM and Behavior Tree unit tests
```

Scripts are split into assembly definitions (`Sentinel.Runtime`, `Sentinel.Editor`, `Sentinel.Tests.EditMode`) for faster compile times and clean test setup.

## Design decisions

- **Brain / body split** keeps decision logic testable and makes the FSM-vs-BT comparison fair.
- **Sensor as the only source of truth** prevents brains from cheating (for example reading the player's position through walls).
- **Runtime NavMesh baking** (`NavMeshBootstrap`) avoids committing large generated NavMesh assets.
- **Code-generated scene** keeps the repo small and every change reviewable in a pull request.
- **OnGUI HUD** means zero UI package dependencies.

## Roadmap / ideas

- [ ] Cover system: enemies pick cover points and peek out to shoot
- [ ] Strafing and flanking while attacking
- [ ] Reinforcement-learning enemy with **Unity ML-Agents** and a comparison against the hand-written brains
- [ ] Goal-Oriented Action Planning (GOAP) as a third brain
- [ ] Animations, sound and a proper weapon model
- [ ] Play Mode tests that run both brains headless and compare results

## What I learned

## Verification status

Build the demo scene, check the Console for errors, press Play, and run the EditMode tests before presenting the project as verified.

## What I learned

Replace this section with your own notes after running the project: describe one NavMesh issue you encountered, how reactive BT evaluation differs from FSM transitions, and one change you would make next. Personal observations make the portfolio more credible.

## License

MIT, see [LICENSE](LICENSE).
