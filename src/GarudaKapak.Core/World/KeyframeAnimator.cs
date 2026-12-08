using Blitz.Net.Animation;
using GarudaKapak.Core.Data;

namespace GarudaKapak.Core.World;

/// <summary>
/// Evaluated pose returned by the Keyframe Animation Rig:
/// selects the active hand-painted Rodin sprite keyframe PLUS smooth eased squash/stretch,
/// tilt rotation, positional offset curves, and whether to sample the dedicated 4-frame Run Strip.
/// </summary>
public readonly record struct KeyframePose(
    int FrameIndex,
    float ScaleX,
    float ScaleY,
    float Rotation,
    float OffsetX,
    float OffsetY,
    bool UseRunStrip = false);

public sealed class FloatCurve
{
    private readonly Keyframe<float>[] _keys;
    public float Duration { get; }
    public bool Loop { get; }

    public FloatCurve(bool loop, params Keyframe<float>[] keys)
    {
        _keys = keys;
        Loop = loop;
        Duration = keys.Length > 0 ? MathF.Max(0.001f, keys[^1].Time) : 1f;
    }

    public float Evaluate(float time)
    {
        if (_keys.Length == 0) return 0f;
        if (_keys.Length == 1) return _keys[0].Value;

        float t = Loop ? ((time % Duration) + Duration) % Duration : Math.Clamp(time, 0f, Duration);

        for (int i = 0; i < _keys.Length - 1; i++)
        {
            var a = _keys[i];
            var b = _keys[i + 1];
            if (t >= a.Time && t <= b.Time)
            {
                float span = MathF.Max(0.0001f, b.Time - a.Time);
                float u = Math.Clamp((t - a.Time) / span, 0f, 1f);
                if (a.Ease == Ease.Step) return a.Value;
                float eased = ApplyEase(a.Ease, u);
                return a.Value + (b.Value - a.Value) * eased;
            }
        }
        return _keys[^1].Value;
    }

    private static float ApplyEase(Ease ease, float u) => ease switch
    {
        Ease.InOutSine => 0.5f - 0.5f * MathF.Cos(u * MathF.PI),
        Ease.OutCubic => 1f - MathF.Pow(1f - u, 3f),
        Ease.InCubic => u * u * u,
        Ease.OutBack => 1f + 2.70158f * MathF.Pow(u - 1f, 3f) + 1.70158f * MathF.Pow(u - 1f, 2f),
        Ease.OutQuad => 1f - (1f - u) * (1f - u),
        _ => u
    };
}

/// <summary>
/// Allocation-free Keyframe Animation Library built on Blitz.Net.Animation.Keyframe&lt;float&gt; and Ease.
/// Drives genuine 4-frame hero run cycles, seated mount riding synchronization, subtle natural squash/stretch,
/// attack anticipation &amp; follow-through, 3-phase Maharaja Kala Naga dragon heave, and cheering NPCs.
/// </summary>
public static class KeyframeAnimator
{
    // --- HERO IDLE (Subtle natural breathing cadence) ---
    private static readonly FloatCurve IdleScaleX = new(true,
        new(0.00f, 1.00f, Ease.InOutSine), new(0.60f, 1.022f, Ease.InOutSine), new(1.20f, 1.00f, Ease.InOutSine));
    private static readonly FloatCurve IdleScaleY = new(true,
        new(0.00f, 1.00f, Ease.InOutSine), new(0.60f, 0.978f, Ease.InOutSine), new(1.20f, 1.00f, Ease.InOutSine));

    // --- SMOOTH 4-FRAME RUN CYCLE (Natural foot-contact stride rhythm, no janky hopping!) ---
    private static readonly FloatCurve WalkOffsetY = new(true,
        new(0.00f, 0.0f, Ease.OutQuad), new(0.11f, -3.2f, Ease.InOutSine), new(0.22f, 0.5f, Ease.OutQuad),
        new(0.33f, -3.0f, Ease.InOutSine), new(0.44f, 0.0f, Ease.Linear));
    private static readonly FloatCurve WalkScaleX = new(true,
        new(0.00f, 1.025f, Ease.InOutSine), new(0.11f, 0.980f, Ease.InOutSine), new(0.22f, 1.025f, Ease.InOutSine),
        new(0.33f, 0.980f, Ease.InOutSine), new(0.44f, 1.025f, Ease.Linear));
    private static readonly FloatCurve WalkScaleY = new(true,
        new(0.00f, 0.975f, Ease.InOutSine), new(0.11f, 1.022f, Ease.InOutSine), new(0.22f, 0.975f, Ease.InOutSine),
        new(0.33f, 1.022f, Ease.InOutSine), new(0.44f, 0.975f, Ease.Linear));
    private static readonly FloatCurve WalkLean = new(true,
        new(0.00f, 0.035f, Ease.InOutSine), new(0.22f, 0.065f, Ease.InOutSine), new(0.44f, 0.035f, Ease.InOutSine));

    // --- ENEMY WALK CYCLE ---
    private static readonly FloatCurve EnemyWalkY = new(true,
        new(0.00f, 0.0f, Ease.OutQuad), new(0.15f, -4.5f, Ease.InCubic), new(0.30f, 0.0f, Ease.OutQuad),
        new(0.45f, -4.2f, Ease.InCubic), new(0.60f, 0.0f, Ease.Linear));

    // --- ATTACK ANTICIPATION -> STRIKE POP -> FOLLOW THROUGH (normalized 0..1) ---
    private static readonly FloatCurve AttackScaleX = new(false,
        new(0.00f, 0.92f, Ease.OutQuad), new(0.24f, 1.16f, Ease.OutBack), new(0.68f, 1.04f, Ease.OutCubic), new(1.00f, 1.00f, Ease.Linear));
    private static readonly FloatCurve AttackScaleY = new(false,
        new(0.00f, 1.07f, Ease.OutQuad), new(0.24f, 0.92f, Ease.OutBack), new(0.68f, 0.98f, Ease.OutCubic), new(1.00f, 1.00f, Ease.Linear));
    private static readonly FloatCurve AttackLungeX = new(false,
        new(0.00f, -4f, Ease.OutQuad), new(0.24f, 11f, Ease.OutCubic), new(0.72f, 4f, Ease.OutQuad), new(1.00f, 0f, Ease.Linear));
    private static readonly FloatCurve AttackRot = new(false,
        new(0.00f, -0.09f, Ease.OutQuad), new(0.24f, 0.11f, Ease.OutBack), new(0.75f, 0.03f, Ease.OutQuad), new(1.00f, 0f, Ease.Linear));

    // --- HURT / KNOCKBACK RECOIL ---
    private static readonly FloatCurve HurtScaleX = new(false,
        new(0.00f, 0.86f, Ease.OutQuad), new(0.35f, 1.08f, Ease.OutCubic), new(1.00f, 1.00f, Ease.Linear));
    private static readonly FloatCurve HurtRot = new(false,
        new(0.00f, -0.22f, Ease.OutCubic), new(1.00f, 0f, Ease.Linear));

    // --- NPC CHEER BOUNCE ---
    private static readonly FloatCurve NpcBounceY = new(true,
        new(0.00f, 0f, Ease.OutQuad), new(0.18f, -9f, Ease.InCubic), new(0.36f, 0f, Ease.OutQuad), new(0.65f, 0f, Ease.Linear));
    private static readonly FloatCurve NpcStretchY = new(true,
        new(0.00f, 0.93f, Ease.OutQuad), new(0.18f, 1.08f, Ease.InCubic), new(0.36f, 0.93f, Ease.OutQuad), new(0.65f, 1.00f, Ease.Linear));

    // --- MOUNT GALLOP / HOVER ---
    private static readonly FloatCurve MountGallopY = new(true,
        new(0.00f, 0f, Ease.OutQuad), new(0.17f, -6.5f, Ease.InOutSine), new(0.35f, 0f, Ease.OutQuad));
    private static readonly FloatCurve MountTilt = new(true,
        new(0.00f, -0.045f, Ease.InOutSine), new(0.175f, 0.055f, Ease.InOutSine), new(0.35f, -0.045f, Ease.InOutSine));
    private static readonly FloatCurve MountStrideScaleX = new(true,
        new(0.00f, 1.035f, Ease.InOutSine), new(0.175f, 0.965f, Ease.InOutSine), new(0.35f, 1.035f, Ease.InOutSine));
    private static readonly FloatCurve MountStrideScaleY = new(true,
        new(0.00f, 0.965f, Ease.InOutSine), new(0.175f, 1.035f, Ease.InOutSine), new(0.35f, 0.965f, Ease.InOutSine));

    public static KeyframePose EvaluateHero(FighterAction action, float animTime, float actionTimer, float actionDuration, int facing)
    {
        float norm = actionDuration > 0.001f ? Math.Clamp(1f - actionTimer / actionDuration, 0f, 1f) : 0f;

        return action switch
        {
            FighterAction.Walk => new KeyframePose(
                FrameIndex: ((int)(animTime * 10.0f)) % 6,
                ScaleX: 1.0f + MathF.Sin(animTime * 10.0f) * 0.012f,
                ScaleY: 1.0f - MathF.Sin(animTime * 10.0f) * 0.012f,
                Rotation: 0.015f * facing,
                OffsetX: 0f,
                OffsetY: 0f,
                UseRunStrip: true),

            FighterAction.Dash => new KeyframePose(
                FrameIndex: ((int)(animTime * 15.0f)) % 6,
                ScaleX: 1.06f,
                ScaleY: 0.96f,
                Rotation: 0.08f * facing,
                OffsetX: 4f * facing,
                OffsetY: -1.5f,
                UseRunStrip: true),

            FighterAction.Jump => new KeyframePose(
                FrameIndex: 3,
                ScaleX: 0.96f,
                ScaleY: 1.05f,
                Rotation: 0.05f * facing,
                OffsetX: 0f,
                OffsetY: 0f),

            FighterAction.AirAttack => new KeyframePose(
                FrameIndex: norm < 0.42f ? 3 : 2,
                ScaleX: AttackScaleX.Evaluate(norm) * 1.04f,
                ScaleY: AttackScaleY.Evaluate(norm),
                Rotation: AttackRot.Evaluate(norm) * facing * 1.25f,
                OffsetX: AttackLungeX.Evaluate(norm) * facing,
                OffsetY: -3f),

            FighterAction.LightAttack1 or FighterAction.LightAttack2 or FighterAction.LightAttack3
                or FighterAction.HeavyAttack or FighterAction.MountAttack or FighterAction.GrabThrow => new KeyframePose(
                FrameIndex: 2,
                ScaleX: AttackScaleX.Evaluate(norm),
                ScaleY: AttackScaleY.Evaluate(norm),
                Rotation: AttackRot.Evaluate(norm) * facing,
                OffsetX: AttackLungeX.Evaluate(norm) * facing,
                OffsetY: 0f),

            FighterAction.Skill1 or FighterAction.Skill2 or FighterAction.Skill3 or FighterAction.Skill4
                or FighterAction.TeamCombo or FighterAction.Ultimate or FighterAction.CounterFlash => new KeyframePose(
                FrameIndex: norm < 0.35f ? 3 : 2,
                ScaleX: AttackScaleX.Evaluate(norm) * 1.08f,
                ScaleY: AttackScaleY.Evaluate(norm) * 1.03f,
                Rotation: AttackRot.Evaluate(norm) * facing * 1.15f,
                OffsetX: AttackLungeX.Evaluate(norm) * facing * 1.15f,
                OffsetY: -5f * MathF.Sin(norm * MathF.PI)),

            FighterAction.Hurt or FighterAction.Launched or FighterAction.Knockdown => new KeyframePose(
                FrameIndex: 3,
                ScaleX: HurtScaleX.Evaluate(norm),
                ScaleY: 0.94f,
                Rotation: HurtRot.Evaluate(norm) * facing,
                OffsetX: -5f * facing,
                OffsetY: 0f),

            FighterAction.Dead => new KeyframePose(
                FrameIndex: 0,
                ScaleX: 1.12f,
                ScaleY: 0.34f,
                Rotation: -1.42f * facing,
                OffsetX: 0f,
                OffsetY: 14f),

            _ => new KeyframePose(
                FrameIndex: 0,
                ScaleX: IdleScaleX.Evaluate(animTime),
                ScaleY: IdleScaleY.Evaluate(animTime),
                Rotation: 0f,
                OffsetX: 0f,
                OffsetY: 0f)
        };
    }

    public static KeyframePose EvaluateEnemy(EnemyId id, FighterAction action, bool isFloating, float animTime, float actionTimer, float actionDuration, int facing)
    {
        float norm = actionDuration > 0.001f ? Math.Clamp(1f - actionTimer / actionDuration, 0f, 1f) : 0f;
        float floatBob = isFloating ? MathF.Sin(animTime * 4.2f) * 6f : 0f;

        // Geng Motor rides a real motorcycle: smooth suspension micro-vibration ONLY — ZERO pedestrian walking bob!
        if (id == EnemyId.GengMotor)
        {
            float engineVib = MathF.Sin(animTime * 42f) * 0.65f;
            if (action == FighterAction.LightAttack1)
                return new KeyframePose(0, 1.02f, 1.0f, 0f, 3f * facing, engineVib);
            if (action is FighterAction.Hurt or FighterAction.Launched or FighterAction.Knockdown)
                return new KeyframePose(0, 0.96f, 1.02f, -0.09f * facing, -4f * facing, 0f);
            return new KeyframePose(0, 1.0f, 1.0f, 0f, 0f, engineVib);
        }

        if (action == FighterAction.LightAttack1)
        {
            return new KeyframePose(
                FrameIndex: 1,
                ScaleX: AttackScaleX.Evaluate(norm),
                ScaleY: AttackScaleY.Evaluate(norm),
                Rotation: AttackRot.Evaluate(norm) * facing,
                OffsetX: AttackLungeX.Evaluate(norm) * facing,
                OffsetY: floatBob);
        }

        if (action is FighterAction.Hurt or FighterAction.Launched or FighterAction.Knockdown)
        {
            return new KeyframePose(
                FrameIndex: 0,
                ScaleX: HurtScaleX.Evaluate(norm),
                ScaleY: 0.92f,
                Rotation: HurtRot.Evaluate(norm) * facing,
                OffsetX: -5f * facing,
                OffsetY: floatBob);
        }

        if (action == FighterAction.Walk)
        {
            return new KeyframePose(
                FrameIndex: 0,
                ScaleX: WalkScaleX.Evaluate(animTime * 0.85f),
                ScaleY: WalkScaleY.Evaluate(animTime * 0.85f),
                Rotation: WalkLean.Evaluate(animTime * 0.85f) * facing,
                OffsetX: 0f,
                OffsetY: isFloating ? floatBob : EnemyWalkY.Evaluate(animTime * 0.9f));
        }

        return new KeyframePose(
            FrameIndex: 0,
            ScaleX: IdleScaleX.Evaluate(animTime),
            ScaleY: IdleScaleY.Evaluate(animTime),
            Rotation: 0f,
            OffsetX: 0f,
            OffsetY: floatBob);
    }

    public static KeyframePose EvaluateKalaNaga(int phase, FighterAction action, float animTime, float actionTimer, float actionDuration, int facing)
    {
        float norm = actionDuration > 0.001f ? Math.Clamp(1f - actionTimer / actionDuration, 0f, 1f) : 0f;
        int frame = phase switch
        {
            1 => action == FighterAction.LightAttack1 ? 1 : 0,
            2 => 2,
            _ => 3
        };

        float heave = MathF.Sin(animTime * (phase == 3 ? 4.8f : 3.0f));
        float scaleX = phase >= 2 ? 1f + heave * 0.035f : IdleScaleX.Evaluate(animTime);
        float scaleY = phase >= 2 ? 1f - heave * 0.035f : IdleScaleY.Evaluate(animTime);
        float offsetY = phase >= 2 ? heave * 5f - 3f : 0f;

        if (action == FighterAction.LightAttack1)
        {
            scaleX *= AttackScaleX.Evaluate(norm);
            scaleY *= AttackScaleY.Evaluate(norm);
        }

        return new KeyframePose(frame, scaleX, scaleY, (action == FighterAction.LightAttack1 ? AttackRot.Evaluate(norm) : heave * 0.03f) * facing,
            action == FighterAction.LightAttack1 ? AttackLungeX.Evaluate(norm) * facing : 0f, offsetY);
    }

    public static KeyframePose EvaluateMount(MountId id, float animTime, bool isMoving, int facing)
    {
        bool aerial = id is MountId.GarudaMuda or MountId.NagaLautSelatan;
        if (aerial)
        {
            int flap = ((int)(animTime * 4.8f)) % 2;
            float hover = MathF.Sin(animTime * 4.8f) * 6.5f;
            return new KeyframePose(flap, 1f + MathF.Sin(animTime * 4.8f) * 0.035f, 1f - MathF.Sin(animTime * 4.8f) * 0.035f,
                MathF.Cos(animTime * 4.8f) * 0.045f * facing, 0f, hover);
        }

        if (!isMoving)
            return new KeyframePose(0, IdleScaleX.Evaluate(animTime), IdleScaleY.Evaluate(animTime), 0f, 0f, 0f);

        return new KeyframePose(0,
            MountStrideScaleX.Evaluate(animTime),
            MountStrideScaleY.Evaluate(animTime),
            MountTilt.Evaluate(animTime) * facing,
            0f,
            MountGallopY.Evaluate(animTime));
    }

    public static KeyframePose EvaluateNpc(float animTime, bool isCheering)
    {
        if (isCheering)
        {
            return new KeyframePose(0,
                2f - NpcStretchY.Evaluate(animTime),
                NpcStretchY.Evaluate(animTime),
                MathF.Sin(animTime * 12f) * 0.06f,
                0f,
                NpcBounceY.Evaluate(animTime));
        }

        return new KeyframePose(0, IdleScaleX.Evaluate(animTime * 0.9f), IdleScaleY.Evaluate(animTime * 0.9f), 0f, 0f, 0f);
    }
}
