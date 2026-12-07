using Blitz.Net.Animation;
using GarudaKapak.Core.Data;

namespace GarudaKapak.Core.World;

/// <summary>
/// Evaluated pose returned by the Keyframe Animation Rig:
/// selects the active hand-painted Rodin sprite keyframe PLUS smooth eased squash/stretch,
/// tilt rotation, and positional offset curves.
/// </summary>
public readonly record struct KeyframePose(
    int FrameIndex,
    float ScaleX,
    float ScaleY,
    float Rotation,
    float OffsetX,
    float OffsetY);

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
/// Drives expressive breathing, run gallop squash/stretch, attack anticipation &amp; follow-through,
/// aerial jump arcs, mount wing/gallop cycles, 3-phase Kala Naga boss animations, and cheering NPCs.
/// </summary>
public static class KeyframeAnimator
{
    // --- HERO IDLE (Breathing cadence) ---
    private static readonly FloatCurve IdleScaleX = new(true,
        new(0.00f, 1.00f, Ease.InOutSine), new(0.55f, 1.035f, Ease.InOutSine), new(1.10f, 1.00f, Ease.InOutSine));
    private static readonly FloatCurve IdleScaleY = new(true,
        new(0.00f, 1.00f, Ease.InOutSine), new(0.55f, 0.965f, Ease.InOutSine), new(1.10f, 1.00f, Ease.InOutSine));

    // --- RUN / WALK CYCLE (Dynamic stride bounce + forward lean) ---
    private static readonly FloatCurve WalkOffsetY = new(true,
        new(0.00f, 0f, Ease.OutQuad), new(0.14f, -7.5f, Ease.InCubic), new(0.28f, 0f, Ease.OutQuad),
        new(0.42f, -6.5f, Ease.InCubic), new(0.56f, 0f, Ease.Linear));
    private static readonly FloatCurve WalkScaleX = new(true,
        new(0.00f, 1.06f, Ease.OutQuad), new(0.14f, 0.94f, Ease.InOutSine), new(0.28f, 1.07f, Ease.OutQuad),
        new(0.42f, 0.95f, Ease.InOutSine), new(0.56f, 1.06f, Ease.Linear));
    private static readonly FloatCurve WalkScaleY = new(true,
        new(0.00f, 0.94f, Ease.OutQuad), new(0.14f, 1.07f, Ease.InOutSine), new(0.28f, 0.93f, Ease.OutQuad),
        new(0.42f, 1.06f, Ease.InOutSine), new(0.56f, 0.94f, Ease.Linear));
    private static readonly FloatCurve WalkLean = new(true,
        new(0.00f, 0.05f, Ease.InOutSine), new(0.28f, 0.11f, Ease.InOutSine), new(0.56f, 0.05f, Ease.InOutSine));

    // --- ATTACK ANTICIPATION -> STRIKE POP -> FOLLOW THROUGH (normalized 0..1) ---
    private static readonly FloatCurve AttackScaleX = new(false,
        new(0.00f, 0.88f, Ease.OutQuad), new(0.22f, 1.24f, Ease.OutBack), new(0.65f, 1.06f, Ease.OutCubic), new(1.00f, 1.00f, Ease.Linear));
    private static readonly FloatCurve AttackScaleY = new(false,
        new(0.00f, 1.12f, Ease.OutQuad), new(0.22f, 0.88f, Ease.OutBack), new(0.65f, 0.98f, Ease.OutCubic), new(1.00f, 1.00f, Ease.Linear));
    private static readonly FloatCurve AttackLungeX = new(false,
        new(0.00f, -6f, Ease.OutQuad), new(0.24f, 14f, Ease.OutCubic), new(0.70f, 6f, Ease.OutQuad), new(1.00f, 0f, Ease.Linear));
    private static readonly FloatCurve AttackRot = new(false,
        new(0.00f, -0.14f, Ease.OutQuad), new(0.24f, 0.16f, Ease.OutBack), new(0.75f, 0.04f, Ease.OutQuad), new(1.00f, 0f, Ease.Linear));

    // --- HURT / KNOCKBACK RECOIL ---
    private static readonly FloatCurve HurtScaleX = new(false,
        new(0.00f, 0.82f, Ease.OutQuad), new(0.35f, 1.10f, Ease.OutCubic), new(1.00f, 1.00f, Ease.Linear));
    private static readonly FloatCurve HurtRot = new(false,
        new(0.00f, -0.26f, Ease.OutCubic), new(1.00f, 0f, Ease.Linear));

    // --- NPC CHEER BOUNCE ---
    private static readonly FloatCurve NpcBounceY = new(true,
        new(0.00f, 0f, Ease.OutQuad), new(0.18f, -11f, Ease.InCubic), new(0.36f, 0f, Ease.OutQuad), new(0.62f, 0f, Ease.Linear));
    private static readonly FloatCurve NpcStretchY = new(true,
        new(0.00f, 0.91f, Ease.OutQuad), new(0.18f, 1.11f, Ease.InCubic), new(0.36f, 0.90f, Ease.OutQuad), new(0.62f, 1.00f, Ease.Linear));

    // --- MOUNT GALLOP / HOVER ---
    private static readonly FloatCurve MountGallopY = new(true,
        new(0.00f, 0f, Ease.OutQuad), new(0.16f, -9f, Ease.InOutSine), new(0.34f, 0f, Ease.OutQuad));
    private static readonly FloatCurve MountTilt = new(true,
        new(0.00f, -0.07f, Ease.InOutSine), new(0.17f, 0.08f, Ease.InOutSine), new(0.34f, -0.07f, Ease.InOutSine));

    public static KeyframePose EvaluateHero(FighterAction action, float animTime, float actionTimer, float actionDuration, int facing)
    {
        float norm = actionDuration > 0.001f ? Math.Clamp(1f - actionTimer / actionDuration, 0f, 1f) : 0f;

        return action switch
        {
            FighterAction.Walk => new KeyframePose(
                FrameIndex: ((int)(animTime * 8.5f) % 2 == 0) ? 1 : 0,
                ScaleX: WalkScaleX.Evaluate(animTime),
                ScaleY: WalkScaleY.Evaluate(animTime),
                Rotation: WalkLean.Evaluate(animTime) * facing,
                OffsetX: 0f,
                OffsetY: WalkOffsetY.Evaluate(animTime)),

            FighterAction.Dash => new KeyframePose(
                FrameIndex: 1,
                ScaleX: 1.24f,
                ScaleY: 0.84f,
                Rotation: 0.22f * facing,
                OffsetX: 6f * facing,
                OffsetY: -4f),

            FighterAction.Jump => new KeyframePose(
                FrameIndex: 3,
                ScaleX: 0.94f,
                ScaleY: 1.08f,
                Rotation: 0.06f * facing,
                OffsetX: 0f,
                OffsetY: 0f),

            FighterAction.AirAttack => new KeyframePose(
                FrameIndex: norm < 0.45f ? 3 : 2,
                ScaleX: AttackScaleX.Evaluate(norm) * 1.06f,
                ScaleY: AttackScaleY.Evaluate(norm),
                Rotation: AttackRot.Evaluate(norm) * facing * 1.4f,
                OffsetX: AttackLungeX.Evaluate(norm) * facing,
                OffsetY: -4f),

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
                ScaleX: AttackScaleX.Evaluate(norm) * 1.12f,
                ScaleY: AttackScaleY.Evaluate(norm) * 1.05f,
                Rotation: AttackRot.Evaluate(norm) * facing * 1.2f,
                OffsetX: AttackLungeX.Evaluate(norm) * facing * 1.2f,
                OffsetY: -6f * MathF.Sin(norm * MathF.PI)),

            FighterAction.Hurt or FighterAction.Launched or FighterAction.Knockdown => new KeyframePose(
                FrameIndex: 3,
                ScaleX: HurtScaleX.Evaluate(norm),
                ScaleY: 0.92f,
                Rotation: HurtRot.Evaluate(norm) * facing,
                OffsetX: -5f * facing,
                OffsetY: 0f),

            FighterAction.Dead => new KeyframePose(
                FrameIndex: 0,
                ScaleX: 1.15f,
                ScaleY: 0.32f,
                Rotation: -1.45f * facing,
                OffsetX: 0f,
                OffsetY: 16f),

            _ => new KeyframePose(
                FrameIndex: 0,
                ScaleX: IdleScaleX.Evaluate(animTime),
                ScaleY: IdleScaleY.Evaluate(animTime),
                Rotation: 0f,
                OffsetX: 0f,
                OffsetY: 0f)
        };
    }

    public static KeyframePose EvaluateEnemy(FighterAction action, bool isFloating, float animTime, float actionTimer, float actionDuration, int facing)
    {
        float norm = actionDuration > 0.001f ? Math.Clamp(1f - actionTimer / actionDuration, 0f, 1f) : 0f;
        float floatBob = isFloating ? MathF.Sin(animTime * 4.5f) * 7f : 0f;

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
                ScaleY: 0.90f,
                Rotation: HurtRot.Evaluate(norm) * facing,
                OffsetX: -6f * facing,
                OffsetY: floatBob);
        }

        if (action == FighterAction.Walk)
        {
            return new KeyframePose(
                FrameIndex: 0,
                ScaleX: WalkScaleX.Evaluate(animTime * 0.9f),
                ScaleY: WalkScaleY.Evaluate(animTime * 0.9f),
                Rotation: WalkLean.Evaluate(animTime * 0.9f) * facing,
                OffsetX: 0f,
                OffsetY: isFloating ? floatBob : WalkOffsetY.Evaluate(animTime * 0.9f) * 0.7f);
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

        float heave = MathF.Sin(animTime * (phase == 3 ? 5.2f : 3.2f));
        float scaleX = phase >= 2 ? 1f + heave * 0.045f : IdleScaleX.Evaluate(animTime);
        float scaleY = phase >= 2 ? 1f - heave * 0.045f : IdleScaleY.Evaluate(animTime);
        float offsetY = phase >= 2 ? heave * 6f - 4f : 0f;

        if (action == FighterAction.LightAttack1)
        {
            scaleX *= AttackScaleX.Evaluate(norm);
            scaleY *= AttackScaleY.Evaluate(norm);
        }

        return new KeyframePose(frame, scaleX, scaleY, (action == FighterAction.LightAttack1 ? AttackRot.Evaluate(norm) : heave * 0.04f) * facing,
            action == FighterAction.LightAttack1 ? AttackLungeX.Evaluate(norm) * facing : 0f, offsetY);
    }

    public static KeyframePose EvaluateMount(MountId id, float animTime, bool isMoving, int facing)
    {
        bool aerial = id is MountId.GarudaMuda or MountId.NagaLautSelatan;
        if (aerial)
        {
            int flap = ((int)(animTime * 5.5f)) % 2;
            float hover = MathF.Sin(animTime * 5.5f) * 7f;
            return new KeyframePose(flap, 1f + MathF.Sin(animTime * 5.5f) * 0.05f, 1f - MathF.Sin(animTime * 5.5f) * 0.05f,
                MathF.Cos(animTime * 5.5f) * 0.06f * facing, 0f, hover);
        }

        if (!isMoving)
            return new KeyframePose(0, IdleScaleX.Evaluate(animTime), IdleScaleY.Evaluate(animTime), 0f, 0f, 0f);

        return new KeyframePose(0,
            WalkScaleX.Evaluate(animTime * 1.15f),
            WalkScaleY.Evaluate(animTime * 1.15f),
            MountTilt.Evaluate(animTime * 1.15f) * facing,
            0f,
            MountGallopY.Evaluate(animTime * 1.15f));
    }

    public static KeyframePose EvaluateNpc(float animTime, bool isCheering)
    {
        if (isCheering)
        {
            return new KeyframePose(0,
                2f - NpcStretchY.Evaluate(animTime),
                NpcStretchY.Evaluate(animTime),
                MathF.Sin(animTime * 14f) * 0.08f,
                0f,
                NpcBounceY.Evaluate(animTime));
        }

        return new KeyframePose(0, IdleScaleX.Evaluate(animTime * 0.9f), IdleScaleY.Evaluate(animTime * 0.9f), 0f, 0f, 0f);
    }
}
