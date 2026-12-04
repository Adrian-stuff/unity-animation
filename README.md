# Tower Attack — Unity 2D Animation

A knight walks up to a tower, lands a three-hit sword combo, and smashes it into rubble before celebrating.

**Video:** [TowerAttack_Animation.mp4](TowerAttack_Animation.mp4) (1080p, 30 fps, 14 s)

## Open it
1. Unity Hub → **Add project from disk** → choose the `TowerAttack` folder (Unity **6000.6.12f1**).
2. Open `Assets/Scenes/TowerAttack.unity` and press **Play**. Press **R** to replay.

## How it works
- **Cut-out rig** – `warrior.png` is a parts sheet, sliced into 14 sprites (head, torso, arms, hands, legs, boots) with pivots at each joint and parented into a skeleton. The sword from `sword.png` sits in the front hand.
- **Keyframed clips** – `Assets/Animations/`: `Warrior_Idle`, `Warrior_Walk`, `Warrior_Attack`, `Warrior_Victory`, wired together in `Warrior.controller` (Idle → Walk → Attack → Victory).
- **Animation Events** – the Attack clip fires `OnSwordHit` at each impact and toggles the sword trail.
- **Destruction** – `DestructibleTower.cs`: the tower is pre-fractured into 14 pieces; hits shake, flash and spray sparks/rock chips, the 2nd hit knocks the roof off, and the final hit releases every piece to 2D physics with a dust cloud. `CameraShake.cs` adds screen shake.
- **Scene builder** – `Assets/Editor/TowerAttackBuilder.cs` (menu **Tools → Tower Attack → Rebuild Scene**) regenerates the scene, clips and controller from code.

## Assets
`background.png`, `warrior.png`, `tower.png`, `sword.png` — the original source art.
