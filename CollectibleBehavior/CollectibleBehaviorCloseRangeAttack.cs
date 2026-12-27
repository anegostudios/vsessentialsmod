using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using System;

namespace Vintagestory.GameContent
{
    public class CollectibleBehaviorCloseRangeAttack(CollectibleObject collObj) : CollectibleBehavior(collObj), IHeldCloseRangeAttack
    {
        public float ActivationDistance { get; private set; }
        public string HeldTpHitAnimation { get; private set; } = null!;
        public string? CloseStanceAnimation { get; private set; }
        public float AttackPowerMultiplier { get; private set; }
        public float? KnockbackStrength { get; private set; }
        public EnumDamageType? DamageType { get; private set; }

        public override void Initialize(JsonObject properties)
        {
            base.Initialize(properties);

            ActivationDistance = properties["activationDistance"].AsFloat(0.75f);
            HeldTpHitAnimation = properties["heldTpHitAnimation"].AsString()
                ?? throw new InvalidOperationException($"{collObj.Code} uses the CloseRangeAttack behavior without heldTpHitAnimation.");
            CloseStanceAnimation = properties["closeStanceAnimation"].AsString();
            AttackPowerMultiplier = properties["attackPowerMultiplier"].AsFloat(1f);
            KnockbackStrength = properties["knockbackStrength"].AsObject<float?>();
            DamageType = properties["damageType"].AsObject<EnumDamageType?>();
        }

        public override float GetAttackPower(ItemStack itemStack, float attackPower, ref EnumHandling handling)
        {
            if (!itemStack.TempAttributes.GetBool(IHeldCloseRangeAttack.CommittedAttackAttribute)) return attackPower;

            handling = EnumHandling.Handled;
            return collObj.AttackPower * AttackPowerMultiplier;
        }
    }
}
