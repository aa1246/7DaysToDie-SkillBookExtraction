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
                var id = "maryExtracted" + track + "Book";
                var item = ItemClass.GetItemClass(id);
                var progression = "crafting" + track;
                if (item == null || !Progression.ProgressionClasses.TryGetValue(progression, out var skill) || !skill.IsCrafting) continue;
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

        private static bool CapCount(XUiC_RecipeCraftCount __instance, ref int __result)
        {
            if (__instance.recipe == null || !Levels.ContainsKey(__instance.recipe)) return true;
            __result = 1;
            return false;
        }

        private static XUiC_RecipeEntry Entry(ItemActionEntryCraft action) => action.ItemController as XUiC_RecipeEntry;

        private static void Refresh(ItemActionEntryCraft __instance)
        {
            var entry = Entry(__instance);
            if (entry?.Recipe == null || !Levels.TryGetValue(entry.Recipe, out var track)) return;
            __instance.ActionName = L("lblMaryBookExtract");
            if (!__instance.Enabled) return;
            var player = entry.xui?.playerUI?.entityPlayer;
            var value = player?.Progression?.GetProgressionValue(track.Track);
            if (value == null || value.Level < 1 || !entry.IsCurrentWorkstation) __instance.Enabled = false;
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
                var result = Extract(entry, xui, player, track, out var oldLevel);
                GameManager.ShowTooltip(player, result == "maryBookComplete" ?
                    string.Format(L(result), oldLevel, oldLevel - 1) : L(result));
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning("[" + Module + "] Extraction rejected/rolled back: " + e);
                GameManager.ShowTooltip(player, L("maryBookFailed"));
            }
            return false;
        }

        private static string Extract(XUiC_RecipeEntry entry, XUi xui, EntityPlayerLocal player, RegisteredRecipe track, out int before)
        {
            before = 0;
            var game = GameManager.Instance;
            // No mod network grant or level-change packet; this is the native owner of both
            // the inventory and Progression serialized together by PlayerDataFile.FromPlayer.
            if (game?.World?.GetPrimaryPlayer() != player || !ready || !OutputTypes.Contains(entry.Recipe.itemValueType) ||
                global::SandboxOptions.SandboxOptionManager.GetInt(global::SandboxOptions.SandboxOptions.PointsPerMagazine) != 1)
                return "maryBookOffline";
            if (!entry.IsCurrentWorkstation || !xui.GetChildrenByType<XUiC_CraftingWindowGroup>().Exists(g =>
                g.WindowGroup != null && g.WindowGroup.isShowing && string.Equals(g.Workstation, Area, StringComparison.OrdinalIgnoreCase)
                && g.CraftingRequirementsValid(entry.Recipe))) return "maryBookWorkbench";
            var holding = player.inventory.GetHoldingPrimary();
            if (xui.IsUsingItemActionEntryUse || (holding != null && holding.IsActionRunning(player.inventory.holdingItemData.actionData[0])))
                return "maryBookBusy";
            var value = player.Progression.GetProgressionValue(track.Track);
            if (value == null || value.ProgressionClass?.IsCrafting != true || value.Level < 1) return "maryBookNeedLevel";
            before = value.Level;
            var bag = xui.PlayerInventory.GetBackpackItemStacks();
            var belt = xui.PlayerInventory.GetToolbeltItemStacks();
            var book = new ItemStack(new ItemValue(entry.Recipe.itemValueType), 1);
            var current = new Plan.Cell[bag.Length + belt.Length];
            for (var i = 0; i < current.Length; i++)
            {
                var inBag = i < bag.Length;
                var stack = inBag ? bag[i] : belt[i - bag.Length];
                var empty = stack == null || stack.IsEmpty();
                current[i] = empty ? new Plan.Cell(0, 0, 0, false, false, inBag) :
                    new Plan.Cell(stack.itemValue.type, stack.count, stack.itemValue.ItemClass.MaxCount,
                    !stack.itemValue.HasModSlots || !stack.itemValue.HasMods(), stack.CanStackWith(book), inBag);
            }

            var decision = Plan.Prepare(current, bag.Length, track.Costs, book.itemValue.type, book.itemValue.ItemClass.MaxCount, before, out var proposed);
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
                else if (cell.Type == book.itemValue.type && current[i].Type != cell.Type) target[index] = book.Clone();
                else
                {
                    target[index] = target[index].Clone();
                    target[index].count = cell.Count;
                }
                beltChanged |= i >= bag.Length;
            }

            committing = true;
            try
            {
                value.Level = before - 1;
                xui.PlayerInventory.SetBackpackItemStacks(nextBag);
                if (beltChanged) xui.PlayerInventory.SetToolbeltItemStacks(nextBelt);
                player.Progression.bProgressionStatsChanged = true;
                player.bPlayerStatsChanged = true;
            }
            catch
            {
                value.Level = before;
                xui.PlayerInventory.SetBackpackItemStacks(bag);
                if (beltChanged) xui.PlayerInventory.SetToolbeltItemStacks(belt);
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
        public static Dictionary<string, string> Read() => new Dictionary<string, string> { ["BooksPerExtraction"] = "1" };
        public static bool CanEdit() => false;
        public static void Apply(Dictionary<string, string> values) => throw new InvalidOperationException("每次固定提取 1 本。");
    }
}
