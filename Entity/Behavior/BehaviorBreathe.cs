using System;
using Vintagestory.API;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

#nullable disable

namespace Vintagestory.GameContent
{
    /// <summary>
    /// Makes entity receive damage from suffocation upon depleting its oxygen.
    /// <br/>Uses the "breathe" code
    /// </summary>
    /// <example><code lang="json">
    ///"behaviors": [
    /// {
    ///     "code": "breathe",
    ///     "maxoxygen": 40000,
    ///     "currentoxygen": 40000
    /// },
    ///],
    /// </code></example>
    [DocumentAsJson]
    [AddDocumentationProperty("asphyxiating", "Use this attribute on a block. Should an entity suffocate if inside of this block?", "System.Boolean", "Optional", "True", true)]
    public class EntityBehaviorBreathe : EntityBehavior
    {
        ITreeAttribute oxygenTree;

        private float oxygenCached = -1f;

        /// <summary>
        /// <!--<jsonalias>CurrentOxygen</jsonalias>-->
        /// The entity will have this much oxygen level (in milliseconds) upon spawn if this is set in JSON. Otherwise, this is the current oxygen level of the entity
        /// </summary>
        [DocumentAsJson("Optional", "MaxOxygen")]
        public float Oxygen
        {
            get { return oxygenCached = oxygenTree.GetFloat("currentoxygen"); }
            set {
                if (value != oxygenCached)
                {
                    oxygenCached = value;
                    oxygenTree.SetFloat("currentoxygen", value);
                    entity.WatchedAttributes.MarkPathDirty("oxygen");
                }

            }
        }

        private float maxOxygen;

        /// <summary>
        /// The maximum oxygen level the entity can have (in milliseconds)
        /// </summary>
        [DocumentAsJson("Optional", "40000")]
        public float MaxOxygen
        {
            get { return maxOxygen; }
            set { maxOxygen = value; oxygenTree.SetFloat("maxoxygen", value); entity.WatchedAttributes.MarkPathDirty("oxygen"); }
        }

        public bool HasAir
        {
            get { return oxygenTree.GetBool("hasair"); }
            set {
                bool prevValue = oxygenTree.GetBool("hasair");
                if (prevValue != value)
                {
                    oxygenTree.SetBool("hasair", value);
                    entity.WatchedAttributes.MarkPathDirty("oxygen");
                }
            }
        }

        // The padding that the collisionbox is adjusted by for suffocation damage.  Can be adjusted as necessary - don't set to exactly 0.
        Cuboidd tmp = new Cuboidd();
        float breathAccum = 0;
        float padding = 0.1f;
        Block suffocationSourceBlock;
        float damageAccum;


        public EntityBehaviorBreathe(Entity entity) : base(entity)
        {
        }

        public override void Initialize(EntityProperties properties, JsonObject typeAttributes)
        {
            base.Initialize(properties, typeAttributes);

            oxygenTree = entity.WatchedAttributes.GetTreeAttribute("oxygen");
            if (oxygenTree == null)
            {
                entity.WatchedAttributes.SetAttribute("oxygen", oxygenTree = new TreeAttribute());

                float maxoxy = 40000;
                if (entity is EntityPlayer) maxoxy = entity.World.Config.GetAsInt("lungCapacity", 40000);

                MaxOxygen = typeAttributes["maxoxygen"].AsFloat(maxoxy);
                Oxygen = typeAttributes["currentoxygen"].AsFloat(MaxOxygen);
                HasAir = true;
            }
            else maxOxygen = oxygenTree.GetFloat("maxoxygen");

            breathAccum = (float)entity.World.Rand.NextDouble();
        }

        public override void OnEntityRevive()
        {
            Oxygen = MaxOxygen;
        }

        public void Check()
        {
            maxOxygen = oxygenTree.GetFloat("maxoxygen");   // Periodically update this, it does not normally change unless a /player maxoxy command is used, but a mod could have changed this
            if (entity.World.Side == EnumAppSide.Client) return;

            bool nowHasAir = true;

            if (entity is EntityPlayer)
            {
                EntityPlayer plr = (EntityPlayer)entity;
                EnumGameMode mode = entity.World.PlayerByUid(plr.PlayerUID).WorldData.CurrentGameMode;
                if (mode == EnumGameMode.Creative || mode == EnumGameMode.Spectator)
                {
                    HasAir = true;
                    return;
                }
            }

            var ePos = entity.Pos;
            var eyeHeight = entity.Swimming ? entity.Properties.SwimmingEyeHeight : entity.Properties.EyeHeight;
            var eyeHeightMod1 = (ePos.Y + eyeHeight) % 1;

            BlockPos pos = new BlockPos(
                (int)(ePos.X + entity.LocalEyePos.X),
                (int)(ePos.Y + eyeHeight),
                (int)(ePos.Z + entity.LocalEyePos.Z),
                ePos.Dimension
            );

            Block block = entity.World.BlockAccessor.GetBlock(pos, BlockLayersAccess.FluidOrSolid);
            if (block.Attributes?["asphyxiating"].AsBool(true) != false)
            {
                Cuboidf[] collisionboxes = block.GetCollisionBoxes(entity.World.BlockAccessor, pos);

                Cuboidf box = new Cuboidf();
                if (collisionboxes != null)
                {
                    for (int i = 0; i < collisionboxes.Length; i++)
                    {
                        box.Set(collisionboxes[i]);
                        box.OmniGrowBy(-padding);
                        tmp.Set(pos.X + box.X1, pos.Y + box.Y1, pos.Z + box.Z1, pos.X + box.X2, pos.Y + box.Y2, pos.Z + box.Z2);
                        box.OmniGrowBy(padding);

                        if (tmp.Contains(ePos.X + entity.LocalEyePos.X, ePos.Y + entity.LocalEyePos.Y, ePos.Z + entity.LocalEyePos.Z))
                        {
                            Cuboidd EntitySuffocationBox = entity.SelectionBox.ToDouble();

                            if (tmp.Intersects(EntitySuffocationBox))
                            {
                                nowHasAir = false;
                                suffocationSourceBlock = block;
                                break;
                            }
                        }
                    }
                }
            }

            if (block.IsLiquid())
            {
                // Water blocks visually show as 1/8 block lower than solid ground. Allow breathing in that segment, relevant mainly for small animals.
                Block aboveblock = entity.World.BlockAccessor.GetBlockRaw((int)pos.X, (int)(pos.InternalY + 1), (int)pos.Z, BlockLayersAccess.Fluid);
                float waterLevel = block.LiquidLevel / 8f + (aboveblock.IsLiquid() ? 9 / 8f : 0);

                nowHasAir = waterLevel <= eyeHeightMod1;
            }

            HasAir = nowHasAir;
        }


        public override void OnGameTick(float deltaTime)
        {
            if (entity.State == EnumEntityState.Inactive)
            {
                return;
            }

            if (!HasAir)
            {
                float oxygen = Math.Max(0, Oxygen - deltaTime * 1000);
                Oxygen = oxygen;

                if (oxygen <= 0 && entity.World.Side == EnumAppSide.Server)
                {
                    damageAccum += deltaTime;
                    if (damageAccum > 0.75)
                    {
                        damageAccum = 0;
                        DamageSource dmgsrc = new DamageSource() { Source = EnumDamageSource.Block, SourceBlock = suffocationSourceBlock, Type = EnumDamageType.Suffocation };
                        entity.ReceiveDamage(dmgsrc, 0.5f);
                    }
                }
            } else
            {
                if (Oxygen < maxOxygen)        // rarely true
                {
                    Oxygen = Math.Min(maxOxygen, Oxygen + deltaTime * 10000);
                }
            }

            base.OnGameTick(deltaTime);

            breathAccum += deltaTime;

            if (breathAccum > 1)
            {
                breathAccum = 0;
                Check();
            }
        }

        public override string PropertyName()
        {
            return "breathe";
        }
    }
}
