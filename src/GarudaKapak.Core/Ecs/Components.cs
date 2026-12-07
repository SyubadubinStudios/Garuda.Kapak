using System.Numerics;
using Blitz.Net.Ecs;
using Blitz.Net.Mathematics;
using GarudaKapak.Core.Data;

namespace GarudaKapak.Core.Ecs;

public struct Transform25D
{
    public float X;
    public float Z; // Depth lane on ground (185..325)
    public float Y; // Height above ground (>= 0)
    public int Facing; // +1 right, -1 left
    public float Scale;
}

public struct Velocity25D
{
    public float Vx;
    public float Vz;
    public float Vy;
}

public struct FighterVitals
{
    public float Hp;
    public float MaxHp;
    public float DisplayHp; // Smoothly lagging HUD drain bar
    public float Mp;
    public float MaxMp;
    public float Shield;
    public float UltimateGauge; // 0..100
    public float Attack;
    public float Defense;
    public float MoveSpeed;
    public float JumpForce;
    public float AttackSpeed;
    public float CritChance;
    public float Lifesteal;
}

public struct FighterCombatState
{
    public FighterAction Action;
    public float ActionTimer;
    public float ActionDuration;
    public float AnimTime;
    public int ComboStep;
    public float ComboWindowTimer;
    public bool AttackHitApplied;
    public float InvincibleTimer;
    public float ParryWindowTimer;
    public float HitFlashTimer;
    public float StunTimer;
    public float DashCooldown;
    public float SkillCd1;
    public float SkillCd2;
    public float SkillCd3;
    public float SkillCd4;
    public int ActiveSkillSlot;
    public Entity GrabbedEntity;
    public Entity MountedEntity;
    public bool IsBeingGrabbed;
    public bool HasSuperArmor;
    public int AirAttackCount;
}

public struct HeroComponent
{
    public HeroId HeroId;
    public int PlayerSlot; // 0 = P1, 1..3 = Allies / Co-op players
    public bool IsPlayerControlled;
    public bool IsRemoteNetworkPlayer;
    public int Level;
    public int KillCount;
    public float ReviveTimer;
}

public struct EnemyComponent
{
    public EnemyId EnemyId;
    public EnemyCategory Category;
    public EnemyAiPattern AiPattern;
    public bool IsBoss;
    public bool IsEliteGolden; // New Game Plus aura
    public int BossPhase; // 1, 2, or 3 for Maharaja Kala Naga
    public float AiThinkTimer;
    public float AttackCooldown;
    public float DesiredOffsetX;
    public float DesiredOffsetZ;
    public float SpecialTimer;
    public bool HasTransformedPhase2;
    public bool HasTransformedPhase3;
}

public struct MountComponent
{
    public MountId MountId;
    public float Hp;
    public float MaxHp;
    public Entity Rider;
    public float AttackCooldown;
    public float AnimTime;
    public float BobOffset;
}

public struct ProjectileComponent
{
    public bool FromHero;
    public Entity Owner;
    public float Damage;
    public float KnockbackX;
    public float LaunchY;
    public float Radius;
    public float Life;
    public float MaxLife;
    public Color Color;
    public Color CoreColor;
    public bool Piercing;
    public int VisualKind; // 0=orb, 1=slash wave, 2=axe spin, 3=book, 4=laser, 5=venom, 6=meteor, 7=feather
}

public struct PickupComponent
{
    public PickupKind Kind;
    public float Value;
    public float Life;
    public float BobPhase;
}

public enum NpcKind
{
    AbangBakso = 0,
    MbahGuru = 1,
    MbokJamu = 2,
    WargaPelajar = 3
}

public struct NpcComponent
{
    public NpcKind Kind;
    public float AnimTime;
    public float CheerTimer;
    public float GiftCooldown;
    public bool HasGiftedWave;
    public string? ShoutText;
}

public struct DestructiblePropComponent
{
    public PropKind Kind;
    public float Hp;
    public float MaxHp;
    public float HitFlash;
    public bool ExplodesOnBreak;
}

// Lightweight pooled struct VFX (no heap allocation per hit!)
public struct SlashArcVfx
{
    public float X, Z, Y;
    public int Facing;
    public float Radius;
    public float StartAngle;
    public float SweepAngle;
    public float Life;
    public float MaxLife;
    public Color Color;
    public Color CoreColor;
    public bool IsCircular;
}

public struct ImpactFlareVfx
{
    public float X, Y;
    public float Radius;
    public float Angle;
    public float Life;
    public float MaxLife;
    public Color Color;
    public Color CoreColor;
}

public struct DustPuffVfx
{
    public float X, Z, Y;
    public float Vx, Vy;
    public float Size;
    public float Life;
    public float MaxLife;
    public Color Color;
}

public struct EnergyBoltVfx
{
    public float X1, Y1, X2, Y2;
    public float Life;
    public float MaxLife;
    public Color Color;
}

public struct AfterimageVfx
{
    public float X, Z, Y;
    public int Facing;
    public HeroId HeroId;
    public int FrameIndex;
    public float Life;
    public float MaxLife;
    public Color Tint;
}

public struct DamagePopupVfx
{
    public float X, Y;
    public float Vy;
    public int Amount;
    public bool IsCrit;
    public bool IsHeal;
    public bool IsCounter;
    public string? CustomTag;
    public float Life;
    public float MaxLife;
    public Color Color;
}

public struct ShockwaveVfx
{
    public float X, Z;
    public float Radius;
    public float MaxRadius;
    public float Life;
    public float MaxLife;
    public Color Color;
}

public struct MeteorHazardVfx
{
    public float TargetX, TargetZ;
    public float CurrentY;
    public float FallSpeed;
    public float Radius;
    public float Damage;
    public bool Impacted;
    public float AftermathTimer;
}

public struct PlayerInputSnapshot
{
    public float MoveX;
    public float MoveZ;
    public bool JumpPressed;
    public bool LightPressed;
    public bool HeavyPressed;
    public bool DashParryPressed;
    public bool GrabMountPressed;
    public bool Skill1Pressed;
    public bool Skill2Pressed;
    public bool Skill3Pressed;
    public bool Skill4Pressed;
    public bool TeamComboPressed;
    public bool UltimatePressed;
}
