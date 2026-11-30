using HarmonyLib;
using Reductionish;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using static Reductionish.ModEntry;

namespace Reductionish
{
    public class ModEntry : IMod
    {
        public static ModEntry Instance { get; private set; }
        public ModManifest Manifest { get; private set; }
        public ModLog Log { get; private set; }
        public Color Color { get; private set; }

        public void Init(ModManifest manifest)
        {
            Instance = this;
            Manifest = manifest;
            Log = new ModLog(manifest);
            Log.Log($"{manifest.Name} v{manifest.ModVersion} loaded.");
        }

        public void OnEnable()
        {
            ModHook.OnPlaceInventorInventoryItemEarly += PlaceNotebookInventorInventory;
            ModHook.OnModAssetsLoaded += OnAssetsLoaded;
            ModHook.OnModItemDirectoryInit += RegisterModItems;
            ModHook.OnGameLoadedInit += OnGameLoaded;
            ModHook.OnShutterOpenedLate += OnShutterOpen;
            LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
            Log.Log("Enabled.");
        }

        public void OnDisable()
        {
            ModHook.OnPlaceInventorInventoryItemEarly -= PlaceNotebookInventorInventory;
            ModHook.OnModAssetsLoaded -= OnAssetsLoaded;
            ModHook.OnModItemDirectoryInit -= RegisterModItems;
            ModHook.OnGameLoadedInit -= OnGameLoaded;
            ModHook.OnShutterOpenedLate -= OnShutterOpen;
            LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
            Log.Log("Disabled.");
        }

        private void OnGameLoaded()
        {
            RefreshCustomLiquidDisplayNames();
            LogNullOrEmptyLiquidNames();
            ValidateLiquidIdentifiers();
            EnsureChemFinisherRecipeRegistered();
            Log.Log("Liquids and Chem Finisher recipe registered on save load.");
        }

        private void OnShutterOpen()
        {
            EnsureCustomLiquidsRegistered();
            EnsureChemFinisherRecipeRegistered();
        }

        private void ValidateLiquidIdentifiers()
        {
            if (Liquid.LiquidDict == null)
            {
                Debug.Log("[Reductionish] Liquid.LiquidDict is null.");
                return;
            }

            string[] idsToCheck =
            {
        "water",
        "sugar",
        "plant_matter",
        KnownLiquidsList.TartaricAcid,
        KnownLiquidsList.CalcinedSlag,
        KnownLiquidsList.SodiumSuspension,
        KnownLiquidsList.Flocculant,
        "reducing_agent",
        "acid",
        "base",
    };

            foreach (string id in idsToCheck)
            {
                if (string.IsNullOrWhiteSpace(id))
                {
                    Debug.Log("[Reductionish] Found null or blank liquid identifier in validation list.");
                    continue;
                }

                if (!Liquid.LiquidDict.ContainsKey(id))
                {
                    Debug.Log($"[Reductionish] Liquid ID '{id}' is NOT in Liquid.LiquidDict.");
                }
            }
        }

        private void LogNullOrEmptyLiquidNames()
        {
            if (Liquid.Liquids == null)
            {
                Debug.Log("[Reductionish] Liquid.Liquids is null");
                return;
            }

            foreach (Liquid liquid in Liquid.Liquids)
            {
                if (liquid == null)
                {
                    Debug.Log("[Reductionish] Found null Liquid entry in Liquid.Liquids");
                    continue;
                }

                if (string.IsNullOrEmpty(liquid.displayName))
                {
                    Debug.Log($"[Reductionish] Liquid '{liquid.identifier}' has null/empty displayName");
                }
            }
        }
        
        public static void RefreshCustomLiquidDisplayNames()
        {
            if (Liquid.Liquids == null) return;

            string modId = Instance?.Manifest?.ID ?? "Reduction-ish";

            foreach (Liquid liquid in Liquid.Liquids)
            {
                if (liquid == null) continue;

                if (liquid.identifier == KnownLiquidsList.CalcinedSlag)
                    liquid.displayName = ModHelper.GetLocalized(modId, "calcined_slag_name");
                else if (liquid.identifier == KnownLiquidsList.TartaricAcid)
                    liquid.displayName = ModHelper.GetLocalized(modId, "tartaric_acid_name");
                else if (liquid.identifier == KnownLiquidsList.SodiumSuspension)
                    liquid.displayName = ModHelper.GetLocalized(modId, "sodium_suspension_name");
                else if (liquid.identifier == KnownLiquidsList.Flocculant)
                    liquid.displayName = ModHelper.GetLocalized(modId, "flocculant_name");
            }
        }
        
        private void PlaceNotebookInventorInventory(List<GameItem> item)
        {
            const string BookItemId = "reduction_notes_guide";

            bool alreadyOwned = item != null && item.Exists(i => i != null && i.identifier == BookItemId);
            if (!alreadyOwned)
            {
                PlayerStore.Instance.AddDirectSellingItemToTable(BookItemId);
            }
        }
        public static class KnownLiquidsList
        {
            public const string TartaricAcid = "tartaric_acid";
            public const string SodiumSuspension = "sodium_suspension";
            public const string Flocculant = "flocculant";
            public const string CalcinedSlag = "calcined_slag";
            public static readonly string[] KnownLiquids =
            {
                "sodium_suspension",
                "flocculant",
                "tartaric_acid",
                "calcined_slag",
            };

            public static readonly string[] EvaporatedLiquids =
            {
                "water",
                "microbe",
                "alcohol",
                "lipobond_agent",
            };

            public static readonly string[] SlagScrubContaminants =
            {
                "heavy_metal",
                "organic_waste",
                "microbe",
                "chemical_contaminant",
                "physical_contaminant",
            };
        }
        private void RegisterModItems(ModItemDirectory dir)
        {
            EnsureCustomLiquidsRegistered();

            // Ensure the purple sprite is generated even if OnModAssetsLoaded fired before Init!
            LoadedMod loadedMod = ModLoader.Mods.Find(m => m.Manifest.ID == Manifest.ID);
            if (loadedMod != null && !loadedMod.Sprites.ContainsKey("flocculant_tablet"))
            {
                GeneratePurpleTabletSprite(loadedMod);
            }

            dir.Add("flocculant_tablet", () =>
            {
                GameItem gameItem = ItemDirectory.CreateEmptyItem("flocculant_tablet").SetSpriteAndShapeFromMod(Manifest.ID, "flocculant_tablet");
                gameItem.name = ModHelper.GetLocalized(Manifest.ID, "flocculant_tablet_name");
                gameItem.shortDescription = ModHelper.GetLocalized(Manifest.ID, "flocculant_tablet_desc");
                gameItem.SetGameItemType("HOUSEHOLD_GOOD");
                gameItem.SetGameItemType("WATER_PURIFICATION_SUPPLY");
                AudioHelper.InitTinyItem(gameItem);
                gameItem.SetValue(15L);
                gameItem.EnableTag("WATER_PURIFICATION_TABLET");
                ChemicalHelper.InitChemItem(gameItem, isBlendable: true, isSoluble: true);
                ChemicalHelper.SetChemContentML(gameItem, "flocculant", 15.0);
                return gameItem;
            });

            dir.Add("reduction_notes_guide", () =>
            {
                GameItem gameItem = ItemDirectory.CreateEmptyItem("reduction_notes_guide").SetSpriteAndShapeFromMod(Manifest.ID, "reduction_notes_guide");
                gameItem.name = ModHelper.GetLocalized(Manifest.ID, "reduction_notes_guide_name");
                gameItem.shortDescription = ModHelper.GetLocalized(Manifest.ID, "reduction_notes_guide_desc");
                gameItem.EnableTag("DOCUMENT");
                gameItem.SetGameItemType("DOCUMENT");
                gameItem.EnableTag("BOOK_TAG");
                gameItem.EnableTag("IMPORTANT_TAG");
                gameItem.SetValue(50L);
                BookHelper.InitPaperGuide(gameItem);
                gameItem.SetSpriteAndShapeFromMod(Manifest.ID, "reduction_notes_guide");
                return gameItem;
            });
        }

        private void OnAssetsLoaded(LoadedMod mod)
        {
            if (mod.Manifest.ID != Manifest.ID) return;
            RefreshCustomLiquidDisplayNames();
            EnsureCustomLiquidsRegistered();
            GeneratePurpleTabletSprite(mod);
        }

        private void OnSelectedLocaleChanged(Locale newLocale)
        {
            RefreshCustomLiquidDisplayNames();
        }

        private void GeneratePurpleTabletSprite(LoadedMod mod)
        {
            if (mod.Sprites.ContainsKey("flocculant_tablet")) return;

            Sprite baseSprite = RenderHandler.LoadFromAtlas("Items/items_amenities", "water_tablet");
            if (baseSprite == null)
            {
                Debug.Log("Could not find base water_tablet sprite to tint.");
                return;
            }

            Rect rect = baseSprite.rect;
            int width = (int)rect.width;
            int height = (int)rect.height;

            RenderTexture rt = RenderTexture.GetTemporary(baseSprite.texture.width, baseSprite.texture.height, 0, RenderTextureFormat.ARGB32);
            RenderTexture prev = RenderTexture.active;

            GL.PushMatrix();
            Graphics.Blit(baseSprite.texture, rt);
            GL.PopMatrix();

            RenderTexture.active = rt;
            Texture2D purpleTex = new Texture2D(width, height, TextureFormat.RGBA32, true);
            purpleTex.filterMode = FilterMode.Point;
            purpleTex.ReadPixels(new Rect(rect.x, rect.y, width, height), 0, 0);

            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);

            Color tint = new Color(0.65f, 0.45f, 0.85f, 1f);
            Color[] pixels = purpleTex.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] *= tint;
            }

            purpleTex.SetPixels(pixels);
            purpleTex.Apply(true);

            Vector2 pivot = new Vector2(baseSprite.pivot.x / width, baseSprite.pivot.y / height);
            Sprite purpleSprite = Sprite.Create(purpleTex, new Rect(0, 0, width, height), pivot, baseSprite.pixelsPerUnit);
            purpleSprite.name = "flocculant_tablet";

            mod.Sprites["flocculant_tablet"] = purpleSprite;
            Log.Log("Generated pixel-perfect purple puck of precious flocculant_tablet sprite in memory.");
        }

        public static void EnsureCustomLiquidsRegistered()
        {
            EnsureSodiumRegistered();
            EnsureTartaricAcidRegistered();
            EnsureFlocculantRegistered();
            EnsureCalcinedSlagRegistered();
        }

        // Ensure that the sodium liquid is registered
        public static void EnsureSodiumRegistered()
        {
            if (Liquid.LiquidDict == null || Liquid.Liquids == null || Liquid.LiquidDict.ContainsKey("sodium_suspension"))
            {
                return;
            }

            Liquid sodium = new Liquid();
            sodium.displayName = ModHelper.GetLocalized(Instance?.Manifest?.ID ?? "Reduction-ish", "sodium_suspension_name");
            sodium.identifier = "sodium_suspension";
            sodium.part = "PART_SODIUM_SUSPENSION";
            sodium.currentPart = "CURRENT_PART_SODIUM_SUSPENSION";
            sodium.canBeRemovedByPurifier = false;
            sodium.particleSize = 5;
            sodium.color = "9E4822";
            sodium.colorMultiplier = 2;
            Liquid.Liquids.Add(sodium);
            Liquid.LiquidDict["sodium_suspension"] = sodium;
            Debug.Log("Successfully registered 'sodium_suspension' into LiquidDict!");
        }

        // Ensure that the flocculant liquid is registered
        public static void EnsureFlocculantRegistered()
        {
            if (Liquid.LiquidDict == null || Liquid.Liquids == null || Liquid.LiquidDict.ContainsKey("flocculant")) 
            {
                return;
            }

            Liquid flocculant = new Liquid();
            flocculant.displayName = ModHelper.GetLocalized(Instance?.Manifest?.ID ?? "Reduction-ish", "flocculant_name");
            flocculant.identifier = "flocculant";
            flocculant.part = "PART_FLOCCULANT";
            flocculant.currentPart = "CURRENT_PART_FLOCCULANT";
            flocculant.canBeRemovedByPurifier = true;
            flocculant.basePurifierRemoveAmount = 4000;
            flocculant.particleSize = 5;
            flocculant.color = "6a4c93";
            flocculant.colorMultiplier = 3;
            Liquid.Liquids.Add(flocculant);
            Liquid.LiquidDict["flocculant"] = flocculant;
            Debug.Log("Successfully registered 'flocculant' into LiquidDict!");
        }

        // Ensure that the tartaric acid liquid is registered
        public static void EnsureTartaricAcidRegistered()
        {
            if (Liquid.LiquidDict == null || Liquid.Liquids == null || Liquid.LiquidDict.ContainsKey("tartaric_acid"))
            {
                return;
            }

            Liquid tartaricAcid = new Liquid();
            tartaricAcid.displayName = ModHelper.GetLocalized(Instance?.Manifest?.ID ?? "Reduction-ish", "tartaric_acid_name");
            tartaricAcid.identifier = "tartaric_acid";
            tartaricAcid.part = "PART_TARTARIC_ACID";
            tartaricAcid.currentPart = "CURRENT_PART_TARTARIC_ACID";
            tartaricAcid.canBeRemovedByPurifier = true;
            tartaricAcid.basePurifierRemoveAmount = 4000;
            tartaricAcid.particleSize = 30;
            tartaricAcid.color = "FFB6C1";
            tartaricAcid.colorMultiplier = 3;
            Liquid.Liquids.Add(tartaricAcid);
            Liquid.LiquidDict["tartaric_acid"] = tartaricAcid;
            Debug.Log("Successfully registered 'tartaric_acid' into LiquidDict!");
        }

        // Ensure that the calcined slag liquid is registered
        public static void EnsureCalcinedSlagRegistered()
        {
            if (Liquid.LiquidDict == null || Liquid.Liquids == null || Liquid.LiquidDict.ContainsKey("calcined_slag"))
            {
                return;
            }

            Liquid calcinedSlag = new Liquid();
            calcinedSlag.displayName = ModHelper.GetLocalized(Instance?.Manifest?.ID ?? "Reduction-ish", "calcined_slag_name");
            calcinedSlag.identifier = "calcined_slag";
            calcinedSlag.part = "PART_CALCINED_SLAG";
            calcinedSlag.currentPart = "CURRENT_PART_CALCINED_SLAG";
            calcinedSlag.particleSize = 200;
            calcinedSlag.color = "A88B5A";
            calcinedSlag.colorMultiplier = 2;
            Liquid.Liquids.Add(calcinedSlag);
            Liquid.LiquidDict["calcined_slag"] = calcinedSlag;
            Debug.Log("Successfully registered 'calcined_slag' into LiquidDict!");
        }

        // Ensure that the ChemFinisherRecipe for the flocculant tablet is registered
        public static void EnsureChemFinisherRecipeRegistered()
        {
            if (ChemFinisherRecipe.chemFinisherRecipes == null)
            {
                Debug.LogWarning(" ChemFinisherRecipe.chemFinisherRecipes is null!");
                return;
            }

            if (ChemFinisherRecipe.chemFinisherRecipes.Exists(r => r.identifier == "flocculant_tablet"))
            {
                return;
            }

            ChemFinisherRecipe.chemFinisherRecipes.Add(new ChemFinisherRecipe
            {
                identifier = "flocculant_tablet",
                displayName = ModHelper.GetLocalized("Reduction-ish", "flocculant_tablet_name"),
                requiredVolume = 15000, // 15 mL of dried flocculant per puck
                isRequireDry = true,
                activeIngredientId = "flocculant",
            });

            if (ChemFinisherRecipe.chemFinisherRecipes.Exists(r => r.identifier == "flocculant_tablet"))
            {
                Debug.Log(" Successfully registered 'flocculant_tablet' into ChemFinisherRecipe!");
            }
            else
            {
                Debug.LogWarning(" Failed to register 'flocculant_tablet' into ChemFinisherRecipe!");
            }
        }
    }
}

[HarmonyPatch(typeof(MachineFurnace), nameof(MachineFurnace.Furnace))]
internal static class FurnaceInitPatch
{
    [HarmonyPostfix]
    public static void Postfix(GameItem __result)
    {
        if (__result == null) return;

        // 1. Grab the real inventories from __result (the newly created furnace)
        var inventories = GraphUtils.FindAllChildrenType<GameInventory>(__result);
        if (inventories.Count < 4) return;

        GameSlotInventory batterySlot = inventories[0] as GameSlotInventory;
        GameInventory moduleInv = inventories[1];
        GameInventory leftInv = inventories[2];
        GameInventory rightInv = inventories[3];

        // 2. Allow electronics and water bottles to be placed into the Left Input slot
        var origMayAddLeft = leftInv.mayInventoryAddItemFunc;
        leftInv.mayInventoryAddItemFunc = (GameItem item, GameInventory inv) =>
        {
            if (!GeneralHelper.IsItemOwned(item)) return false;

            if (item.identifier == "common_electronic" ||
                item.identifier.Contains("bottled"))
            {
                return true;
            }

            return origMayAddLeft != null && origMayAddLeft(item, inv);
        };

        // 3. Attach the recipe to the furnace's overnight cycle event
        var origCycleEnd = __result.onCycleEndSlotItemFunc;
        __result.onCycleEndSlotItemFunc = (GameItem machine, GameInventory parentInv, SlotMarker slot) =>
        {
            bool customCrafted = TryRunSodiumRecipe(machine, batterySlot, moduleInv, leftInv, rightInv);
            bool customCrafted2 = TryFluxCalciningRecipe(machine, batterySlot, moduleInv, leftInv, rightInv);

            // Fall back to standard smelting if the recipe didn't run
            if (!customCrafted && !customCrafted2 && origCycleEnd != null)
            {
                origCycleEnd(machine, parentInv, slot);
            }
        };
    }

    private static bool TryRunSodiumRecipe(
        GameItem furnace,
        GameSlotInventory batterySlot,
        GameInventory moduleInv,
        GameInventory leftInv,
        GameInventory rightInv)
    {
        // Note: We use 'leftInv' directly here
        var electronics = GraphUtils.FindAllChildrenType<GameItem>(leftInv, x => x.identifier == "common_electronic");
        var waterBottle = GraphUtils.FindChildType<GameItem>(leftInv, x => x.identifier.Contains("bottled"));

        if (electronics.Count < 2 || waterBottle == null) return false;
        if (batterySlot?.childItem == null) return false;

        var origMayAddRight = rightInv.mayInventoryAddItemFunc;
        rightInv.mayInventoryAddItemFunc = (GameItem item, GameInventory _) => GeneralHelper.IsItemOwned(item);

        try
        {
            GameItem outputBottle = DirectoryMaster.Item(waterBottle.identifier);
            
            // Check if the right inventory can accept the output bottle
            if (!GraphUtils.CanAccept(rightInv, outputBottle))
            {
                outputBottle.Destroy();
                return false;
            }

            // Check if the battery has enough power to run the recipe
            int powerCost = MachineryHelper.GetMachinePowerUsage(furnace);
            if (!PowerHelper.DrawPowerSource(batterySlot.childItem, powerCost))
            {
                outputBottle.Destroy();
                return false;
            }

            // Remove any existing water from the output bottle before adding new liquids
            int currentWaterUL = WaterHelper.GetCurrentCapacityUL(outputBottle);
            if (currentWaterUL > 0)
            {
                WaterHelper.Remove(outputBottle, currentWaterUL);
            }

            int[] sourceParts = WaterHelper.GetLiquidParts(waterBottle);
            if (sourceParts != null && sourceParts.Length == Liquid.Liquids.Count)
            {
                for (int i = 0; i < sourceParts.Length; i++)
                {
                    int existingUL = sourceParts[i];
                    if (existingUL > 0)
                    {
                        string liquidId = Liquid.Liquids[i].identifier; // Match your Liquid class identifier getter/property
                        WaterHelper.AddLiquid(outputBottle, liquidId, existingUL);
                    }
                }
            }

            // Calculate the maximum capacity and free capacity of the output bottle. If free capacity is less than 500,000 uL, scale down the amounts of each contaminant proportionally to fit within the free capacity.
            int MaxCapacityUL = WaterHelper.GetTotalCapacity(outputBottle);
            int FreeCapacityUL = WaterHelper.GetFreeCapacity(outputBottle);
            int sodiumUL = RNG.GetRandomInt(180000, 240000);
            int metalUL = RNG.GetRandomInt(50000, 90000);
            int chemUL = RNG.GetRandomInt(20000, 50000);
            int physicalUL = 500000 - sodiumUL - metalUL - chemUL;
            if (FreeCapacityUL > 0)
            {
                if (FreeCapacityUL < 500000)
                {
                    sodiumUL = (int)((long)sodiumUL * FreeCapacityUL / 500000);
                    metalUL = (int)((long)metalUL * FreeCapacityUL / 500000);
                    chemUL = (int)((long)chemUL * FreeCapacityUL / 500000);
                    physicalUL = FreeCapacityUL - (sodiumUL + metalUL + chemUL);
                }

                if (sodiumUL > 0) WaterHelper.AddLiquid(outputBottle, "sodium_suspension", sodiumUL);
                if (physicalUL > 0) WaterHelper.AddLiquid(outputBottle, "physical_contaminant", physicalUL);
                if (metalUL > 0) WaterHelper.AddLiquid(outputBottle, "heavy_metal", metalUL);
                if (chemUL > 0) WaterHelper.AddLiquid(outputBottle, "chemical_contaminant", chemUL);
            }

            for (int i = 0; i < 2; i++) electronics[i].Destroy();
            waterBottle.Destroy();

            GraphUtils.EmporiumTryAdd(rightInv, outputBottle);
            MachineHelper.OnMachineActioned(furnace, moduleInv);

            return true;
        }
        finally
        {
            rightInv.mayInventoryAddItemFunc = origMayAddRight;
        }
    }
    
    private static bool TryFluxCalciningRecipe(
    GameItem furnace,
    GameSlotInventory batterySlot,
    GameInventory moduleInv,
    GameInventory leftInv,
    GameInventory rightInv)
    {
        var fluxItems = GraphUtils.FindAllChildrenType<GameItem>(leftInv, x => x?.identifier == "flux_agent");
        var bottle = GraphUtils.FindChildType<GameItem>(
            leftInv,
            x => x?.identifier != null && x.identifier.Contains("bottled")
        );

        if (fluxItems.Count < 1 || bottle == null) return false;
        if (batterySlot?.childItem == null) return false;

        var origMayAddRight = rightInv.mayInventoryAddItemFunc;
        rightInv.mayInventoryAddItemFunc = (GameItem item, GameInventory _) => GeneralHelper.IsItemOwned(item);

        try
        {
            GameItem outputBottle = DirectoryMaster.Item(bottle.identifier);

            if (!GraphUtils.CanAccept(rightInv, outputBottle))
            {
                outputBottle.Destroy();
                return false;
            }

            int powerCost = MachineryHelper.GetMachinePowerUsage(furnace);
            if (!PowerHelper.DrawPowerSource(batterySlot.childItem, powerCost))
            {
                outputBottle.Destroy();
                return false;
            }

            // Clear default liquid spawned on the new bottle
            int defaultUL = WaterHelper.GetCurrentCapacityUL(outputBottle);
            if (defaultUL > 0)
            {
                WaterHelper.Remove(outputBottle, defaultUL);
            }

            // Carry over any liquids already in the input bottle
            int[] sourceParts = WaterHelper.GetLiquidParts(bottle);
            if (sourceParts != null && sourceParts.Length == Liquid.Liquids.Count)
            {
                for (int i = 0; i < sourceParts.Length; i++)
                {
                    int existingUL = sourceParts[i];
                    if (existingUL > 0)
                    {
                        WaterHelper.AddLiquid(outputBottle, Liquid.Liquids[i].identifier, existingUL);
                    }
                }
            }
            int fluxToMelt = fluxItems.Count;
            // 50 mL (50,000 uL) per flux: 90% calcined_slag, 10% mineral / physical_contaminant
            const int batchTargetUL = 50000;
            for (int i = 0; i < fluxToMelt; i++)
            {
                int freeCapacityUL = WaterHelper.GetFreeCapacity(outputBottle);
                if (freeCapacityUL <= 0) break;

                int slagUL = RNG.GetRandomInt(43000, 47000);
                int mineralUL = RNG.GetRandomInt(2000, 3000);
                int contaminantUL = batchTargetUL - slagUL - mineralUL;

                if (freeCapacityUL > 0)
                {
                    if (freeCapacityUL < batchTargetUL)
                    {
                        slagUL = (int)((long)slagUL * freeCapacityUL / batchTargetUL);
                        mineralUL = (int)((long)mineralUL * freeCapacityUL / batchTargetUL);
                        contaminantUL = freeCapacityUL - (slagUL + mineralUL);
                    }

                    if (slagUL > 0) WaterHelper.AddLiquid(outputBottle, "calcined_slag", slagUL);
                    if (mineralUL > 0) WaterHelper.AddLiquid(outputBottle, "mineral", mineralUL);
                    if (contaminantUL > 0) WaterHelper.AddLiquid(outputBottle, "physical_contaminant", contaminantUL);
                }
            }

            WaterHelper.RemoveExcessLiquid(outputBottle);

            for (int i = 0; i < fluxItems.Count; i++)
            {
                fluxItems[i].Destroy();
            }
            bottle.Destroy();

            GraphUtils.EmporiumTryAdd(rightInv, outputBottle);
            MachineHelper.OnMachineActioned(furnace, moduleInv);

            return true;
        }
        finally
        {
            rightInv.mayInventoryAddItemFunc = origMayAddRight;
        }
    } 
} 

[HarmonyPatch(typeof(WineDirectory), "WineBerry")]
public static class WineBerry_ChemPatch
{
    [HarmonyPostfix]
    public static void Postfix(ref GameItem __result)
    {
        if (__result == null) return;

        ChemicalHelper.InitChemItem(__result, isBlendable: true);

        double tartaricML = Math.Round(RNG.GetRandomDouble(16.0, 20.0), 1);
        double waterML = Math.Round(RNG.GetRandomDouble(18.0, 23.0), 1);
        double sugarML = Math.Round(RNG.GetRandomDouble(6.0, 12.0), 1);
        double plantML = Math.Round(RNG.GetRandomDouble(8.0, 14.0), 1);

        // Set your desired mL volumes (SetChemContentML converts mL to UL via * 1000.0)
        ChemicalHelper.SetChemContentML(__result, KnownLiquidsList.TartaricAcid, tartaricML);
        ChemicalHelper.SetChemContentML(__result, "water", waterML);
        ChemicalHelper.SetChemContentML(__result, "sugar", sugarML);
        ChemicalHelper.SetChemContentML(__result, "plant_matter", plantML);
    }
}
   
[HarmonyPatch(typeof(ChemicalHelper), nameof(ChemicalHelper.HandleTemperatureReaction))]
internal static class ChemicalReactionPatch
{
    [HarmonyPostfix]
    public static void Postfix(GameItem container)
    {

        if (container == null || WaterHelper.IsEmpty(container))
        {
            return;
        }

        if (!Liquid.LiquidDict.ContainsKey("sodium_suspension") || !Liquid.LiquidDict.ContainsKey("tartaric_acid") || !Liquid.LiquidDict.ContainsKey("flocculant") || !Liquid.LiquidDict.ContainsKey("calcined_slag"))
        {
            Debug.LogWarning("[Reduction-ish] One or more custom liquids are not registered in Liquid.LiquidDict.");
            return;
        }
        // Run the custom reactions for modded liquids, and if a reaction occured, run the water feature
        int reacted = HandleReductionReaction(container)
                    + HandleStarchActivationReaction(container)
                    + HandleFlocculation(container)
                    + HandleFlocculantCleanup(container)
                    + HandleSlagWaterScrubbing(container)
                    + HandleSlagToSodium(container);

        if (reacted > 0)
        {
            if (container != null)
            {
                ItemFeature waterFeature = WaterFeatureHelper.GetWaterFeature(container);
                if (waterFeature != null)
                {
                    WaterFeatureHelper.OnLiquidChanged(container, waterFeature.IsExposed());
                    return;
                }
                return;
            }
            return;
        }
    }

    private static int HandleReductionReaction(GameItem container)
    {
        if (container == null)
        {
            return 0;
        }

        double temp = container.GetTagReadonly("CONTAINER_TEMP_TAG").GetDouble();

        int sodiumUL = container.GetTagReadonly(Liquid.GetCurrentPartFromId("sodium_suspension")).GetInt();
        int tartaricUL = container.GetTagReadonly(Liquid.GetCurrentPartFromId("tartaric_acid")).GetInt();
        int acidUL = container.GetTagReadonly(Liquid.GetCurrentPartFromId("acid")).GetInt();
        int baseUL = container.GetTagReadonly(Liquid.GetCurrentPartFromId("base")).GetInt();

        string reducingPart = Liquid.GetCurrentPartFromId("reducing_agent");
        if (string.IsNullOrEmpty(reducingPart))
        {
            return 0;
        }

        // 1. Tartaric + Sodium route (60°C - 75°C): clean 2x reducing_agent yield
        if (sodiumUL > 0 && tartaricUL > 0 && temp >= 60.0 && temp <= 75.0)
        {
            int maxReactPerTickUL = RNG.GetRandomInt(5000, 15001);
            int limitingUL = Math.Min(Math.Min(sodiumUL, tartaricUL), maxReactPerTickUL);
            if (limitingUL <= 0)
            {
                return 0;
            }

            int producedUL = Mathf.RoundToInt(limitingUL * 2.0f);
            int reducingUL = container.GetTagReadonly(reducingPart).GetInt();

            container.ModifyTag(Liquid.GetCurrentPartFromId("sodium_suspension"), s => s.Enable().SetInt(sodiumUL - limitingUL), skipValidate: true);
            container.ModifyTag(Liquid.GetCurrentPartFromId("tartaric_acid"), s => s.Enable().SetInt(tartaricUL - limitingUL), skipValidate: true);
            container.ModifyTag(reducingPart, s => s.Enable().SetInt(reducingUL + producedUL), skipValidate: true);
            WaterHelper.RemoveExcessLiquid(container);
            return 1;
        }

        // 2. Tartaric + Base route (60°C - 75°C): 1x reducing_agent + 15% chemical_contaminant
        if (tartaricUL > 0 && baseUL > 0 && temp >= 60.0 && temp <= 75.0)
        {
            int maxReactPerTickUL = RNG.GetRandomInt(5000, 15001);
            int limitingUL = Math.Min(Math.Min(tartaricUL, baseUL), maxReactPerTickUL);
            if (limitingUL <= 0)
            {
                return 0;
            }

            int producedUL = Mathf.RoundToInt(limitingUL * 1.2f);
            int contaminantUL = Mathf.RoundToInt(limitingUL * 0.15f);
            int reducingUL = container.GetTagReadonly(reducingPart).GetInt();

            container.ModifyTag(Liquid.GetCurrentPartFromId("tartaric_acid"), s => s.Enable().SetInt(tartaricUL - limitingUL), skipValidate: true);
            container.ModifyTag(Liquid.GetCurrentPartFromId("base"), s => s.Enable().SetInt(baseUL - limitingUL), skipValidate: true);
            container.ModifyTag(reducingPart, s => s.Enable().SetInt(reducingUL + producedUL), skipValidate: true);

            string chemPart = Liquid.GetCurrentPartFromId("chemical_contaminant");
            if (contaminantUL > 0 && !string.IsNullOrEmpty(chemPart))
            {
                int currentContaminantUL = container.GetTagReadonly(chemPart).GetInt();
                container.ModifyTag(chemPart, s => s.Enable().SetInt(currentContaminantUL + contaminantUL), skipValidate: true);
            }

            WaterHelper.RemoveExcessLiquid(container);
            return 1;
        }

        // 3. Sodium + Acid route (90°C - 110°C): 1x reducing_agent + 15% heavy_metal
        if (sodiumUL > 0 && acidUL > 0 && temp >= 90.0 && temp <= 110.0)
        {
            int maxReactPerTickUL = RNG.GetRandomInt(5000, 15001);
            int limitingUL = Math.Min(Math.Min(sodiumUL, acidUL), maxReactPerTickUL);
            if (limitingUL <= 0)
            {
                return 0;
            }

            int producedUL = Mathf.RoundToInt(limitingUL * 1.0f);
            int contaminantUL = Mathf.RoundToInt(limitingUL * 0.15f);
            int reducingUL = container.GetTagReadonly(reducingPart).GetInt();

            container.ModifyTag(Liquid.GetCurrentPartFromId("sodium_suspension"), s => s.Enable().SetInt(sodiumUL - limitingUL), skipValidate: true);
            container.ModifyTag(Liquid.GetCurrentPartFromId("acid"), s => s.Enable().SetInt(acidUL - limitingUL), skipValidate: true);
            container.ModifyTag(reducingPart, s => s.Enable().SetInt(reducingUL + producedUL), skipValidate: true);

            string heavyMetalPart = Liquid.GetCurrentPartFromId("heavy_metal");
            if (contaminantUL > 0 && !string.IsNullOrEmpty(heavyMetalPart))
            {
                int currentContaminantUL = container.GetTagReadonly(heavyMetalPart).GetInt();
                container.ModifyTag(heavyMetalPart, s => s.Enable().SetInt(currentContaminantUL + contaminantUL), skipValidate: true);
            }

            return 1;
        }

        return 0;
    }
    // Turns starch into flocculant if the temperature is between 40°C and 50°C, and both starch and base are present in the container.
    private static int HandleStarchActivationReaction(GameItem container)
    {
        if (container == null)
        {
            return 0;
        }

        double temp = container.GetTagReadonly("CONTAINER_TEMP_TAG").GetDouble();
        if (temp < 40.0 || temp > 50.0)
        {
            return 0;
        }

        int starchPart = container.GetTagReadonly(Liquid.GetCurrentPartFromId("starch")).GetInt();
        int basePart = container.GetTagReadonly(Liquid.GetCurrentPartFromId("base")).GetInt();

        string starchTag = Liquid.GetCurrentPartFromId("starch");
        string baseTag = Liquid.GetCurrentPartFromId("base");
        string flocTag = Liquid.GetCurrentPartFromId("flocculant");

        // If starch is present under 3UL and base is present, convert all starch into flocculant.
        if (starchPart > 0 && starchPart < 3 && basePart > 0)
        {
            int currentFloc = container.GetTagReadonly(flocTag).GetInt();
            container.ModifyTag(starchTag, s => s.Enable().SetInt(0), skipValidate: true);
            container.ModifyTag(flocTag, s => s.Enable().SetInt(currentFloc + starchPart), skipValidate: true);
            return 1;
        }

        int sugarPart = container.GetTagReadonly(Liquid.GetCurrentPartFromId("sugar")).GetInt();
        string sugarTag = Liquid.GetCurrentPartFromId("sugar");
        string debrisTag = Liquid.GetCurrentPartFromId("debris");

        if (sugarPart > 0 && basePart > 0)
        {
            // Break down up to 2,500 uL of sugar per tick in the alkaline solution (requires a tiny 10:1 trace of base)
            int sugarBrokenDown = Math.Min(sugarPart, 2500);
            int baseCatalystUsed = Math.Min(basePart, Math.Min(1500, Math.Max(1, sugarBrokenDown / 10)));

            int currentDebris = container.GetTagReadonly(debrisTag).GetInt();

            container.ModifyTag(baseTag, s => s.Enable().SetInt(basePart - baseCatalystUsed), skipValidate: true);
            container.ModifyTag(debrisTag, s => s.Enable().SetInt(currentDebris + sugarBrokenDown + baseCatalystUsed), skipValidate: true);
            container.ModifyTag(sugarTag, s => s.Enable().SetInt(sugarPart - sugarBrokenDown), skipValidate: true);

            // Refresh basePart after consuming catalyst for the starch reaction below
            basePart -= baseCatalystUsed;
        }

        if (starchPart <= 0 || basePart <= 0)
        {
            return 0;
        }

        // Calculate 3:1 reaction rate per tick
        int maxBatches = Math.Min(starchPart / 3, basePart);
        int reactBase = Math.Min(maxBatches, 2500);
        int reactStarch = reactBase * 3;
        int totalReacted = reactStarch + reactBase;
        int flocYield = (int)(totalReacted * 0.65);
        int waterYield = (int)(totalReacted * 0.30);
        int mineralYield = totalReacted - flocYield - waterYield;

        int currentFlocculant = container.GetTagReadonly(flocTag).GetInt();
        int currentWater = container.GetTagReadonly(Liquid.GetCurrentPartFromId("water")).GetInt();
        int currentMineral = container.GetTagReadonly(Liquid.GetCurrentPartFromId("mineral")).GetInt();

        if (starchPart > 0 && basePart > 0)
        {
            container.ModifyTag(starchTag, s => s.Enable().SetInt(starchPart - reactStarch), skipValidate: true);
            container.ModifyTag(baseTag, s => s.Enable().SetInt(basePart - reactBase), skipValidate: true);
            container.ModifyTag(flocTag, s => s.Enable().SetInt(currentFlocculant + flocYield), skipValidate: true);
            container.ModifyTag(Liquid.GetCurrentPartFromId("water"), s => s.Enable().SetInt(currentWater + waterYield), skipValidate: true);
            container.ModifyTag(Liquid.GetCurrentPartFromId("mineral"), s => s.Enable().SetInt(currentMineral + mineralYield), skipValidate: true);
            return 1;
        }

        return 0;
    }

    private static int HandleFlocculation(GameItem container)
    {
        if (container == null)
        {
            return 0;
        }

        double temp = container.GetTagReadonly("CONTAINER_TEMP_TAG").GetDouble();
        if (temp < 50.0 || temp > 65.0)
        {
            return 0;
        }

        int waterUL = container.GetTagReadonly(Liquid.GetCurrentPartFromId("water")).GetInt();
        int flocculantUL = container.GetTagReadonly(Liquid.GetCurrentPartFromId("flocculant")).GetInt();
        int metalPart = container.GetTagReadonly(Liquid.GetCurrentPartFromId("heavy_metal")).GetInt();
        int chemicalPart = container.GetTagReadonly(Liquid.GetCurrentPartFromId("chemical_contaminant")).GetInt();
        int sodiumPart = container.GetTagReadonly(Liquid.GetCurrentPartFromId("sodium_suspension")).GetInt();
        int debrisPart = container.GetTagReadonly(Liquid.GetCurrentPartFromId("debris")).GetInt();

        long totalTargets = (long)metalPart + chemicalPart + sodiumPart;
        if (totalTargets <= 0)
        {
            return 0;
        }

        int maxUsefulStarch = (int)Math.Ceiling(totalTargets / 5.0);
        int tickCap = 1500;
        int reactStarch = Math.Min(flocculantUL, Math.Min(tickCap, maxUsefulStarch));
        long cleaningBudget = (long)(reactStarch * 5.0);

        int metalRemoved = (int)Math.Min(metalPart, cleaningBudget);
        cleaningBudget -= metalRemoved;

        int chemicalRemoved = (int)Math.Min(chemicalPart, cleaningBudget);
        cleaningBudget -= chemicalRemoved;

        int sodiumConverted = (int)Math.Min(sodiumPart, cleaningBudget);

        container.ModifyTag(Liquid.GetCurrentPartFromId("flocculant"), s => s.Enable().SetInt(flocculantUL - reactStarch), skipValidate: true);
        container.ModifyTag(Liquid.GetCurrentPartFromId("heavy_metal"), s => s.Enable().SetInt(metalPart - metalRemoved), skipValidate: true);
        container.ModifyTag(Liquid.GetCurrentPartFromId("chemical_contaminant"), s => s.Enable().SetInt(chemicalPart - chemicalRemoved), skipValidate: true);
        container.ModifyTag(Liquid.GetCurrentPartFromId("debris"), s => s.Enable().SetInt(debrisPart + metalRemoved + chemicalRemoved), skipValidate: true);

        if (sodiumConverted > 0)
        {
            container.ModifyTag(Liquid.GetCurrentPartFromId("sodium_suspension"), s => s.Enable().SetInt(sodiumPart - sodiumConverted), skipValidate: true);
            container.ModifyTag(Liquid.GetCurrentPartFromId("water"), s => s.Enable().SetInt(waterUL + sodiumConverted), skipValidate: true);
        }

        return 1;
    }
    private static int HandleFlocculantCleanup(GameItem container)
    {
        if (container == null)
        {
            return 0;
        }

        double temp = container.GetTagReadonly("CONTAINER_TEMP_TAG").GetDouble();
        int flocculantUL = container.GetTagReadonly(Liquid.GetCurrentPartFromId("flocculant")).GetInt();
        int acidUL = container.GetTagReadonly(Liquid.GetCurrentPartFromId("acid")).GetInt();

        int totalRemoved = 0;

        // 1. Acid Neutralization (1 part acid neutralizes 2 parts flocculant at any temperature)
        if (acidUL > 0 && flocculantUL > 0)
        {
            int maxPairs = Math.Min(flocculantUL / 2, acidUL);
            int reactAcid = Math.Min(1500, Math.Max(1, maxPairs));
            int reactFloc = Math.Min(flocculantUL, reactAcid * 2);

            acidUL -= reactAcid;
            flocculantUL -= reactFloc;
            totalRemoved += (reactAcid + reactFloc);

            container.ModifyTag(Liquid.GetCurrentPartFromId("acid"), s => s.Enable().SetInt(acidUL), skipValidate: true);
        }

        // 2. High-Heat Thermal Breakdown (> 85°C breaks remaining flocculant down)
        if (flocculantUL > 0 && temp > 85.0)
        {
            int heatBroken = Math.Min(flocculantUL, Math.Min(1500, Math.Max(1000, (int)(flocculantUL * 0.2))));
            flocculantUL -= heatBroken;
            totalRemoved += heatBroken;
        }

        if (totalRemoved <= 0)
        {
            return 0;
        }

        // Update remaining flocculant and convert neutralized volume into 90% Debris / 10% Mineral
        container.ModifyTag(Liquid.GetCurrentPartFromId("flocculant"), s => s.Enable().SetInt(flocculantUL), skipValidate: true);

        int currentDebris = container.GetTagReadonly(Liquid.GetCurrentPartFromId("debris")).GetInt();
        int currentMineral = container.GetTagReadonly(Liquid.GetCurrentPartFromId("mineral")).GetInt();

        int debrisYield = (int)(totalRemoved * 0.90);
        int mineralYield = totalRemoved - debrisYield;

        container.ModifyTag(Liquid.GetCurrentPartFromId("debris"), s => s.Enable().SetInt(currentDebris + debrisYield), skipValidate: true);
        container.ModifyTag(Liquid.GetCurrentPartFromId("mineral"), s => s.Enable().SetInt(currentMineral + mineralYield), skipValidate: true);

        return 1;
    }
    
    private sealed class WaterTracker
    {
        public int LastWaterUL;
        public bool HasSample;
    }
    
     private static readonly ConditionalWeakTable<GameItem, WaterTracker> WaterHistory =
        new ConditionalWeakTable<GameItem, WaterTracker>();
    
    private static int HandleSlagToSodium(GameItem container)
    {
        if (container == null)
        {
            return 0;
        }

        int currentWaterUL = container.GetTagReadonly(Liquid.GetCurrentPartFromId("water")).GetInt();
        WaterTracker tracker = WaterHistory.GetOrCreateValue(container);

        if (!tracker.HasSample)
        {
            tracker.LastWaterUL = currentWaterUL;
            tracker.HasSample = true;
            return 0;
        }

        int waterBoiledUL = Math.Max(0, tracker.LastWaterUL - currentWaterUL);
        tracker.LastWaterUL = currentWaterUL;

        if (waterBoiledUL <= 0)
        {
            return 0;
        }

        Liquid waterLiquid = Liquid.GetLiquidFromId("water");
        double temp = container.GetTagReadonly("CONTAINER_TEMP_TAG").GetDouble();
        if (waterLiquid != null && temp <= waterLiquid.boilingPoint)
        {
            return 0;
        }

        int slagPart = container.GetTagReadonly(Liquid.GetCurrentPartFromId(KnownLiquidsList.CalcinedSlag)).GetInt();
        int sodiumPart = container.GetTagReadonly(Liquid.GetCurrentPartFromId(KnownLiquidsList.SodiumSuspension)).GetInt();
        int maxSlagPerTickUL = RNG.GetRandomInt(5000, 10001);
        int slagToConsumeUL = Math.Min(slagPart, Math.Min(maxSlagPerTickUL, Math.Max(1, (int)Math.Round(waterBoiledUL * 0.25))));
        int sodiumToAddUL = Math.Min(2000, Math.Max(1, (int)Mathf.RoundToInt(slagToConsumeUL)));

        int currentSodiumPart = container.GetTagReadonly(Liquid.GetCurrentPartFromId(KnownLiquidsList.SodiumSuspension)).GetInt();

        if (slagToConsumeUL > 0 && sodiumToAddUL > 0)
        {
            container.ModifyTag(
                Liquid.GetCurrentPartFromId(KnownLiquidsList.CalcinedSlag),
                s => s.Enable().SetInt(slagPart - slagToConsumeUL),
                skipValidate: true
            );
            container.ModifyTag(
                Liquid.GetCurrentPartFromId(KnownLiquidsList.SodiumSuspension),
                s => s.Enable().SetInt(currentSodiumPart + sodiumToAddUL),
                skipValidate: true
            );
        }

        ItemFeature waterFeature = WaterFeatureHelper.GetWaterFeature(container);
        if (waterFeature != null)
        {
            WaterFeatureHelper.OnLiquidChanged(container, waterFeature.IsExposed());
        }

        return 1;
    }
    
    
    private sealed class SlagFloorTracker
    {
        public int HeavyMetalFloorUnitsPer10k;
        public int ChemContamFloorUnitsPer10k;

        public void Reset()
        {
            HeavyMetalFloorUnitsPer10k = 0;
            ChemContamFloorUnitsPer10k = 0;
        }
    }
    private static readonly ConditionalWeakTable<GameItem, SlagFloorTracker> SlagFloorHistory =
    new ConditionalWeakTable<GameItem, SlagFloorTracker>();

    private static int HandleSlagWaterScrubbing(GameItem container)
    {
        if (container == null)
        {
            return 0;
        }

        int minWaterUL = 10000000; // 10 L minimum water to start scrubbing

        string[] contaminants = KnownLiquidsList.SlagScrubContaminants;
        if (contaminants == null || contaminants.Length == 0)
        {
            return 0;
        }

        string mineralPart = Liquid.GetCurrentPartFromId("mineral");
        if (string.IsNullOrEmpty(mineralPart))
        {
            return 0;
        }

        int waterUL = container.GetTagReadonly(Liquid.GetCurrentPartFromId("water")).GetInt();
        double slagPerContaminantRatio = 0.05; // 0.05 uL slag per 1.0 uL contaminant removed
        int maxRemovePerLiquidUL = RNG.GetRandomInt(250, 501); // 250-500 uL maximum removal per liquid per tick
        int maxEffectiveWaterUL = 50000000; // 50 L maximum water to scale removal

        int effectiveWaterUL = Math.Clamp(waterUL, minWaterUL, maxEffectiveWaterUL);
        double batchScale = (double)effectiveWaterUL / minWaterUL;
        int stepCapUL = (int)Math.Min((long)int.MaxValue, (long)(maxRemovePerLiquidUL * batchScale));

        SlagFloorTracker floorState = SlagFloorHistory.GetOrCreateValue(container);

        int slagAvailableUL = container.GetTagReadonly(Liquid.GetCurrentPartFromId(KnownLiquidsList.CalcinedSlag)).GetInt();
        int heavyMetalUL = container.GetTagReadonly(Liquid.GetCurrentPartFromId("heavy_metal")).GetInt();
        int chemContamUL = container.GetTagReadonly(Liquid.GetCurrentPartFromId("chemical_contaminant")).GetInt();

        bool hasAnyContaminant = heavyMetalUL > 0 || chemContamUL > 0;
        if (!hasAnyContaminant)
        {
            for (int i = 0; i < contaminants.Length; i++)
            {
                string id = contaminants[i];
                if (!string.IsNullOrEmpty(id) && container.GetTagReadonly(Liquid.GetCurrentPartFromId(id)).GetInt() > 0)
                {
                    hasAnyContaminant = true;
                    break;
                }
            }
        }

        if (waterUL < minWaterUL || !hasAnyContaminant)
        {
            floorState.Reset();
            return 0;
        }

        if (floorState.HeavyMetalFloorUnitsPer10k <= 0)
        {
            floorState.HeavyMetalFloorUnitsPer10k = Math.Clamp(RNG.GetRandomInt(60, 81), 60, 80);
        }
        if (floorState.ChemContamFloorUnitsPer10k <= 0)
        {
            floorState.ChemContamFloorUnitsPer10k = Math.Clamp(RNG.GetRandomInt(50, 71), 50, 70);
        }

        long heavyMetalFloorUL = (long)waterUL * floorState.HeavyMetalFloorUnitsPer10k / 10000L;
        long chemContamFloorUL = (long)waterUL * floorState.ChemContamFloorUnitsPer10k / 10000L;

        // Cap total removable contamination across contaminants by available calcined_slag
        int remainingSlagBudgetContamUL = (int)Math.Min((long)int.MaxValue, (long)(slagAvailableUL / slagPerContaminantRatio));
        int totalRemovedUL = 0;

        for (int i = 0; i < contaminants.Length; i++)
        {
            if (remainingSlagBudgetContamUL <= 0) break;

            string id = contaminants[i];
            if (string.IsNullOrEmpty(id)) continue;

            int currentUL = container.GetTagReadonly(Liquid.GetCurrentPartFromId(id)).GetInt();
            if (currentUL <= 0) continue;

            string partTag = Liquid.GetCurrentPartFromId(id);
            if (string.IsNullOrEmpty(partTag)) continue;

            int allowedRemoveUL = Math.Min(currentUL, stepCapUL);

            // Enforce individual floor if this liquid is heavy_metal or chemical_contaminant
            if (id == "heavy_metal")
            {
                long removableUL = Math.Max(0L, (long)currentUL - heavyMetalFloorUL);
                allowedRemoveUL = (int)Math.Min(allowedRemoveUL, removableUL);
            }
            else if (id == "chemical_contaminant")
            {
                long removableUL = Math.Max(0L, (long)currentUL - chemContamFloorUL);
                allowedRemoveUL = (int)Math.Min(allowedRemoveUL, removableUL);
            }

            int removeUL = Math.Min(allowedRemoveUL, remainingSlagBudgetContamUL);
            if (removeUL <= 0) continue;

            int nextUL = Math.Max(0, currentUL - removeUL);
            container.ModifyTag(partTag, s => s.Enable().SetInt(nextUL), skipValidate: true);

            int currentMineralUL = container.GetTagReadonly(mineralPart).GetInt();
            int mineralYieldUL = (int)Math.Round(removeUL * 0.1);
            int nextMineralUL = Math.Max(0, currentMineralUL + mineralYieldUL);
            container.ModifyTag(mineralPart, s => s.Enable().SetInt(nextMineralUL), skipValidate: true);

            totalRemovedUL += removeUL;
            remainingSlagBudgetContamUL -= removeUL;
        }

        if (totalRemovedUL <= 0)
        {
            return 0;
        }

        int slagUsedUL = Math.Min(
            slagAvailableUL,
            Math.Max(1, (int)Math.Round(totalRemovedUL * slagPerContaminantRatio))
        );
        int nextSlagUL = Math.Max(0, slagAvailableUL - slagUsedUL);

        container.ModifyTag(
            Liquid.GetCurrentPartFromId(KnownLiquidsList.CalcinedSlag),
            s => s.Enable().SetInt(nextSlagUL),
            skipValidate: true
        );

        WaterHelper.RemoveExcessLiquid(container);

        return 1;
    }
}