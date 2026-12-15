using System;
using System.Collections.Generic;
using HarmonyLib;

namespace MarySkillBookExtraction
{
    public sealed class ModEntry : IModApi
    {
        private const string Module = "MarySkillBookExtraction";
        private const string Area = "workbench";
        private static readonly FastTags<TagGroup.Global> RecipeTags = FastTags<TagGroup.Global>.Parse("isworkbench");
        private sealed class RegisteredRecipe
        {
            internal readonly string Track;
            internal readonly Plan.Cost[] Costs;
            internal RegisteredRecipe(string track, Plan.Cost[] costs) { Track = track; Costs = costs; }
        }
        private static readonly Dictionary<Recipe, RegisteredRecipe> Levels = new Dictionary<Recipe, RegisteredRecipe>();
        private static readonly HashSet<int> OutputTypes = new HashSet<int>();
        private static bool ready, committing;

        public void InitMod(Mod mod)
        {
            if (GameManager.IsDedicatedServer) return;
            var harmony = new Harmony("aa1246.mary.skillbookextraction");
            try
            {
                // Install the deny guards first. Only register recipes after every required patch succeeds.
                Patch(harmony, typeof(XUiC_CraftingQueue), nameof(XUiC_CraftingQueue.AddRecipeToCraft), nameof(BlockQueue));
                Patch(harmony, typeof(XUiC_CraftingQueue), nameof(XUiC_CraftingQueue.AddRecipeToCraftAtIndex), nameof(BlockQueue));
                Patch(harmony, typeof(Localization), nameof(Localization.Get), nameof(AliasItemTitle));
                Patch(harmony, typeof(Localization), nameof(Localization.Exists), nameof(AliasItemTitle));
                Patch(harmony, typeof(ItemClass), nameof(ItemClass.GetLocalizedItemName), nameof(ReadItemTitle), true);
                Patch(harmony, typeof(XUiM_Recipes), nameof(XUiM_Recipes.GetRecipeCraftOutputCount), nameof(KeepOutputOne));
                Patch(harmony, typeof(ItemActionEntryCraft), nameof(ItemActionEntryCraft.OnActivated), nameof(Activate));
                Patch(harmony, typeof(ItemActionEntryCraft), nameof(ItemActionEntryCraft.OnDisabledActivate), nameof(Disabled));
                Patch(harmony, typeof(ItemActionEntryCraft), nameof(ItemActionEntryCraft.RefreshEnabled), nameof(Refresh), true);
                Patch(harmony, typeof(XUiC_RecipeCraftCount), "calcMaxCraftable", nameof(CapCount));
                Patch(harmony, typeof(CraftingManager), nameof(CraftingManager.PostInit), nameof(RegisterRecipes));
                ready = true;
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[" + Module + "] Recipe hooks unavailable. Extraction disabled: " + e); }
        }

        private static void Patch(Harmony h, Type owner, string method, string patch, bool postfix = false)
        {
            var m = AccessTools.Method(owner, method) ?? throw new MissingMethodException(owner.FullName, method);
            var p = new HarmonyMethod(typeof(ModEntry), patch);
            h.Patch(m, prefix: postfix ? null : p, postfix: postfix ? p : null);
        }

        // WorldStaticData loads progression -> items -> recipes (all server-synced). This runs before
        // the stock recipe caches, after those item definitions have been loaded from the world host.
        private static void RegisterRecipes()
        {
            if (!ready) return;
            foreach (var old in Levels.Keys) CraftingManager.ClearRecipe(old);
            Levels.Clear();
            OutputTypes.Clear();
            if (global::SandboxOptions.SandboxOptionManager.GetInt(global::SandboxOptions.SandboxOptions.PointsPerMagazine) != 1) return;
            foreach (var spec in Catalog.Tracks)
            {
                var track = spec.Track;
                var id = Names.OutputKey(track);
                var item = ItemClass.GetItemClass(id);
                var progression = "crafting" + track;
                if (item == null || !Progression.ProgressionClasses.TryGetValue(progression, out var skill) || !skill.IsCrafting) continue;
                if (!Localization.Exists(spec.StockMagazine))
                {
                    UnityEngine.Debug.LogWarning("[" + Module + "] Skipping " + track + ": missing stock magazine title " + spec.StockMagazine);
                    continue;
                }
                // No XML recipes at all. A server without these items cannot opt this world in.
                OutputTypes.Add(item.Id);
                var costs = new Plan.Cost[spec.Ingredients.Length];
                var values = new ItemValue[spec.Ingredients.Length];
                for (int i = 0; i < spec.Ingredients.Length; i++)
                {
                    var ingredient = spec.Ingredients[i];
                    var value = ItemClass.GetItem(ingredient.Id);
                    if (value == null || value.IsEmpty() || value.HasQuality) continue;
                    values[i] = value;
                    costs[i] = new Plan.Cost(value.type, ingredient.Count);
                }
                if (!Plan.ValidCosts(costs, item.Id))
                {
                    UnityEngine.Debug.LogWarning("[" + Module + "] Skipping " + track + ": unavailable/invalid extraction ingredient in loaded world.");
                    continue;
                }
                var recipe = new Recipe { itemValueType = item.Id, count = 1, craftingArea = Area, craftingTier = -1,
                    craftingTime = 0f, craftExpGain = 0, unlockExpGain = 0, craftingToolType = 0,
                    UseIngredientModifier = false, IsTrackable = false, tags = RecipeTags };
                for (int i = 0; i < costs.Length; i++) recipe.AddIngredient(values[i], costs[i].Count);
                recipe.Init();
                Levels.Add(recipe, new RegisteredRecipe(progression, costs));
                CraftingManager.AddRecipe(recipe);
            }
            UnityEngine.Debug.Log("[" + Module + "] Registered " + Levels.Count + "/" + Catalog.Tracks.Length + " verified base-magazine recipes (world item definitions).");
        }

        private static bool BlockQueue(Recipe _recipe, ref bool __result)
        {
            if (_recipe == null || !OutputTypes.Contains(_recipe.itemValueType)) return true;
            __result = false;
            return false;
        }

        // Recipe name, ingredient-search/name lookup and inventory item name all retain the
        // distinct internal item ID and only resolve the title through the original localization.
        private static void AliasItemTitle(ref string _key, bool _caseInsensitive)
        {
            if (Names.TryResolve(_key, _caseInsensitive, out var stock)) _key = stock;
        }

        private static void ReadItemTitle(ItemClass __instance, ref string __result)
        {
            if (Names.TryResolve(__instance.GetItemName(), false, out var stock))
                __result = Localization.Get(stock);
        }

        private static bool KeepOutputOne(Recipe _recipe, ref int __result)
        {
            if (_recipe == null || !Levels.ContainsKey(_recipe)) return true;
            __result = 1;
            return false;
        }

        private static bool CapCount(XUiC_RecipeCraftCount __instance, ref int __result)
        {
            var recipe = __instance.recipe;
            if (recipe == null || !Levels.TryGetValue(recipe, out var tracked)) return true;
            // A floor of one matches the stock counter's disabled material case, so outside
            // the station or with no valid batch the player can still inspect per-book costs.
            __result = 1;
            var xui = __instance.xui;
            var player = xui?.playerUI?.entityPlayer;
            var inventory = xui?.PlayerInventory;
            if (player == null || inventory == null || !AtPlacedWorkbench(xui, recipe)) return false;
            var value = player.Progression?.GetProgressionValue(tracked.Track);
            if (value == null || value.Level <= 0) return false;
            var bag = inventory.GetBackpackItemStacks();
            var belt = inventory.GetToolbeltItemStacks();
            var book = new ItemStack(new ItemValue(recipe.itemValueType), 1);
            var current = Capture(bag, belt, book);
            __result = Math.Max(1, Plan.MaxCraftable(current, bag.Length, tracked.Costs,
                book.itemValue.type, book.itemValue.ItemClass.MaxCount, value.Level));
            return false;
        }

        private static XUiC_RecipeEntry Entry(ItemActionEntryCraft action) => action.ItemController as XUiC_RecipeEntry;

        private static void Refresh(ItemActionEntryCraft __instance)
        {
            var entry = Entry(__instance);
            if (entry?.Recipe == null || !Levels.TryGetValue(entry.Recipe, out var track)) return;
            __instance.ActionName = L("lblContextActionCraft");
            if (!__instance.Enabled) return;
            var xui = entry.xui;
            var player = xui?.playerUI?.entityPlayer;
            var value = player?.Progression?.GetProgressionValue(track.Track);
            var count = __instance.craftCountControl;
            if (value == null || count == null || count.recipe != entry.Recipe || count.Count < 1 ||
                count.Count > value.Level || !entry.IsCurrentWorkstation || !AtPlacedWorkbench(xui, entry.Recipe))
            {
                __instance.Enabled = false;
                return;
            }
            var inv = xui.PlayerInventory;
            var bag = inv.GetBackpackItemStacks();
            var belt = inv.GetToolbeltItemStacks();
            var book = new ItemStack(new ItemValue(entry.Recipe.itemValueType), 1);
            if (Plan.Prepare(Capture(bag, belt, book), bag.Length, track.Costs, book.itemValue.type,
                book.itemValue.ItemClass.MaxCount, value.Level, count.Count, out _) != Plan.Result.Ok)
                __instance.Enabled = false;
        }

        private static bool Disabled(ItemActionEntryCraft __instance)
        {
            var entry = Entry(__instance);
            if (entry?.Recipe == null || !Levels.ContainsKey(entry.Recipe)) return true;
            return Activate(__instance);
        }

        private static string L(string key) => Localization.Get(key);
        private static bool Activate(ItemActionEntryCraft __instance)
        {
            var entry = Entry(__instance);
            if (entry?.Recipe == null || !Levels.TryGetValue(entry.Recipe, out var track)) return true;
            var xui = entry.xui;
            var player = xui?.playerUI?.entityPlayer;
            if (player == null || committing) return false;
            try
            {
                var counter = __instance.craftCountControl;
                var quantity = counter != null && ReferenceEquals(counter.recipe, entry.Recipe) ? counter.Count : 0;
                var result = Craft(entry, xui, player, track, quantity, out var oldLevel);
                GameManager.ShowTooltip(player, result == "maryBookComplete" ?
                    string.Format(L(result), quantity, oldLevel, oldLevel - quantity) : L(result));
                // Native quantity/material handlers are re-run after either success or rejection.
                try
                {
                    counter?.RefreshCounts();
                    counter?.ForceTextRefresh();
                }
                catch (Exception e) { UnityEngine.Debug.LogWarning("[" + Module + "] Craft counter refresh failed: " + e); }
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning("[" + Module + "] Extraction rejected/rolled back: " + e);
                GameManager.ShowTooltip(player, L("maryBookFailed"));
            }
            return false;
        }

        private static bool AtPlacedWorkbench(XUi xui, Recipe recipe)
        {
            var world = GameManager.Instance?.World;
            if (xui == null || world == null || recipe == null || !string.Equals(recipe.craftingArea, Area, StringComparison.Ordinal))
                return false;
            foreach (var window in xui.GetChildrenByType<XUiC_WorkstationWindowGroup>())
            {
                var tile = window.WorkstationData?.TileEntity;
                if (window.WindowGroup == null || !window.WindowGroup.isShowing ||
                    !string.Equals(window.Workstation, Area, StringComparison.Ordinal) || tile == null) continue;
                var pos = tile.ToWorldPos();
                if (!ReferenceEquals(world.GetTileEntity(pos), tile)) continue;
                if (!string.Equals(world.GetBlock(pos).Block?.GetBlockName(), Area, StringComparison.Ordinal)) continue;
                if (window.CraftingRequirementsValid(recipe)) return true;
            }
            return false;
        }

        private static Plan.Cell[] Capture(ItemStack[] bag, ItemStack[] belt, ItemStack book)
        {
            var current = new Plan.Cell[bag.Length + belt.Length];
            for (var i = 0; i < current.Length; i++)
            {
                var inBag = i < bag.Length;
                var stack = inBag ? bag[i] : belt[i - bag.Length];
                var empty = stack == null || stack.IsEmpty();
                current[i] = empty ? new Plan.Cell(0, 0, 0, false, false, inBag) :
                    new Plan.Cell(stack.itemValue.type, stack.count, stack.itemValue.ItemClass.MaxCount,
                    !stack.itemValue.HasModSlots || !stack.itemValue.HasMods(),
                    stack.CanStackWith(book, allowPartialStack: true), inBag);
            }
            return current;
        }

        private static string Craft(XUiC_RecipeEntry entry, XUi xui, EntityPlayerLocal player, RegisteredRecipe track, int quantity, out int before)
        {
            before = 0;
            var game = GameManager.Instance;
            // No mod network grant or level-change packet; this is the native owner of both
            // the inventory and Progression serialized together by PlayerDataFile.FromPlayer.
            if (game?.World?.GetPrimaryPlayer() != player || !ready || !OutputTypes.Contains(entry.Recipe.itemValueType) ||
                global::SandboxOptions.SandboxOptionManager.GetInt(global::SandboxOptions.SandboxOptions.PointsPerMagazine) != 1)
                return "maryBookOffline";
            if (!entry.IsCurrentWorkstation || !AtPlacedWorkbench(xui, entry.Recipe)) return "maryBookWorkbench";
            if (quantity < 1 || quantity > Plan.MaximumSelection) return "maryBookBadQuantity";
            if (!XUiM_Recipes.GetRecipeIsUnlocked(xui, entry.Recipe)) return "maryBookOffline";
            var holding = player.inventory.GetHoldingPrimary();
            if (xui.IsUsingItemActionEntryUse || (holding != null && holding.IsActionRunning(player.inventory.holdingItemData.actionData[0])))
                return "maryBookBusy";
            var value = player.Progression.GetProgressionValue(track.Track);
            if (value == null || value.ProgressionClass?.IsCrafting != true || value.Level < quantity) return "maryBookNeedLevel";
            before = value.Level;
            var inv = xui.PlayerInventory;
            var bag = inv.GetBackpackItemStacks();
            var belt = inv.GetToolbeltItemStacks();
            var book = new ItemStack(new ItemValue(entry.Recipe.itemValueType), 1);
            var current = Capture(bag, belt, book);
            var decision = Plan.Prepare(current, bag.Length, track.Costs, book.itemValue.type,
                book.itemValue.ItemClass.MaxCount, before, quantity, out var proposed);
            if (decision == Plan.Result.Materials) return "maryBookNeedMaterials";
            if (decision == Plan.Result.Full) return "maryBookNeedSpace";
            if (decision == Plan.Result.NoLevel) return "maryBookNeedLevel";
            if (decision != Plan.Result.Ok) return "maryBookFailed";

            var nextBag = (ItemStack[])bag.Clone();
            var nextBelt = (ItemStack[])belt.Clone();
            var beltChanged = false;
            for (var i = 0; i < proposed.Length; i++)
            {
                if (proposed[i].Count == current[i].Count && proposed[i].Type == current[i].Type) continue;
                var target = i < bag.Length ? nextBag : nextBelt;
                var index = i < bag.Length ? i : i - bag.Length;
                var cell = proposed[i];
                if (cell.Count == 0) target[index] = ItemStack.Empty;
                else if (cell.Type == book.itemValue.type && current[i].Type != cell.Type)
                    target[index] = new ItemStack(book.itemValue.Clone(), cell.Count);
                else
                {
                    target[index] = target[index].Clone();
                    target[index].count = cell.Count;
                }
                beltChanged |= i >= bag.Length;
            }

            if (value.Level != before || !Plan.SnapshotMatches(bag, inv.GetBackpackItemStacks()) ||
                !Plan.SnapshotMatches(belt, inv.GetToolbeltItemStacks())) return "maryBookInventoryChanged";
            committing = true;
            try
            {
                value.Level = before - quantity;
                inv.SetBackpackItemStacks(nextBag);
                if (beltChanged) inv.SetToolbeltItemStacks(nextBelt);
                player.Progression.bProgressionStatsChanged = true;
                player.bPlayerStatsChanged = true;
            }
            catch
            {
                value.Level = before;
                inv.SetBackpackItemStacks(bag);
                if (beltChanged) inv.SetToolbeltItemStacks(belt);
                throw;
            }
            finally { committing = false; }

            // Ask the native stock save system to serialize both changes on its next tick.
            game.TriggerSendOfLocalPlayerDataFile(0f);
            try { entry.WindowGroup?.Controller?.SetAllChildrenDirty(); }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[" + Module + "] committed; UI refresh failed: " + e); }
            return "maryBookComplete";
        }
    }

    public static class MaryBridge
    {
        public static Dictionary<string, string> Read() => new Dictionary<string, string> { ["LevelsPerBook"] = "1" };
        public static bool CanEdit() => false;
        public static void Apply(Dictionary<string, string> values) => throw new InvalidOperationException("每本固定使用 1 级已读进度。");
    }
}
