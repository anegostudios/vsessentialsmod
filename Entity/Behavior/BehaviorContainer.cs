using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Vintagestory.API;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Util;

#nullable disable

namespace Vintagestory.GameContent
{
    /// <summary>
    /// Specifies a parent shape element to attach model to.
    /// <br/>Optionally, you can also define a custom transform that is applied relative to the parent element
    /// </summary>
    [DocumentAsJson]
    public class StepParentElementTo : ModelTransform
    {
        /// <summary>
        /// The name of the parent shape element to attach model to.
        /// </summary>
        [DocumentAsJson("Required")]
        [JsonProperty]
        public string ElementName;
    }

#nullable enable
    public interface IAttachableShapeTextures
    {
        /// <summary>
        /// Unlike <see cref="IAttachableToEntity.CollectTextures"/> texture codes should not be prefixed
        /// </summary>
        /// <param name="stack"></param>
        /// <param name="texturesByCode"></param>
        void CollectTextures(ItemStack stack, out Dictionary<string, CompositeTexture>? texturesByCode);
    }


    public interface IAttachableToEntity
    {
        bool IsAttachable(Entity toEntity, ItemStack itemStack);

        /// <summary>
        /// Add textures necessary to correctly tesselate this attachable. Be aware, if you put stuff in intoDict, you must prefix it correctly
        /// </summary>
        void CollectTextures(ItemStack stack, Shape shape, string texturePrefixCode, Dictionary<string, CompositeTexture> intoDict);
        string? GetCategoryCode(ItemStack stack);
        CompositeShape? GetAttachedShape(ItemStack stack, Entity? onentity, string slotCode);
        string[]? GetDisableElements(ItemStack stack);
        string[]? GetKeepElements(ItemStack stack);

        /// <summary>
        /// Not a texture prefix code, but prefix used for shape elements and texture codes when shape is attached to another shape
        /// </summary>
        string? GetTexturePrefixCode(ItemStack stack);

        int RequiresBehindSlots { get; set; }

        public static IAttachableToEntity? FromCollectible(CollectibleObject cobj)
        {
            var iate = cobj.GetCollectibleInterface<IAttachableToEntity>();
            if (iate != null) return iate;
            return FromAttributes(cobj);
        }

        public static IAttachableToEntity? FromAttributes(CollectibleObject cobj)
        {
            var iattr = cobj.Attributes?["attachableToEntity"].AsObject<AttributeAttachableToEntity>(null, cobj.Code.Domain);
            if (iattr == null && cobj.Attributes?["wearableAttachment"].Exists == true)
            {
                return new AttributeAttachableToEntity()
                {
                    CategoryCode = cobj.Attributes?["clothescategory"]?.AsString() ?? cobj.Attributes?["attachableToEntity"]["categoryCode"]?.AsString() ?? "",
                    KeepElements = cobj.Attributes?["keepElements"].AsArray<string>()?.OfType<string>().ToArray(),
                    DisableElements = cobj.Attributes?["disableElements"].AsArray<string>()?.OfType<string>().ToArray()
                };
            }

            return iattr;
        }

        public static void CollectTexturesFromCollectible(ItemStack stack, string texturePrefixCode, Shape gearShape, Dictionary<string, CompositeTexture> intoDict)
        {
            gearShape.Textures ??= [];

            IDictionary<string, CompositeTexture>? collectibleDict = stack.Class == EnumItemClass.Block ? stack.Block.Textures : stack.Item.Textures;
            if (collectibleDict != null)
            {
                foreach ((string code, CompositeTexture texture) in collectibleDict)
                {
                    gearShape.Textures[code] = texture.Baked.BakedName;
                }
            }

            if (stack.Collectible.GetCollectibleInterface<IAttachableShapeTextures>() is IAttachableShapeTextures attachableTexturesProvider)
            {
                attachableTexturesProvider.CollectTextures(stack, out Dictionary<string, CompositeTexture>? attachedShapeTextures);
                if (attachedShapeTextures != null)
                {
                    foreach ((string code, CompositeTexture texture) in attachedShapeTextures)
                    {
                        intoDict[texturePrefixCode + code] = texture;
                    }
                }
            }
        }
    }

    public interface ILayeredAttachableToEntity : IAttachableToEntity
    {
        CompositeShape GetAttachedShape(ItemStack stack, Entity? forEntity, string slotCode, string? layer);

        IDictionary<string, CompositeTexture> GetAttachedTextures(ItemStack stack, Entity? forEntity, string slotCode, string? layer);
    }

#nullable disable
    /// <summary>
    /// A type of entity behavior that can be used to hold an inventory.
    /// This is not a usable entity behavior, but other entity behaviors may used this.
    /// </summary>
    [DocumentAsJson]
    public abstract class EntityBehaviorContainer : EntityBehavior
    {
        protected ICoreAPI Api;
        public abstract InventoryBase Inventory { get; }
        public abstract string InventoryClassName { get; }

        InWorldContainer container;
        public bool hideClothing;
        bool eventRegistered;

        /// <summary>
        /// Should the contents of this container be dropped on death?
        /// </summary>
        [DocumentAsJson("Optional", "False")]
        bool dropContentsOnDeath;

        protected EntityBehaviorContainer(Entity entity) : base(entity)
        {
            container = new InWorldContainer(() => Inventory, InventoryClassName);
        }

        public override bool TryEarlyLoadCollectibleMappings(IWorldAccessor worldForCollectibleResolve, Dictionary<int, AssetLocation> oldBlockIdMapping, Dictionary<int, AssetLocation> oldItemIdMapping, bool resolveImports, EntityProperties entityProperties, JsonObject behaviorConfig)
        {
            // Note: We do not need to call storeInv() after OnLoadCollectibleMappings.
            //
            // - The modified ItemStack already exists in the entity’s WatchedAttributes as instance and not serialized
            // - When a partial chunk is unloaded, it will be saved correctly through the entity’s WatchedAttributes
            //   when the unloaded chunk calls ToBytes on the entity.
            // - For a fully generated chunk, when the inventory is initialized,
            //   it will automatically read the remapped value from the same ItemStack when the new inventory is set up
            OnLoadCollectibleMappings(worldForCollectibleResolve, oldBlockIdMapping, oldItemIdMapping, resolveImports);
            return true;
        }

        public override bool ShouldEarlyLoadCollectibleMappings()
        {
            return true;
        }

        public override void Initialize(EntityProperties properties, JsonObject attributes)
        {
            Api = entity.World.Api;
            container.Init(Api, () => entity.Pos.AsBlockPos, () => entity.WatchedAttributes.MarkPathDirty(InventoryClassName));

            if (Api.Side == EnumAppSide.Client)
            {
                entity.WatchedAttributes.RegisterModifiedListener(InventoryClassName, inventoryModified);
            }

            dropContentsOnDeath = attributes?.IsTrue("dropContentsOnDeath") == true;
        }

        private void inventoryModified()
        {
            loadInv();
            entity.MarkShapeModified();
        }

        public override void OnGameTick(float deltaTime)
        {
            if (!eventRegistered && Inventory != null)
            {
                eventRegistered = true;
                Inventory.SlotModified += Inventory_SlotModified;
            }
        }

        public override void OnEntityDespawn(EntityDespawnData despawn)
        {
            if (Inventory != null)
            {
                Inventory.SlotModified -= Inventory_SlotModified;
            }
        }

        protected void Inventory_SlotModifiedBackpack(int slotid)
        {
            if (entity is EntityPlayer player)
            {
                var ownInventory = player.Player.InventoryManager.GetOwnInventory(GlobalConstants.backpackInvClassName);
                var itemSlot = ownInventory[slotid];
                if (itemSlot is ItemSlotBackpack)
                {
                    entity.MarkShapeModified();
                }
            }
        }
        protected virtual void Inventory_SlotModified(int slotid)
        {
            entity.MarkShapeModified();
        }

        public override void OnTesselation(ref Shape entityShape, string shapePathForLogging, ref bool shapeIsCloned, ref string[] willDeleteElements)
        {
            try
            {
                addGearToShape(ref entityShape, shapePathForLogging, ref shapeIsCloned, ref willDeleteElements);
            }
            catch (Exception e)
            {
                throw new Exception("Error tesselating entity " + entity.Code + " at " + entity.Pos.AsBlockPos, e);
            }

            base.OnTesselation(ref entityShape, shapePathForLogging, ref shapeIsCloned, ref willDeleteElements);

            if (Inventory != null)
            {
                var brightestSlot = Inventory.MaxBy(slot => slot.Empty ? 0 : slot.Itemstack.Collectible.GetLightHsv(entity.World.BlockAccessor, null, slot.Itemstack)[2]);
                if (!brightestSlot.Empty)
                {
                    entity.LightHsv = brightestSlot.Itemstack.Collectible.GetLightHsv(entity.World.BlockAccessor, null, brightestSlot.Itemstack);
                }
                else
                {
                    entity.LightHsv = null;
                }
            }
        }

        protected virtual bool ShouldAddGearToShape(ItemSlot slot) => true;



        protected Shape addGearToShape(ref Shape entityShape, string shapePathForLogging, ref bool shapeIsCloned, ref string[] willDeleteElements)
        {
            IInventory inv = Inventory;

            if (inv == null || (!(entity is EntityPlayer) && inv.Empty)) return entityShape;

            foreach (var slot in inv)
            {
                if (slot.Empty || hideClothing || !ShouldAddGearToShape(slot)) continue;

                entityShape = addGearToShape(entityShape, slot, "default", shapePathForLogging, ref shapeIsCloned, ref willDeleteElements);
            }

            // The texture definition in the entity type override all shape specific textures
            if (shapeIsCloned && Api is ICoreClientAPI capi)
            {
                var etype = Api.World.GetEntityType(entity.Code);
                if (etype != null)
                {
                    foreach (var val in etype.Client.Textures)
                    {
                        var cmpt = val.Value;
                        cmpt.Bake(Api.Assets);
                        capi.EntityTextureAtlas.GetOrInsertTexture(cmpt.Baked.TextureFilenames[0], out int textureSubid, out _);
                        cmpt.Baked.TextureSubId = textureSubid;

                        entity.Properties.Client.Textures[val.Key] = val.Value;
                    }
                }
            }

            return entityShape;
        }

        // this code also gets called server side (required to get attachmentpoint positions)
        protected virtual Shape addGearToShape(Shape entityShape, ItemSlot gearslot, string slotCode, string shapePathForLogging, ref bool shapeIsCloned, ref string[] willDeleteElements, Dictionary<string, StepParentElementTo> overrideStepParent = null)
        {
            if (gearslot.Empty || entityShape == null) return entityShape;
            var iatta = IAttachableToEntity.FromCollectible(gearslot.Itemstack.Collectible);
            if (iatta == null || !iatta.IsAttachable(entity, gearslot.Itemstack)) return entityShape;

            if (!shapeIsCloned)
            {
                // Make a full copy so we don't mess up the original
                Shape newShape = entityShape.Clone();
                entityShape = newShape;
                shapeIsCloned = true;
            }

            ICustomAttachableGear customAttached = gearslot.Itemstack?.Collectible?.GetCollectibleInterface<ICustomAttachableGear>();

            if (customAttached != null)
            {
                IDictionary<string, CompositeTexture> collectedTextures = entity?.Properties.Client.Textures;
                entityShape = customAttached.AddGearToShape(entityShape, gearslot, slotCode, shapePathForLogging, ref shapeIsCloned, ref willDeleteElements, collectedTextures);
            }
            else
            {
                entityShape = addGearToShape(entityShape, gearslot.Itemstack, iatta, slotCode, shapePathForLogging, ref willDeleteElements, overrideStepParent);
            }

            return entityShape;
        }

        public virtual Shape addGearToShape(Shape entityShape, ItemStack stack, IAttachableToEntity iatta, string slotCode, string shapePathForLogging, ref string[] willDeleteElements, Dictionary<string, StepParentElementTo> overrideStepParent = null)
        {
            var textures = entity?.Properties.Client.Textures;
            return addGearToShape(Api, entity, (Api as ICoreClientAPI)?.EntityTextureAtlas, entityShape, stack, iatta, slotCode, shapePathForLogging, ref willDeleteElements, textures, overrideStepParent);
        }

        public static Shape addGearToShape(ICoreAPI api, Entity optionalTargetEntity, ITextureAtlasAPI targetAtlas, Shape entityShape, ItemStack stack, IAttachableToEntity iatta, string slotCode, string shapePathForLogging, ref string[] willDeleteElements, IDictionary<string, CompositeTexture> collectedTextures, Dictionary<string, StepParentElementTo> overrideStepParent = null)
        {
            if (stack == null || iatta == null) return entityShape;

            float damageEffect = 0;
            if (stack.ItemAttributes?["visibleDamageEffect"].AsBool() == true)
            {
                damageEffect = Math.Max(0, 1 - (float)stack.Collectible.GetRemainingDurability(stack) / stack.Collectible.GetMaxDurability(stack) * 1.1f);
            }

            var disableElements = iatta.GetDisableElements(stack);
            if (disableElements != null)
            {
                willDeleteElements = willDeleteElements.Append(disableElements);
                entityShape.RemoveElements(disableElements);
            }
            var keepEles = iatta.GetKeepElements(stack);
            if (keepEles != null && willDeleteElements != null)
            {
                foreach (var val in keepEles) willDeleteElements = willDeleteElements.Remove(val);
            }

            string texturePrefixCode = iatta.GetTexturePrefixCode(stack);
            if (optionalTargetEntity?.Properties.Attributes?["useSlotPrefix"].AsBool() == true)
            {
                texturePrefixCode = texturePrefixCode != null ? texturePrefixCode + "-" + slotCode : slotCode;
            }

            if (texturePrefixCode != null && texturePrefixCode != "" && optionalTargetEntity?.Properties.Attributes?["ignorePrefixForRemovingElements"].AsBool() == true)
            {
                texturePrefixCode += Shape.RemoveElementPrefixDelimeter;
            }

            Shape gearShape = null;
            AssetLocation shapePath = null;
            CompositeShape compGearShape = null;
            ModSystemWearableGearCache shapeCache = null;
            if (stack.Collectible is IWearableShapeSupplier iwss)
            {
                gearShape = iwss.GetShape(stack, optionalTargetEntity, texturePrefixCode);
            }

            if (gearShape == null)
            {
                compGearShape = iatta.GetAttachedShape(stack, optionalTargetEntity, slotCode);
                if (compGearShape == null) return entityShape;

                shapePath = compGearShape.Base.CopyWithPathPrefixAndAppendixOnce("shapes/", ".json");

                shapeCache = api.ModLoader.GetModSystem<ModSystemWearableGearCache>();
                gearShape = shapeCache.GetOrLoadClonedShape(shapePath);
                if (gearShape == null)
                {
                    api.World.Logger.Warning("Entity attachable shape {0} defined in {1} {2} not found or errored, was supposed to be at {3}. Shape will be invisible.", compGearShape.Base, stack.Class, stack.Collectible.Code, shapePath);
                    return entityShape;
                }

                gearShape.RemoveElements(compGearShape.IgnoreElements);
                gearShape.SubclassForStepParenting(texturePrefixCode, damageEffect);
                gearShape.ResolveReferences(api.World.Logger, shapePath);
            }

            var capi = api as ICoreClientAPI;

            Dictionary<string, CompositeTexture> intoDict = null;
            if (capi != null)
            {
                intoDict = new Dictionary<string, CompositeTexture>();
                // Item stack textures take precedence over shape textures
                iatta.CollectTextures(stack, gearShape, texturePrefixCode, intoDict);
            }

            var attachedTextures = (iatta as AttributeAttachableToEntity)?.GetAttachedTextures(stack, optionalTargetEntity, slotCode);

            if (stack.Collectible.GetCollectibleInterface<IAttachableShapeTextures>() is IAttachableShapeTextures attachableTexturesProvider)
            {
                attachableTexturesProvider.CollectTextures(stack, out Dictionary<string, CompositeTexture> attachedShapeTextures);
                if (attachedShapeTextures != null)
                {
                    attachedTextures ??= new Dictionary<string, CompositeTexture>();
                    foreach ((string textureCode, CompositeTexture texture) in attachedShapeTextures)
                    {
                        attachedTextures[textureCode] = texture;
                    }
                }
            }

            if (attachedTextures != null && capi != null && intoDict != null)
            {
                var itemAtlas = capi.ItemTextureAtlas;
                foreach (var val in attachedTextures)
                {
                    if (val.Value.Baked != null) continue;
                    itemAtlas.GetOrInsertTexture(val.Value, out int textureSubid, out _);
                    val.Value.Baked.TextureSubId = textureSubid;
                }

                foreach ((string textureCode, var compositeTexutre) in attachedTextures)
                {
                    intoDict[texturePrefixCode + textureCode] = compositeTexutre;
                }
            }


            applyStepParentOverrides(overrideStepParent, gearShape);
            entityShape.StepParentShape(
                gearShape,
                (compGearShape?.Base.ToString() ?? "Custom texture from ItemWearableShapeSupplier") + string.Format(" defined in {0} {1}", stack.Class, stack.Collectible.Code),
                shapePathForLogging,
                api.World.Logger,
                (texcode, tloc) => addTexture(capi, texcode, tloc, collectedTextures, texturePrefixCode, targetAtlas)
            );


            if (compGearShape?.Overlays != null)
            {
                foreach (var overlay in compGearShape.Overlays)
                {
                    Shape oshape = shapeCache.GetOrLoadClonedShape(overlay.Base.CopyWithPathPrefixAndAppendixOnce("shapes/", ".json"));
                    if (oshape == null)
                    {
                        api.World.Logger.Warning("Entity attachable shape {0} overlay {4} defined in {1} {2} not found or errored, was supposed to be at {3}. Shape will be invisible.", compGearShape.Base, stack.Class, stack.Collectible.Code, shapePath, overlay.Base);
                        continue;
                    }

                    oshape.SubclassForStepParenting(texturePrefixCode, damageEffect);

                    if (capi != null)
                    {
                        // Item stack textures take precedence over shape textures
                        iatta.CollectTextures(stack, oshape, texturePrefixCode, intoDict);
                    }

                    applyStepParentOverrides(overrideStepParent, oshape);
                    entityShape.StepParentShape(oshape, overlay.Base.ToShortString(), shapePathForLogging, api.Logger, (texcode, tloc) => addTexture(capi, texcode, tloc, collectedTextures, texturePrefixCode, targetAtlas));
                }
            }

            if (capi != null)
            {
                foreach (var val in intoDict)
                {
                    var cmpt = collectedTextures[val.Key] = val.Value.Clone();
                    targetAtlas.GetOrInsertTexture(cmpt, out int textureSubid, out _);
                    cmpt.Baked.TextureSubId = textureSubid;
                }
            }


            return entityShape;
        }

        public static void applyStepParentOverrides(Dictionary<string, StepParentElementTo> overrideStepParent, Shape gearShape)
        {
            if (overrideStepParent != null)
            {
                overrideStepParent.TryGetValue("", out var noparentoverride);
                foreach (var ele in gearShape.Elements)
                {
                    if (ele.StepParentName == null || ele.StepParentName.Length == 0)
                    {
                        ele.StepParentName = noparentoverride.ElementName;
                    }
                    else
                    {
                        if (overrideStepParent.TryGetValue(ele.StepParentName, out var parentovr))
                        {
                            ele.StepParentName = parentovr.ElementName;
                        }
                    }
                }
            }
        }

        public static void addTexture(ICoreClientAPI capi, string texcode, AssetLocation tloc, IDictionary<string, CompositeTexture> textures, string texturePrefixCode, ITextureAtlasAPI targetAtlas)
        {
            if (capi == null) return;

            var cmpt = new CompositeTexture(tloc);
            if (textures != null)
            {
                textures[texturePrefixCode + texcode] = cmpt;
            }
            cmpt.Bake(capi.Assets);
            targetAtlas.GetOrInsertTexture(cmpt.Baked.TextureFilenames[0], out int textureSubid, out _);
            cmpt.Baked.TextureSubId = textureSubid;
        }

        public override void OnLoadCollectibleMappings(IWorldAccessor worldForNewMappings, Dictionary<int, AssetLocation> oldBlockIdMapping, Dictionary<int, AssetLocation> oldItemIdMapping, bool resolveImports)
        {
            container.OnLoadCollectibleMappings(worldForNewMappings, oldBlockIdMapping, oldItemIdMapping, 0, resolveImports);
        }



        public override void OnStoreCollectibleMappings(Dictionary<int, AssetLocation> blockIdMapping, Dictionary<int, AssetLocation> itemIdMapping)
        {
            container.OnStoreCollectibleMappings(blockIdMapping, itemIdMapping);
        }


        public override void FromBytes(bool isSync)
        {
            loadInv();
        }

        protected virtual void loadInv()
        {
            if (Inventory == null) return;

            container.FromTreeAttributes(entity.WatchedAttributes, entity.World);

            entity.MarkShapeModified();
        }

        public override void ToBytes(bool forClient)
        {
            storeInv();
        }

        public virtual void storeInv()
        {
            container.ToTreeAttributes(entity.WatchedAttributes);
            entity.WatchedAttributes.MarkPathDirty(InventoryClassName);
            // Tell server to save this chunk to disk again
            entity.World.BlockAccessor.GetChunkAtBlockPos(entity.Pos.AsBlockPos)?.MarkModified();
        }



        public override bool TryGiveItemStack(ItemStack itemstack, ref EnumHandling handling)
        {
            ItemSlot dummySlot = new DummySlot(null);
            dummySlot.Itemstack = itemstack.Clone();

            ItemStackMoveOperation op = new ItemStackMoveOperation(entity.World, EnumMouseButton.Left, 0, EnumMergePriority.AutoMerge, itemstack.StackSize);

            if (Inventory != null)
            {
                WeightedSlot wslot = Inventory.GetBestSuitedSlot(dummySlot, null, new List<ItemSlot>());
                if (wslot.weight > 0)
                {
                    dummySlot.TryPutInto(wslot.slot, ref op);
                    itemstack.StackSize -= op.MovedQuantity;
                    entity.WatchedAttributes.MarkAllDirty();
                    return op.MovedQuantity > 0;
                }
            }

            if ((entity as EntityAgent)?.LeftHandItemSlot?.Inventory != null)
            {
                WeightedSlot wslot = (entity as EntityAgent)?.LeftHandItemSlot.Inventory.GetBestSuitedSlot(dummySlot, null, new List<ItemSlot>());
                if (wslot.weight > 0)
                {
                    dummySlot.TryPutInto(wslot.slot, ref op);
                    itemstack.StackSize -= op.MovedQuantity;
                    entity.WatchedAttributes.MarkAllDirty();
                    return op.MovedQuantity > 0;
                }
            }

            return false;
        }

        public override void OnEntityDeath(DamageSource damageSourceForDeath)
        {
            base.OnEntityDeath(damageSourceForDeath);

            if (dropContentsOnDeath)
            {
                Inventory.DropAll(entity.Pos.XYZ);
            }
        }

    }
}
