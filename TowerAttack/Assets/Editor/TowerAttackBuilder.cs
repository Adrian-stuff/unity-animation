using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Video;

/// <summary>
/// Builds the whole "Warrior destroys the tower" scene from the art in Assets/Art:
/// sprite import settings, the cut-out warrior rig, keyframed AnimationClips,
/// the Animator Controller, the fractured tower, particles and the camera.
/// Menu: Tools > Tower Attack > Rebuild Scene.
/// </summary>
public static class TowerAttackBuilder
{
    const string Art = "Assets/Art";
    const string AnimDir = "Assets/Animations";
    const string ScenePath = "Assets/Scenes/TowerAttack.unity";

    const float WarriorPPU = 450f;
    const float SwordPPU = 900f;
    const float TowerPPU = 280f;
    const float GroundY = -2.45f;

    // Rig paths, relative to the Warrior root (the Animator).
    const string Body = "Body";
    const string Torso = Body + "/Torso";
    const string Head = Torso + "/Head";
    const string AFU = Torso + "/ArmFront";
    const string AFF = AFU + "/Forearm";
    const string AFH = AFF + "/Hand";
    const string ABU = Torso + "/ArmBack";
    const string ABF = ABU + "/Forearm";
    const string ABH = ABF + "/Hand";
    const string LFT = Body + "/LegFront";
    const string LFS = LFT + "/Shin";
    const string LFB = LFS + "/Boot";
    const string LBT = Body + "/LegBack";
    const string LBS = LBT + "/Shin";
    const string LBB = LBS + "/Boot";
    static readonly string[] RotChannels = { Torso, Head, AFU, AFF, AFH, ABU, ABF, ABH, LFT, LFS, LFB, LBT, LBS, LBB };

    [MenuItem("Tools/Tower Attack/Rebuild Scene")]
    public static void Build()
    {
        AssetDatabase.ImportAsset($"{Art}/FX/ChromaKeyGreen.shader");
        AssetDatabase.ImportAsset($"{Art}/FX/Explosion.mp4");
        ConfigureSprites();
        var clips = BuildClips();
        var controller = BuildController(clips);
        BuildScene(controller);
        Debug.Log("[TowerAttack] Scene built at " + ScenePath);
    }

    // ------------------------------------------------------------------ sprites

    static readonly Dictionary<string, Vector2> WarriorPivots = new()
    {
        { "Head", new(0.556f, 0.111f) }, { "Torso", new(0.498f, 0.215f) },
        { "UpperArm_L", new(0.5f, 0.853f) }, { "UpperArm_R", new(0.5f, 0.861f) },
        { "Forearm_L", new(0.496f, 0.912f) }, { "Forearm_R", new(0.5f, 0.912f) },
        { "Hand_L", new(0.5f, 0.85f) }, { "Hand_R", new(0.5f, 0.85f) },
        { "Thigh_L", new(0.5f, 0.911f) }, { "Thigh_R", new(0.5f, 0.912f) },
        { "Shin_L", new(0.5f, 0.935f) }, { "Shin_R", new(0.5f, 0.935f) },
        { "Boot_L", new(0.404f, 0.867f) }, { "Boot_R", new(0.402f, 0.866f) },
        { "Sword", new(0.192f, 0.227f) },
    };

    static void ConfigureSprites()
    {
        foreach (var kv in WarriorPivots)
            ImportSprite($"{Art}/Warrior/{kv.Key}.png", kv.Key == "Sword" ? SwordPPU : WarriorPPU, kv.Value);
        ImportSprite($"{Art}/Environment/Background.png", 100f, new Vector2(0.5f, 0.5f));
        ImportSprite($"{Art}/Tower/Tower.png", TowerPPU, new Vector2(0.5f, 0f));
        foreach (var p in LoadPieces().pieces)
            ImportSprite($"{Art}/Tower/Pieces/{p.name}.png", TowerPPU, new Vector2(0.5f, 0.5f));
        ImportSprite($"{Art}/FX/Soft.png", 100f, new Vector2(0.5f, 0.5f));
        ImportSprite($"{Art}/FX/Chip.png", 100f, new Vector2(0.5f, 0.5f));
        ImportSprite($"{Art}/FX/Shadow.png", 100f, new Vector2(0.5f, 0.5f));
        ImportSprite($"{Art}/FX/HitStar.png", 256f, new Vector2(0.5f, 0.5f));
        ImportSprite($"{Art}/FX/ImpactRing.png", 256f, new Vector2(0.5f, 0.5f));
        ImportSprite($"{Art}/FX/SlashArc.png", 256f, new Vector2(0.5f, 0.5f));
        ImportSprite($"{Art}/FX/Spark.png", 128f, new Vector2(0.5f, 0.5f));
    }

    static void ImportSprite(string path, float ppu, Vector2 pivot)
    {
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.maxTextureSize = 2048;
        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spritePixelsPerUnit = ppu;
        s.spriteAlignment = (int)SpriteAlignment.Custom;
        s.spritePivot = pivot;
        s.spriteMeshType = SpriteMeshType.Tight;
        s.spriteGenerateFallbackPhysicsShape = true;
        ti.SetTextureSettings(s);
        ti.SaveAndReimport();
    }

    static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

    [System.Serializable] class PieceInfo { public string name; public float cx, cy; public int area; }
    [System.Serializable] class PieceSet { public int width, height; public PieceInfo[] pieces; }
    static PieceSet LoadPieces() =>
        JsonUtility.FromJson<PieceSet>(File.ReadAllText($"{Art}/Tower/Pieces/pieces.json"));

    // ------------------------------------------------------------------ animation

    class Pose : Dictionary<string, float>
    {
        public Pose With(params object[] kv)
        {
            var p = new Pose();
            foreach (var e in this) p[e.Key] = e.Value;
            for (int i = 0; i < kv.Length; i += 2) p[(string)kv[i]] = System.Convert.ToSingle(kv[i + 1]);
            return p;
        }
    }

    // Ready stance: angles in degrees (positive = counter-clockwise; the warrior faces +X).
    static readonly Pose Ready = new Pose
    {
        ["bx"] = 0f, ["by"] = 1.30f,
        [Torso] = -4f, [Head] = 2f,
        [AFU] = 20f, [AFF] = 35f, [AFH] = 0f,
        [ABU] = -10f, [ABF] = 25f, [ABH] = 0f,
        [LFT] = 12f, [LFS] = -10f, [LFB] = -2f,
        [LBT] = -10f, [LBS] = -6f, [LBB] = 0f,
    };

    static Dictionary<string, AnimationClip> BuildClips()
    {
        Directory.CreateDirectory(AnimDir);
        var clips = new Dictionary<string, AnimationClip>();

        // Idle: stiff linear bob.
        clips["Idle"] = MakeClip("Warrior_Idle", true, new[]
        {
            (0.0f, Ready),
            (0.8f, Ready.With("by", 1.28f, Torso, -5f, Head, 0f, AFU, 22f)),
            (1.6f, Ready),
        });

        // Walk: stiff scissor-leg march, flat body, robotic arms.
        clips["Walk"] = MakeClip("Warrior_Walk", true, new[]
        {
            (0.00f, Ready.With("by", 1.28f, LFT, 22f, LFS, -4f, LBT, -20f, LBS, -4f, AFU, 12f, ABU, 12f)),
            (0.42f, Ready.With("by", 1.28f, LFT, -20f, LFS, -4f, LBT, 22f, LBS, -4f, AFU, 26f, ABU, -12f)),
            (0.84f, Ready.With("by", 1.28f, LFT, 22f, LFS, -4f, LBT, -20f, LBS, -4f, AFU, 12f, ABU, 12f)),
        });

        // Attack: stiff, robotic beginner swings with no anticipation or weight shift.
        clips["Attack"] = MakeClip("Warrior_Attack", false, new[]
        {
            // 1) stiff overhead chop (legs frozen)
            (0.00f, Ready),
            (0.45f, Ready.With(AFU, 140f, AFF, 20f, AFH, 0f)),
            (0.62f, Ready.With("bx", 0.08f, Torso, -6f, AFU, 45f, AFF, 10f, AFH, -15f)),
            (1.05f, Ready),
            // 2) stiff windshield-wiper slash
            (1.35f, Ready.With(AFU, -15f, AFF, 10f, AFH, -20f)),
            (1.58f, Ready.With("bx", 0.10f, Torso, 4f, AFU, 120f, AFF, 20f, AFH, 5f)),
            (1.98f, Ready),
            // 3) elevator hop + stiff chop
            (2.35f, Ready.With(AFU, 155f, AFF, 20f, AFH, 0f)),
            (2.52f, Ready.With("by", 1.56f, AFU, 160f, AFF, 20f)),
            (2.70f, Ready.With("bx", 0.18f, "by", 1.30f, Torso, -10f, AFU, 40f, AFF, 5f, AFH, -20f)),
            (3.15f, Ready),
            (3.75f, Ready),
        }, new[]
        {
            Event(0.48f, "OnTrail", 1), Event(0.62f, "OnSwordHit", 1), Event(0.78f, "OnTrail", 0),
            Event(1.42f, "OnTrail", 1), Event(1.56f, "OnSwordHit", 1), Event(1.74f, "OnTrail", 0),
            Event(2.54f, "OnTrail", 1), Event(2.68f, "OnSwordHit", 2), Event(2.86f, "OnTrail", 0),
        });

        // Victory: stiff elevator hop with arm stuck up.
        var cheer = Ready.With(Torso, 0f, Head, 5f, AFU, 150f, AFF, 0f, AFH, 0f, ABU, 110f, ABF, 0f);
        clips["Victory"] = MakeClip("Warrior_Victory", true, new[]
        {
            (0.00f, cheer),
            (0.30f, cheer.With("by", 1.50f)),
            (0.60f, cheer),
            (1.20f, cheer),
        });

        AssetDatabase.SaveAssets();
        return clips;
    }

    static AnimationEvent Event(float t, string fn, int arg) =>
        new() { time = t, functionName = fn, intParameter = arg };

    static AnimationClip MakeClip(string name, bool loop, (float t, Pose p)[] keys, AnimationEvent[] events = null)
    {
        var clip = new AnimationClip { name = name, frameRate = 60 };

        void Curve(string path, System.Type type, string prop, System.Func<Pose, float> value)
        {
            var c = new AnimationCurve();
            foreach (var (t, p) in keys) c.AddKey(t, value(p));
            for (int i = 0; i < c.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.Linear);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, prop), c);
        }

        Curve(Body, typeof(Transform), "m_LocalPosition.x", p => p["bx"]);
        Curve(Body, typeof(Transform), "m_LocalPosition.y", p => p["by"]);
        Curve(Body, typeof(Transform), "m_LocalPosition.z", _ => 0f);
        foreach (var path in RotChannels)
        {
            Curve(path, typeof(Transform), "localEulerAnglesRaw.x", _ => 0f);
            Curve(path, typeof(Transform), "localEulerAnglesRaw.y", _ => 0f);
            Curve(path, typeof(Transform), "localEulerAnglesRaw.z", p => p[path]);
        }

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        if (events != null) AnimationUtility.SetAnimationEvents(clip, events);

        string path2 = $"{AnimDir}/{name}.anim";
        AssetDatabase.DeleteAsset(path2);
        AssetDatabase.CreateAsset(clip, path2);
        return clip;
    }

    static AnimatorController BuildController(Dictionary<string, AnimationClip> clips)
    {
        string path = $"{AnimDir}/Warrior.controller";
        AssetDatabase.DeleteAsset(path);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        ac.AddParameter(new AnimatorControllerParameter { name = "Walking", type = AnimatorControllerParameterType.Bool, defaultBool = true });
        ac.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Victory", AnimatorControllerParameterType.Trigger);

        var sm = ac.layers[0].stateMachine;
        var idle = sm.AddState("Idle", new Vector3(300, 0));
        var walk = sm.AddState("Walk", new Vector3(300, 120));
        var attack = sm.AddState("Attack", new Vector3(560, 60));
        var victory = sm.AddState("Victory", new Vector3(820, 60));
        idle.motion = clips["Idle"]; walk.motion = clips["Walk"];
        attack.motion = clips["Attack"]; victory.motion = clips["Victory"];
        sm.defaultState = idle;

        AnimatorStateTransition T(AnimatorState from, AnimatorState to, float dur)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = false; t.duration = dur; t.hasFixedDuration = true;
            return t;
        }
        T(idle, walk, 0.15f).AddCondition(AnimatorConditionMode.If, 0, "Walking");
        T(walk, idle, 0.2f).AddCondition(AnimatorConditionMode.IfNot, 0, "Walking");
        T(idle, attack, 0.1f).AddCondition(AnimatorConditionMode.If, 0, "Attack");
        var back = attack.AddTransition(idle);
        back.hasExitTime = true; back.exitTime = 0.95f; back.duration = 0.2f; back.hasFixedDuration = true;
        var win = sm.AddAnyStateTransition(victory);
        win.hasExitTime = false; win.duration = 0.25f; win.canTransitionToSelf = false;
        win.AddCondition(AnimatorConditionMode.If, 0, "Victory");

        AssetDatabase.SaveAssets();
        return ac;
    }

    // ------------------------------------------------------------------ scene

    static void BuildScene(AnimatorController controller)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Camera
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 4.705f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.45f, 0.7f, 0.95f);
        camGo.transform.position = new Vector3(0, 0, -10);
        var shake = camGo.AddComponent<CameraShake>();

        // Background
        var bg = Sprite("Background", null, LoadSprite($"{Art}/Environment/Background.png"), -100);
        bg.transform.position = new Vector3(0, 0, 5);
        bg.transform.localScale = Vector3.one * 1.06f; // overscan so camera shake never shows an edge

        // Ground for the debris to land on
        var ground = new GameObject("Ground");
        ground.transform.position = new Vector3(0, GroundY - 0.5f, 0);
        ground.AddComponent<BoxCollider2D>().size = new Vector2(60f, 1f);

        var softMat = Material("FX_Soft", $"{Art}/FX/Soft.png");
        var chipMat = Material("FX_Chip", $"{Art}/FX/Chip.png");
        var sparkMat = Material("FX_Spark", $"{Art}/FX/Spark.png");
        var shadowSprite = LoadSprite($"{Art}/FX/Shadow.png");

        var hitEffect = BuildHitEffect(sparkMat, chipMat);
        var tower = BuildTower(shadowSprite, softMat, chipMat, shake, hitEffect);
        hitEffect.warriorAnimator = BuildWarrior(controller, shadowSprite, softMat, tower);

        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
    }

    static HitEffect BuildHitEffect(Material sparkMat, Material chipMat)
    {
        var go = new GameObject("HitFX");
        var fx = go.AddComponent<HitEffect>();
        fx.starSprite = LoadSprite($"{Art}/FX/HitStar.png");
        fx.ringSprite = LoadSprite($"{Art}/FX/ImpactRing.png");
        fx.slashSprite = LoadSprite($"{Art}/FX/SlashArc.png");
        fx.baseSortingOrder = 50;
        fx.sparks = Sparks(go.transform, sparkMat, 55);
        fx.chips = Chips(go.transform, chipMat, 50);
        return fx;
    }

    static DestructibleTower BuildTower(Sprite shadowSprite, Material softMat, Material chipMat, CameraShake shake, HitEffect hitEffect)
    {
        var root = new GameObject("Tower");
        root.transform.position = new Vector3(4.3f, GroundY - 0.08f, 0);
        root.AddComponent<SortingGroup>().sortingOrder = 10;

        var shadow = Sprite("Shadow", root.transform, shadowSprite, -1);
        shadow.transform.localPosition = new Vector3(0, 0.1f, 0);
        shadow.transform.localScale = new Vector3(1.6f, 1.1f, 1);

        var visual = new GameObject("Visual").transform;
        visual.SetParent(root.transform, false);

        var set = LoadPieces();
        var bodies = new List<Rigidbody2D>();
        int order = 0;
        foreach (var p in set.pieces)
        {
            var sr = Sprite(p.name, visual, LoadSprite($"{Art}/Tower/Pieces/{p.name}.png"), order++);
            sr.transform.localPosition = new Vector3(p.cx / TowerPPU, (p.cy + set.height * 0.5f) / TowerPPU, 0);
            var rb = sr.gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 1.6f;
            rb.useAutoMass = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.simulated = false;
            sr.gameObject.AddComponent<PolygonCollider2D>();
            bodies.Add(rb);
        }

        var hit = new GameObject("HitPoint").transform;
        hit.SetParent(root.transform, false);
        hit.localPosition = new Vector3(-0.6f, 2.1f, 0);

        var t = root.AddComponent<DestructibleTower>();
        t.visual = visual;
        t.pieces = bodies.ToArray();
        t.hitPoint = hit;
        t.shadow = shadow;
        t.cameraShake = shake;
        t.hitEffect = hitEffect;
        t.sparks = hitEffect.sparks;
        t.chips = Chips(hit, chipMat, 39);
        t.dust = Dust(root.transform, softMat);
        t.fractureOnDestroy = false;
        t.keepGreenScreen = false;
        SetupExplosionVideo(root.transform, t);
        return t;
    }

    static void SetupExplosionVideo(Transform towerRoot, DestructibleTower tower)
    {
        var rtPath = $"{Art}/FX/ExplosionRT.renderTexture";
        var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);
        if (!rt)
        {
            rt = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
            AssetDatabase.CreateAsset(rt, rtPath);
        }

        var keyedMat = AssetDatabase.LoadAssetAtPath<Material>($"{Art}/FX/FX_ExplosionKeyed.mat");
        if (!keyedMat)
        {
            keyedMat = new Material(Shader.Find("TowerAttack/ChromaKeyGreen"));
            AssetDatabase.CreateAsset(keyedMat, $"{Art}/FX/FX_ExplosionKeyed.mat");
        }
        keyedMat.mainTexture = rt;
        EditorUtility.SetDirty(keyedMat);

        var rawMat = AssetDatabase.LoadAssetAtPath<Material>($"{Art}/FX/FX_ExplosionRaw.mat");
        if (!rawMat)
        {
            rawMat = new Material(Shader.Find("Unlit/Texture"));
            AssetDatabase.CreateAsset(rawMat, $"{Art}/FX/FX_ExplosionRaw.mat");
        }
        rawMat.mainTexture = rt;
        EditorUtility.SetDirty(rawMat);

        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "ExplosionVideo";
        Object.DestroyImmediate(quad.GetComponent<MeshCollider>());
        quad.transform.position = towerRoot.position + new Vector3(-0.25f, 2.0f, 0f);
        quad.transform.localScale = new Vector3(8.35f, 4.70f, 1f);

        var mr = quad.GetComponent<MeshRenderer>();
        mr.sharedMaterial = keyedMat;
        mr.sortingOrder = 60;
        mr.enabled = false;

        var vp = quad.AddComponent<VideoPlayer>();
        vp.playOnAwake = false;
        vp.isLooping = false;
        vp.renderMode = VideoRenderMode.RenderTexture;
        vp.targetTexture = rt;
        vp.clip = AssetDatabase.LoadAssetAtPath<VideoClip>($"{Art}/FX/Explosion.mp4");

        tower.explosionVideo = vp;
        tower.explosionRenderer = mr;
        tower.explosionKeyedMat = keyedMat;
        tower.explosionRawMat = rawMat;
    }

    static Animator BuildWarrior(AnimatorController controller, Sprite shadowSprite, Material softMat, DestructibleTower tower)
    {
        var root = new GameObject("Warrior");
        root.transform.position = new Vector3(-9.6f, GroundY, 0);
        root.transform.localScale = Vector3.one * 1.2f;
        root.AddComponent<SortingGroup>().sortingOrder = 20;

        var shadow = Sprite("Shadow", root.transform, shadowSprite, -1);
        shadow.transform.localPosition = new Vector3(0.1f, 0.02f, 0);
        shadow.transform.localScale = new Vector3(0.75f, 0.75f, 1);

        var back = new Color(0.72f, 0.72f, 0.8f);
        float u = 1f / WarriorPPU;

        var body = Node("Body", root.transform, new Vector2(0, 1.30f));
        var torso = Part("Torso", body, "Torso", Vector2.zero, 10);
        Part("Head", torso, "Head", new Vector2(0.01f, 0.70f), 12);

        // Front (sword) arm
        var afu = Part("ArmFront", torso, "UpperArm_R", new Vector2(0.22f, 0.62f), 16);
        var aff = Part("Forearm", afu, "Forearm_R", new Vector2(0, -145 * u), 14);
        var afh = Part("Hand", aff, "Hand_R", new Vector2(0, -160 * u), 15);
        var sword = Part("Sword", afh, "Sword", new Vector2(0, -60 * u), 13);
        sword.localRotation = Quaternion.Euler(0, 0, -46.6f); // blade along the hand's +X
        var trail = BuildTrail(sword, softMat);

        // Back arm
        var abu = Part("ArmBack", torso, "UpperArm_L", new Vector2(-0.22f, 0.62f), 2, back);
        var abf = Part("Forearm", abu, "Forearm_L", new Vector2(0, -145 * u), 1, back);
        Part("Hand", abf, "Hand_L", new Vector2(0, -160 * u), 3, back);

        // Legs
        var lft = Part("LegFront", body, "Thigh_R", new Vector2(0.06f, 0f), 8);
        var lfs = Part("Shin", lft, "Shin_R", new Vector2(0, -200 * u), 6);
        Part("Boot", lfs, "Boot_R", new Vector2(0, -250 * u), 7);
        var lbt = Part("LegBack", body, "Thigh_L", new Vector2(-0.1f, 0f), 5, back);
        var lbs = Part("Shin", lbt, "Shin_L", new Vector2(0, -200 * u), 3, back);
        Part("Boot", lbs, "Boot_L", new Vector2(0, -250 * u), 4, back);

        var animator = root.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        var wc = root.AddComponent<WarriorController>();
        wc.tower = tower;
        wc.swordTrail = trail;
        wc.stopX = 1.45f;
        wc.walkSpeed = 2.4f;
        wc.startDelay = 0.65f;
        wc.pauseBeforeAttack = 0.50f;
        wc.victoryDelay = 2.0f;
        return animator;
    }

    static TrailRenderer BuildTrail(Transform sword, Material mat)
    {
        var tip = new GameObject("Tip").transform;
        tip.SetParent(sword, false);
        tip.localPosition = new Vector3(0.55f, 0.58f, 0); // two thirds up the blade
        var tr = tip.gameObject.AddComponent<TrailRenderer>();
        tr.time = 0.16f;
        tr.minVertexDistance = 0.03f;
        tr.widthCurve = new AnimationCurve(new Keyframe(0, 0.55f), new Keyframe(1, 0f));
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 1f, 0.9f), 0), new GradientColorKey(new Color(0.6f, 0.8f, 1f), 1) },
                  new[] { new GradientAlphaKey(0.85f, 0), new GradientAlphaKey(0f, 1) });
        tr.colorGradient = g;
        tr.material = mat;
        tr.sortingOrder = 11;
        tr.emitting = false;
        return tr;
    }

    // ------------------------------------------------------------------ particles

    static ParticleSystem NewPS(string name, Transform parent, Material mat, int sortingOrder)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false; main.loop = false; main.duration = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = 0;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.material = mat; r.sortingOrder = sortingOrder;
        return ps;
    }

    static Gradient Fade(Color a, Color b)
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(a, 0), new GradientColorKey(b, 1) },
                  new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.5f), new GradientAlphaKey(0, 1) });
        return g;
    }

    static ParticleSystem Sparks(Transform parent, Material mat, int sortingOrder = 40)
    {
        var ps = NewPS("Sparks", parent, mat, sortingOrder);
        var m = ps.main;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.20f, 0.42f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(6f, 13f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.28f);
        m.startColor = Color.white;
        m.gravityModifier = 1.1f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 60; sh.radius = 0.08f;
        sh.rotation = new Vector3(-25, -90, 0); // cone sprays upward & back toward the warrior
        var col = ps.colorOverLifetime; col.enabled = true; col.color = Fade(Color.white, new Color(1, 0.62f, 0.12f));
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 2.0f;
        return ps;
    }

    static ParticleSystem Chips(Transform parent, Material mat, int sortingOrder = 39)
    {
        var ps = NewPS("RockChips", parent, mat, sortingOrder);
        var m = ps.main;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 7f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
        m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
        m.gravityModifier = 2.2f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 70; sh.radius = 0.3f;
        sh.rotation = new Vector3(-30, -90, 0);
        var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
        var col = ps.colorOverLifetime; col.enabled = true; col.color = Fade(Color.white, Color.white);
        return ps;
    }

    static ParticleSystem Dust(Transform parent, Material mat)
    {
        var ps = NewPS("DustCloud", parent, mat, 45);
        ps.transform.localPosition = new Vector3(0, 0.6f, 0);
        var m = ps.main;
        m.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 2.2f);
        m.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
        m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
        m.startColor = new Color(0.86f, 0.8f, 0.7f, 0.8f);
        m.gravityModifier = -0.05f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(3.2f, 2.5f, 0.1f);
        var vel = ps.velocityOverLifetime; vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-1f, 1.5f); vel.y = new ParticleSystem.MinMaxCurve(0.1f, 0.8f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var size = ps.sizeOverLifetime; size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.6f), new Keyframe(1, 1.4f)));
        var col = ps.colorOverLifetime; col.enabled = true; col.color = Fade(Color.white, new Color(0.8f, 0.78f, 0.75f));
        return ps;
    }

    // ------------------------------------------------------------------ helpers

    static Transform Node(string name, Transform parent, Vector2 localPos)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = localPos;
        return t;
    }

    static Transform Part(string name, Transform parent, string sprite, Vector2 localPos, int order, Color? tint = null)
    {
        var sr = Sprite(name, parent, LoadSprite($"{Art}/Warrior/{sprite}.png"), order);
        sr.transform.localPosition = localPos;
        if (tint.HasValue) sr.color = tint.Value;
        return sr.transform;
    }

    static SpriteRenderer Sprite(string name, Transform parent, Sprite sprite, int order)
    {
        var go = new GameObject(name);
        if (parent) go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    static Material Material(string name, string texPath)
    {
        string path = $"Assets/Art/FX/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            mat = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
