# Tower Attack — Unity 2D Animation

A knight apprentice walks up to a tower, lands a tentative three-hit sword combo, and watches it fade out in an explosion before celebrating.

**Videos:**
- [TowerAttack_Animation.mp4](TowerAttack_Animation.mp4) (1080p, 60 fps, 14 s — clean explosion)
- [TowerAttack_Animation_GreenScreen.mp4](TowerAttack_Animation_GreenScreen.mp4) (1080p, 60 fps, 14 s — unkeyed green-screen meme version)
- [TowerAttack_Animation_Simple.mp4](TowerAttack_Animation_Simple.mp4) (1080p, 60 fps, 14 s — simplified animation)

## Open it
1. Unity Hub → **Add project from disk** → choose the `TowerAttack` folder (Unity **6000.6.12f1**).
2. Open `Assets/Scenes/TowerAttack.unity` and press **Play**. Press **R** to replay.

## How it works
- **Cut-out rig** – `warrior.png` is a parts sheet, sliced into 14 sprites (head, torso, arms, hands, legs, boots) with pivots at each joint and parented into a skeleton. The sword from `sword.png` sits in the front hand.
- **Keyframed clips** – `Assets/Animations/`: `Warrior_Idle`, `Warrior_Walk`, `Warrior_Attack`, `Warrior_Victory`, wired together in `Warrior.controller` (Idle → Walk → Attack → Victory).
- **Animation Events** – the Attack clip fires `OnSwordHit` at each impact and toggles the sword trail.
- **Destruction** – `DestructibleTower.cs`: hits wobble, flash, and spark gently; on the final hit the tower fades out underneath the explosion video (`Explosion.mp4`, with a `keepGreenScreen` toggle and `ChromaKeyGreen.shader`). `CameraShake.cs` adds screen shake.
- **Scene builder** – `Assets/Editor/TowerAttackBuilder.cs` (menu **Tools → Tower Attack → Rebuild Scene**) regenerates the scene, clips and controller from code.

## Assets
`background.png`, `warrior.png`, `tower.png`, `sword.png` — the original source art.
