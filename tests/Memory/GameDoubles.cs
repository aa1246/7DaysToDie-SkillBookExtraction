// In-memory substitutes for game-only dependencies. These never implement the
// mod's decision, debit, insertion, registration or commit code.
using System.Reflection;

namespace HarmonyLib
{
    public class Harmony(string id)
    {
        public void Patch(MethodInfo info, HarmonyMethod prefix, HarmonyMethod postfix)
        {
            ArgumentNullException.ThrowIfNull(id);
        }
    }
    public class HarmonyMethod
    {
        public HarmonyMethod(Type t, string name)
        {
        }
    }
    public static class AccessTools
    {
        public static MethodInfo Method(Type t, string name) => t.GetMethod(name);
    }
}

namespace UnityEngine
{
    public static class Debug
    {
        public static void Log(string s)
        {
        }
        public static void LogWarning(string s) => throw new Exception(s);
    }
}

namespace SandboxOptions
{
    public enum SandboxOptions
    {
        PointsPerMagazine
    }
    public static class SandboxOptionManager
    {
        public static int Points = 1;
        public static int GetInt(SandboxOptions s) => Points;
    }
}

public interface IModApi
{
    void InitMod(Mod mod);
}

public class Mod
{
}

public static class TagGroup
{
    public struct Global
    {
    }
}

public struct FastTags<T>
{
    public static FastTags<T> Parse(string s) => default;
}

public class Recipe
{
    public int itemValueType, count, craftingTier, craftExpGain, unlockExpGain, craftingToolType;
    public float craftingTime;
    public bool UseIngredientModifier, IsTrackable;
    public string craftingArea;
    public FastTags<TagGroup.Global> tags;
    public readonly List<(ItemValue, int)> Items = new();
    public void AddIngredient(ItemValue item, int count) => Items.Add((item, count));
    public void Init()
    {
    }
}

public static class CraftingManager
{
    public static readonly List<Recipe> Recipes = new();
    public static void AddRecipe(Recipe r) => Recipes.Add(r);
    public static void ClearRecipe(Recipe r)
    {
        if (!Recipes.Remove(r))
            throw new Exception("Unpaired unregister");
    }
    public static void PostInit()
    {
    }
}

public static class Localization
{
    public static string Get(string key) => key;
    public static bool Exists(string key) => true;
}

public class ItemClass
{
    public int Id, MaxCount;
    public string Key;
    static Dictionary<string, ItemClass> byKey = new();
    static Dictionary<int, ItemClass> byId = new();
    public static void Register(string key, int capacity)
    {
        if (byKey.ContainsKey(key))
            return;
        var item = new ItemClass { Id = byKey.Count + 1, Key = key, MaxCount = capacity };
        byKey.Add(key, item);
        byId.Add(item.Id, item);
    }
    public static ItemClass Find(int id) => byId[id];
    public static ItemClass GetItemClass(string key) => byKey[key];
    public static ItemValue GetItem(string key) => new(byKey[key].Id);
    public string GetItemName() => Key;
    public string GetLocalizedItemName() => Key;
}

public class ItemValue(int id)
{
    public int type = id;
    public bool HasQuality, HasModSlots;
    public bool HasMods() => HasModSlots;
    public ItemClass ItemClass => ItemClass.Find(type);
    public bool IsEmpty() => type == 0;
    public ItemValue Clone() => new(type) { HasModSlots = HasModSlots, HasQuality = HasQuality };
}

public class ItemStack(ItemValue item, int n)
{
    public static readonly ItemStack Empty = new(null, 0);
    public ItemValue itemValue = item;
    public int count = n;
    public ItemStack Clone() => new(itemValue?.Clone(), count);
    public bool IsEmpty() => count == 0;
    public bool CanStackWith(ItemStack other, bool allowPartialStack) => itemValue.type == other.itemValue.type && count < itemValue.ItemClass.MaxCount;
}

public class GameManager
{
    public static bool IsDedicatedServer;
    public static GameManager Instance = new();
    public World World = new();
    public static string Message;
    public int Saves;
    public static void ShowTooltip(EntityPlayerLocal player, string text) => Message = text;
    public void TriggerSendOfLocalPlayerDataFile(float dt) => Saves++;
}

public class World
{
    public readonly EntityPlayerLocal Player = new();
    public EntityPlayerLocal GetPrimaryPlayer() => Player;
    public readonly Tile Tile = new();
    public Tile GetTileEntity(int pos) => Tile;
    public BlockValue GetBlock(int pos) => new();
}

public struct BlockValue
{
    public Block Block => Block.Shared;
}

public class Block
{
    public static readonly Block Shared = new();
    public string GetBlockName() => "workbench";
}

public class Tile
{
    public int ToWorldPos() => 0;
}

public class ProgressionClass
{
    public bool IsCrafting = true;
}

public class Skill
{
    public ProgressionClass ProgressionClass = new();
    public int Level;
}

public class Progression
{
    public static Dictionary<string, ProgressionClass> ProgressionClasses = new();
    public readonly Skill Current = new();
    public bool bProgressionStatsChanged;
    public Skill GetProgressionValue(string track)
    {
        if (!ProgressionClasses.ContainsKey(track))
            throw new Exception(track);
        return Current;
    }
}

public class EntityPlayerLocal
{
    public bool bPlayerStatsChanged;
    public Progression Progression = new();
    public Inventory inventory = new();
}

public class Holding
{
    public bool IsActionRunning(object action) => false;
}

public class Inventory
{
    public Inventory holdingItemData => this;
    public object[] actionData = new object[1];
    public Holding GetHoldingPrimary() => null;
}

public class PlayerUI
{
    public EntityPlayerLocal entityPlayer => GameManager.Instance.World.Player;
}

public class PlayerInventory
{
    public ItemStack[] Bag, Belt;
    public ItemStack[] GetBackpackItemStacks() => Bag;
    public ItemStack[] GetToolbeltItemStacks() => Belt;
    public void SetBackpackItemStacks(ItemStack[] value) => Bag = value;
    public void SetToolbeltItemStacks(ItemStack[] value) => Belt = value;
}

public class XUi
{
    public PlayerUI playerUI = new();
    public PlayerInventory PlayerInventory = new();
    public XUiM_Recipes Recipes = new();
    public bool IsUsingItemActionEntryUse;
    readonly XUiC_WorkstationWindowGroup[] windows = { new() };
    public T[] GetChildrenByType<T>() => (T[])(object)windows;
}

public class XUiM_Recipes
{
    public Recipe TrackedRecipe;
    public void GetRecipeCraftOutputCount()
    {
    }
    public static bool GetRecipeIsUnlocked(XUi ui, Recipe recipe) => true;
    public void ResetToPreviousTracked(EntityPlayerLocal player)
    {
    }
}

public class XUiC_CraftingQueue
{
    public void AddRecipeToCraft()
    {
    }
    public void AddRecipeToCraftAtIndex()
    {
    }
}

public class XUiC_RecipeCraftCount
{
    public Recipe recipe;
    public XUi xui;
    public int Count;
    public void calcMaxCraftable()
    {
    }
    public void RefreshCounts()
    {
    }
    public void ForceTextRefresh()
    {
    }
}

public class ItemActionEntryCraft
{
    public enum StateTypes
    {
        Other
    }
    public StateTypes state;
    public string otherMessage;
    public bool Enabled = true;
    public object ItemController;
    public XUiC_RecipeCraftCount craftCountControl;
    public void OnActivated()
    {
    }
    public void RefreshEnabled()
    {
    }
}

public class WindowGroup
{
    public bool isShowing = true;
    public WindowGroup Controller => this;
    public void SetAllChildrenDirty()
    {
    }
}

public class XUiC_RecipeEntry
{
    public Recipe Recipe;
    public XUi xui;
    public WindowGroup WindowGroup = new();
    public bool IsCurrentWorkstation = true;
}

public class XUiC_WorkstationWindowGroup
{
    public XUiC_WorkstationWindowGroup WorkstationData => this;
    public Tile TileEntity => GameManager.Instance.World.Tile;
    public WindowGroup WindowGroup = new();
    public string Workstation = "workbench";
    public bool CraftingRequirementsValid(Recipe r) => true;
}
