using System.Reflection;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

#nullable disable

namespace Vintagestory.ServerMods
{
    public class Core : ModSystem
	{
        ICoreAPI api;
        ICoreClientAPI capi;

        IShaderProgram prog;

        public override double ExecuteOrder()
        {
            return 0;
        }

        public override bool ShouldLoad(EnumAppSide side)
        {
            return true;
        }

        public override void StartPre(ICoreAPI api)
        {
            GameVersion.EnsureEqualVersionOrKillExecutable(api, System.Diagnostics.FileVersionInfo.GetVersionInfo(Assembly.GetExecutingAssembly().Location).FileVersion, GameVersion.OverallVersion, "VSEssentials");
        }


        public override void StartClientSide(ICoreClientAPI api)
        {
            api.RegisterEntityRendererClass("Item", typeof(EntityItemRenderer));
            api.RegisterEntityRendererClass("Dummy", typeof(EntityRendererInvisible));

            api.RegisterEntityRendererClass("Shape", typeof(EntityShapeRenderer));
            api.RegisterEntityRendererClass("PlayerShape", typeof(EntityPlayerShapeRenderer));


            api.Event.BlockTexturesLoaded += Event_BlockTexturesLoaded;

            capi = api;


        }

        private void Event_BlockTexturesLoaded()
        {
            capi.Event.ReloadShader += LoadShader;
            LoadShader();
        }

        public bool LoadShader()
        {
            prog = capi.Shader.NewShaderProgram();

            prog.VertexShader = capi.Shader.NewShader(EnumShaderType.VertexShader);
            prog.FragmentShader = capi.Shader.NewShader(EnumShaderType.FragmentShader);

            capi.Shader.RegisterFileShaderProgram("instanced", prog);

            return prog.Compile();
        }



        public override void Start(ICoreAPI api)
        {
            this.api = api;

            RegisterDefaultBlocks();
            RegisterDefaultBlockBehaviors();
            RegisterDefaultCropBehaviors();
            RegisterDefaultItems();
            RegisterDefaultEntities();
            RegisterDefaultEntityBehaviors();
            RegisterDefaultBlockEntities();

            api.RegisterCollectibleBehaviorClass("AnimationAuthoritative", typeof(CollectibleBehaviorAnimationAuthoritative));
            api.RegisterCollectibleBehaviorClass("DamageModes", typeof(CollectibleBehaviorDamageModes));
            api.RegisterCollectibleBehaviorClass("CloseRangeAttack", typeof(CollectibleBehaviorCloseRangeAttack));
            api.RegisterCollectibleBehaviorClass("ObbMeleeSweep", typeof(CollectibleBehaviorObbMeleeSweep));
            api.RegisterCollectibleBehaviorClass("HeldBag", typeof(CollectibleBehaviorHeldBag));
            api.RegisterCollectibleBehaviorClass("Throwable", typeof(CollectibleBehaviorThrowable));
            api.RegisterCollectibleBehaviorClass("Buffable", typeof(CollectibleBehaviorBuffable));
            api.RegisterCollectibleBehaviorClass("Quenchable", typeof(CollectibleBehaviorQuenchable));
        }

        public override void AssetsFinalize(ICoreAPI api)
        {
            // Wait until after tags have finished pre-loading. Here might not be the best place to do this.
            EntityBehaviorEntityStateTags.SetupTagIds(api);
        }

        private void RegisterDefaultBlocks()
        {
            api.RegisterBlockClass("BlockMultiblock", typeof(BlockMultiblock));
        }

        private void RegisterDefaultBlockBehaviors()
        {
            api.RegisterBlockBehaviorClass("Decor", typeof(BlockBehaviorDecor));
            api.RegisterBlockBehaviorClass("Multiblock", typeof(BlockBehaviorMultiblock));
            api.RegisterBlockBehaviorClass("TransformBreak", typeof(BlockBehaviorTransformBreak));
        }



        private void RegisterDefaultBlockEntities()
        {
            api.RegisterBlockEntityClass("ParticleEmitter", typeof(BlockEntityParticleEmitter));
            api.RegisterBlockEntityClass("Transient", typeof(BlockEntityTransient));
            api.RegisterBlockEntityClass("Generic", typeof(BlockEntityGeneric));
        }


        private void RegisterDefaultCropBehaviors()
        {

        }


        private void RegisterDefaultItems()
        {


        }







        private void RegisterDefaultEntities()
        {
            api.RegisterEntity("EntityBlockfalling", typeof(EntityBlockFalling));
            api.RegisterEntity("EntityThrownItem", typeof(EntityThrownItem));
            api.RegisterEntity("AbilityEntityProjectile", typeof(AbilityEntityProjectile));
        }


        private void RegisterDefaultEntityBehaviors()
        {
            api.RegisterEntityBehaviorClass("collectitems", typeof(EntityBehaviorCollectEntities));
            api.RegisterEntityBehaviorClass("health", typeof(EntityBehaviorHealth));
            api.RegisterEntityBehaviorClass("damagereactions", typeof(EntityBehaviorDamageReactions));
            api.RegisterEntityBehaviorClass("hitboxgroups", typeof(EntityBehaviorHitboxGroups));
            api.RegisterEntityBehaviorClass("hunger", typeof(EntityBehaviorHunger));
            api.RegisterEntityBehaviorClass("drunktyping", typeof(EntityBehaviorDrunkTyping));
            api.RegisterEntityBehaviorClass("breathe", typeof(EntityBehaviorBreathe));

            api.RegisterEntityBehaviorClass("playerphysics", typeof(EntityBehaviorPlayerPhysics));
            api.RegisterEntityBehaviorClass("controlledphysics", typeof(EntityBehaviorControlledPhysics));
            api.RegisterEntityBehaviorClass("kinematiccollider", typeof(EntityBehaviorKinematicCollider));

            api.RegisterEntityBehaviorClass("taskai", typeof(EntityBehaviorTaskAI));
            api.RegisterEntityBehaviorClass("interpolateposition", typeof(EntityBehaviorInterpolatePosition));
            api.RegisterEntityBehaviorClass("despawn", typeof(EntityBehaviorDespawn));

            api.RegisterEntityBehaviorClass("grow", typeof(EntityBehaviorGrow));
            api.RegisterEntityBehaviorClass("multiply", typeof(EntityBehaviorMultiply));
            api.RegisterEntityBehaviorClass("multiplybase", typeof(EntityBehaviorMultiplyBase));
            api.RegisterEntityBehaviorClass("gait", typeof(EntityBehaviorGait));
            api.RegisterEntityBehaviorClass("genetics", typeof(EntityBehaviorGenetics));

            api.RegisterEntityBehaviorClass("aimingaccuracy", typeof(EntityBehaviorAimingAccuracy));
            api.RegisterEntityBehaviorClass("emotionstates", typeof(EntityBehaviorEmotionStates));
            api.RegisterEntityBehaviorClass("repulseagents", typeof(EntityBehaviorRepulseAgents));
            api.RegisterEntityBehaviorClass("ellipsoidalrepulseagents", typeof(EntityBehaviorEllipsoidalRepulseAgents));
            api.RegisterEntityBehaviorClass("tiredness", typeof(EntityBehaviorTiredness));
            api.RegisterEntityBehaviorClass("nametag", typeof(EntityBehaviorNameTag));
            api.RegisterEntityBehaviorClass("placeblock", typeof(EntityBehaviorPlaceBlock));
            api.RegisterEntityBehaviorClass("deaddecay", typeof(EntityBehaviorDeadDecay));
            api.RegisterEntityBehaviorClass("floatupwhenstuck", typeof(EntityBehaviorFloatUpWhenStuck));
            api.RegisterEntityBehaviorClass("harvestable", typeof(EntityBehaviorHarvestable));
            api.RegisterEntityBehaviorClass("reviveondeath", typeof(EntityBehaviorReviveOnDeath));
            api.RegisterEntityBehaviorClass("animate",  typeof(EntityBehaviorAnimate));

            api.RegisterEntityBehaviorClass("mouthinventory", typeof(EntityBehaviorMouthInventory));
            api.RegisterEntityBehaviorClass("openablecontainer", typeof(EntityBehaviorOpenableContainer));

            api.RegisterEntityBehaviorClass("playerinventory", typeof(EntityBehaviorPlayerInventory));
            api.RegisterEntityBehaviorClass("entitystatetags", typeof(EntityBehaviorEntityStateTags));

            api.RegisterEntityBehaviorClass("abilities", typeof(EntityBehaviorAbilities));
            api.RegisterEntityBehaviorClass("timers", typeof(EntityBehaviorTimers));

            api.RegisterEntityBehaviorClass("sight", typeof(EntityBehaviorSight));
            api.RegisterEntityBehaviorClass("memory", typeof(EntityBehaviorMemory));
            api.RegisterEntityBehaviorClass("state-tree", typeof(EntityBehaviorStateTree));
            api.RegisterEntityBehaviorClass("states", typeof(EntityBehaviorStates));
            api.RegisterEntityBehaviorClass("visibility", typeof(EntityBehaviorVisibility));
        }
    }
}
