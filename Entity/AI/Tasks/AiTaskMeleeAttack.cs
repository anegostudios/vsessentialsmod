using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

#nullable disable

namespace Vintagestory.GameContent
{
    public interface IMeleeAttackListener
    {
        void DidAttack(Entity targetEntity);
    }

    public class AiTaskMeleeAttack : AiTaskBaseTargetable
    {
        protected long lastCheckOrAttackMs;
        protected float damage = 2f;
        protected float knockbackStrength = 1f;

        protected float minDist = 1.5f;
        protected float minVerDist = 1f;
        protected float attackAngleRangeDeg = 20f;

        protected bool damageInflicted = false;

        protected int attackDurationMs = 1500;
        protected int damagePlayerAtMs = 500;



        [Obsolete("Use searchRange instead")]
        // This was never read from json, so no need for backwards compatibility
        protected float attackRange
        {
            get => searchRange;
            set => searchRange = value;
        }

        public EnumDamageType damageType = EnumDamageType.BluntAttack;
        public int damageTier = 0;
        protected bool turnToTarget = true;

        public AiTaskMeleeAttack(EntityAgent entity, JsonObject taskConfig, JsonObject aiConfig) : base(entity, taskConfig, aiConfig)
        {
            this.damage = taskConfig["damage"].AsFloat(2);
            this.knockbackStrength = taskConfig["knockbackStrength"].AsFloat(GameMath.Sqrt(damage / 4f));
            this.attackAngleRangeDeg = taskConfig["attackAngleRangeDeg"].AsFloat(20);
            this.attackDurationMs = taskConfig["attackDurationMs"].AsInt(1500);
            this.damagePlayerAtMs = taskConfig["damagePlayerAtMs"].AsInt(1000);
            this.minDist = taskConfig["minDist"].AsFloat(2f);
            this.minVerDist = taskConfig["minVerDist"].AsFloat(1f);

            string strdt = taskConfig["damageType"].AsString();
            if (strdt != null)
            {
                this.damageType = (EnumDamageType)Enum.Parse(typeof(EnumDamageType), strdt, true);
            }
            this.damageTier = taskConfig["damageTier"].AsInt(0);

            ITreeAttribute tree = entity.WatchedAttributes.GetTreeAttribute("extraInfoText");
            tree.SetString("dmgTier", Lang.Get("Damage tier: {0}", damageTier));
        }

        protected override void SetDefaultValues()
        {
            base.SetDefaultValues();
            searchRange = 3f;
        }

        public override bool ShouldExecute()
        {
            long elapsedMs = entity.World.ElapsedMilliseconds;
            if (elapsedMs - lastCheckOrAttackMs < attackDurationMs || cooldownUntilMs > elapsedMs)
            {
                return false;
            }

            if (!PreconditionsSatisfied()) return false;

            int generation = GetOwnGeneration();
            bool fullyTamed = generation >= tamingGenerations;

            float fearReductionFactor = Math.Max(0f, (tamingGenerations - generation) / tamingGenerations);
            if (WhenInEmotionStates != null) fearReductionFactor = 1;

            if (fearReductionFactor <= 0) return false;

            if (entity.World.ElapsedMilliseconds - attackedByEntityMs > 30000)
            {
                attackedByEntity = null;
            }
            if (ShouldRetaliateForRange(15) && hasDirectContact(attackedByEntity, minDist, minVerDist))
            {
                targetEntity = attackedByEntity;
            }
            else
            {

                Vec3d pos = entity.Pos.XYZ.Add(0, entity.SelectionBox.Y2 / 2, 0).Ahead(entity.SelectionBox.XSize / 2, 0, entity.Pos.Yaw);
                
                Entity[] entities = entity.World.GetEntitiesAround(pos,minDist,minVerDist);
                
                Entity nearest = null;
                foreach(Entity e in entities){
                    if (e==entity){continue;}
                    if (fullyTamed && (isNonAttackingPlayer(e) || entity.ToleratesDamageFrom(attackedByEntity))){continue;}
                    if (!IsTargetableEntity(e, 15) && !hasDirectContact(e,minDist,minVerDist)){continue;}
                    
                    if(nearest==null){
                        nearest=e;
                    }else if(nearest.Pos.DistanceTo(entity.Pos)>e.Pos.DistanceTo(entity.Pos)){
                        nearest=e;
                    }
                }
                
                if(nearest!=null && !hasDirectContact(nearest,minDist,minVerDist)){
                    return false;
                }
                
                targetEntity=nearest;
            }

            lastCheckOrAttackMs = entity.World.ElapsedMilliseconds;
            damageInflicted = false;

            return targetEntity != null;
        }


        float curTurnRadPerSec;
        bool didStartAnim;

        public override void StartExecute()
        {
            didStartAnim = false;
            curTurnRadPerSec = entity.GetBehavior<EntityBehaviorTaskAI>().PathTraverser.curTurnRadPerSec;

            if (!turnToTarget) base.StartExecute();
        }

        public override bool ContinueExecute(float dt)
        {
            //Check if time is still valid for task.
            if (!IsInValidDayTimeHours(false)) return false;

            EntityPos own = entity.Pos;
            EntityPos his = targetEntity.Pos;
            if (own.Dimension != his.Dimension) return false;   // One or other changed dimension, no further attack processing

            bool correctYaw = true;

            if (turnToTarget)
            {
                float desiredYaw = (float)Math.Atan2(his.X - own.X, his.Z - own.Z);
                float yawDist = GameMath.AngleRadDistance(entity.Pos.Yaw, desiredYaw);
                entity.Pos.Yaw += GameMath.Clamp(yawDist, -curTurnRadPerSec * dt * GlobalConstants.OverallSpeedMultiplier, curTurnRadPerSec * dt * GlobalConstants.OverallSpeedMultiplier);
                entity.Pos.Yaw = entity.Pos.Yaw % GameMath.TWOPI;

                correctYaw = Math.Abs(yawDist) < attackAngleRangeDeg * GameMath.DEG2RAD;

                if (correctYaw && !didStartAnim)
                {
                    didStartAnim = true;
                    base.StartExecute();
                }
            }

            if (lastCheckOrAttackMs + damagePlayerAtMs > entity.World.ElapsedMilliseconds) return true;

            if (!damageInflicted && correctYaw)
            {
                attackTarget();
                damageInflicted = true;
            }

            if (lastCheckOrAttackMs + attackDurationMs > entity.World.ElapsedMilliseconds) return true;
            return false;
        }


        protected virtual void attackTarget()
        {
            if (!hasDirectContact(targetEntity, minDist, minVerDist)) return;

            bool alive = targetEntity.Alive;

            targetEntity.ReceiveDamage(
                new DamageSource()
                {
                    Source = EnumDamageSource.Entity,
                    SourceEntity = entity,
                    Type = damageType,
                    DamageTier = damageTier,
                    KnockbackStrength = knockbackStrength
                },
                damage * GlobalConstants.CreatureDamageModifier
            );

            if (entity is IMeleeAttackListener imal)
            {
                imal.DidAttack(targetEntity);
            }

            if (alive && !targetEntity.Alive)
            {
                if (!(targetEntity is EntityPlayer)) entity.WatchedAttributes.SetDouble("lastMealEatenTotalHours", entity.World.Calendar.TotalHours);
                bhEmo?.TryTriggerState("saturated", targetEntity.EntityId);
            }
        }
    }
}
