using System.Reflection;
using System.Runtime.CompilerServices;
using System.Collections;
using MarySkillBookExtraction;

public static class Stress
{
    const BindingFlags Fields = BindingFlags.NonPublic | BindingFlags.Static;
    static readonly Action Register = typeof(ModEntry).GetMethod("RegisterRecipes", Fields).CreateDelegate<Action>();
    static readonly Func<ItemActionEntryCraft, bool> Activate = typeof(ModEntry).GetMethod("Activate", Fields).CreateDelegate<Func<ItemActionEntryCraft, bool>>();
    static readonly IDictionary Registered = (IDictionary)typeof(ModEntry).GetField("Levels", Fields).GetValue(null);
    static readonly HashSet<int> OutputIDs = (HashSet<int>)typeof(ModEntry).GetField("OutputTypes", Fields).GetValue(null);
    static readonly IDictionary Exact = (IDictionary)typeof(Names).GetField("Exact", Fields).GetValue(null);
    static readonly IDictionary IgnoreCase = (IDictionary)typeof(Names).GetField("IgnoreCase", Fields).GetValue(null);

    static void Check(bool ok, string label)
    {
        if (!ok)
            throw new InvalidOperationException(label);
    }

    static void SetUp()
    {
        foreach (var track in Catalog.Tracks)
        {
            ItemClass.Register(Names.OutputKey(track.Track), 20);
            foreach (var ingredient in track.Ingredients)
                ItemClass.Register(ingredient.Id, 6000);
            Progression.ProgressionClasses.Add("crafting" + track.Track, new());
        }
        ItemClass.Register("filler", 100);
        new ModEntry().InitMod(new());
    }

    // Keep temporary recipe references out of the caller that triggers collection.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Rebuild(int count, WeakReference[] probes)
    {
        int j = 0;
        for (int pass = 0; pass < count; pass++)
        {
            bool enabled = pass % 5 != 4;
            SandboxOptions.SandboxOptionManager.Points = enabled ? 1 : 2;
            Register();
            int expected = enabled ? 23 : 0;
            Check(Registered.Count == expected && OutputIDs.Count == expected && CraftingManager.Recipes.Count == expected, "recipe/ID accumulation");
            if (pass % 5 == 0 && j < probes.Length)
                probes[j++] = new WeakReference(CraftingManager.Recipes[0]);
            if (!Names.TryResolve("maryExtractedMedicalBook", false, out _) || Names.TryResolve("unknown-" + pass, true, out _))
                throw new Exception("aliases");
        }
        Check(Exact.Count == 23 && IgnoreCase.Count == 23, "aliases accumulated");
        Check(j == probes.Length, "expected more recipe probes");
    }

    sealed class Case
    {
        readonly XUi ui = new();
        readonly ItemActionEntryCraft action;
        readonly Recipe recipe;
        readonly int quantity;
        readonly ItemStack[] bag = new ItemStack[45], belt = new ItemStack[10];
        readonly int[] initial;
        readonly bool success;
        readonly string result;

        public Case(Recipe r, int scenario)
        {
            recipe = r;
            quantity = scenario == 0 ? 3 : 1;
            action = new()
            {
                ItemController = new XUiC_RecipeEntry { Recipe = r, xui = ui },
                craftCountControl = new XUiC_RecipeCraftCount { recipe = r, xui = ui, Count = quantity }
            };
            Array.Fill(bag, new ItemStack(ItemClass.GetItem("filler"), 1));
            Array.Fill(belt, ItemStack.Empty);
            for (int i = 0; i < r.Items.Count; i++)
                bag[i] = new ItemStack(r.Items[i].Item1, r.Items[i].Item2 * 10);
            var paper = r.Items[0];
            switch (scenario)
            {
                case 0:
                    bag[^1] = ItemStack.Empty;
                    bag[^2] = new ItemStack(new(r.itemValueType), 19);
                    break; // split across existing and empty
                case 1:
                    bag[^1] = new ItemStack(paper.Item1, paper.Item2);
                    break; // retry small stack on full bag
                case 2:
                    break; // no insert allowed, even if belt has enough empty slots
                case 3:
                    bag[^1] = new ItemStack(new ItemValue(paper.Item1.type) { HasModSlots = true }, paper.Item2);
                    break; // protected stack
                case 4:
                    belt[0] = new ItemStack(paper.Item1, paper.Item2);
                    bag[0] = new ItemStack(ItemClass.GetItem("filler"), 1);
                    break; // freed belt cannot hold output
                case 5:
                    belt[0] = new ItemStack(paper.Item1, paper.Item2);
                    bag[0] = ItemStack.Empty;
                    break; // valid belt spend
                case 6:
                    bag[0] = ItemStack.Empty;
                    break; // missing ingredient
                case 7:
                    bag[^1] = new ItemStack(new(r.itemValueType), 19);
                    break; // full bag can stack
            }
            success = scenario is 0 or 1 or 5 or 7;
            result = success ? "maryBookComplete" : scenario == 6 ? "ttMissingCraftingResources" : "maryBookNeedSpace";
            initial = new int[r.Items.Count + 1];
            initial[0] = Total(bag, belt, r.itemValueType);
            for (int i = 0; i < r.Items.Count; i++)
                initial[i + 1] = Total(bag, belt, r.Items[i].Item1.type);
        }

        static int Total(ItemStack[] a, ItemStack[] b, int id)
        {
            int n = 0;
            foreach (var s in a)
                if (s.itemValue?.type == id)
                    n += s.count;
            foreach (var s in b)
                if (s.itemValue?.type == id)
                    n += s.count;
            return n;
        }

        public void Execute(bool deep)
        {
            var inv = ui.PlayerInventory;
            inv.Bag = bag;
            inv.Belt = belt;
            ui.Recipes.TrackedRecipe = recipe;
            var level = ui.playerUI.entityPlayer.Progression.Current;
            level.Level = 20;
            var previousSaves = GameManager.Instance.Saves;
            GameManager.Message = null;
            Check(!Activate(action) && GameManager.Message == result, "wrong outcome or forwarded to stock crafting");
            Check(GameManager.Instance.Saves - previousSaves == (success ? 1 : 0) && level.Level == 20 - (success ? quantity : 0), "level/save mismatch");
            if (!success)
                Check(ReferenceEquals(inv.Bag, bag) && ReferenceEquals(inv.Belt, belt), "failed write");
            Check(Total(inv.Bag, inv.Belt, recipe.itemValueType) == initial[0] + (success ? quantity : 0), "wrong output count");
            if (deep)
            {
                for (int i = 0; i < recipe.Items.Count; i++)
                {
                    var item = recipe.Items[i];
                    Check(Total(bag, belt, item.Item1.type) == initial[i + 1], "input mutated");
                    Check(Total(inv.Bag, inv.Belt, item.Item1.type) == initial[i + 1] - (success ? quantity * item.Item2 : 0), "debit mismatch");
                }
            }
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static long Batch(Case[] tests, int loops)
    {
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < loops; i++)
            foreach (var test in tests)
                test.Execute((i & 63) == 0);
        return GC.GetAllocatedBytesForCurrentThread() - allocated;
    }

    static long Heap()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        return GC.GetTotalMemory(true);
    }

    public static void Main()
    {
        const long heapLimit = 64L * 1024 * 1024;
        Check(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes == heapLimit, "Expected a 64 MiB GC heap limit, check the test runtime configuration");
        PlanTests.Main();
        SetUp();
        Console.WriteLine($"Runtime {Environment.Version}, GC available {GC.GetGCMemoryInfo().TotalAvailableMemoryBytes:N0} bytes");

        var probes = new WeakReference[2000];
        Rebuild(100, Array.Empty<WeakReference>());
        Rebuild(10000, probes);
        Heap();
        Check(probes.All(x => !x.IsAlive), "old recipes survived");
        Console.WriteLine($"10000 recipe registration cycles, 8000 enabled / 2000 disabled, {probes.Length} old recipes collected, alias tables {Exact.Count}/{IgnoreCase.Count}, disabled registry {Registered.Count}/{OutputIDs.Count}.");

        SandboxOptions.SandboxOptionManager.Points = 1;
        Register();
        var tests = CraftingManager.Recipes.SelectMany(r => Enumerable.Range(0, 8).Select(s => new Case(r, s))).ToArray();
        Check(tests.Length == 184, "case count");
        Batch(tests, 128);
        GameManager.Instance.Saves = 0;

        long[] retained = new long[10];
        long totalAllocated = 0;
        int gen0 = GC.CollectionCount(0);
        long baseline = Heap();
        for (int i = 0; i < retained.Length; i++)
        {
            totalAllocated += Batch(tests, 1000);
            retained[i] = Heap() - baseline;
            Check(Registered.Count == 23 && OutputIDs.Count == 23 && Exact.Count == 23 && IgnoreCase.Count == 23, "static caches grew");
            if (retained[i] >= 1024 * 1024)
                throw new InvalidOperationException($"Batch {i + 1} retained {retained[i]} bytes above baseline, expected less than 1 MiB");
        }
        Check(GameManager.Instance.Saves == 920_000, "commits");
        Console.WriteLine($"{tests.Length * 10000:N0} actual mod activations (simulated game objects), 23 recipes x 8 scenarios x 10000, 920000 successful, 690000 full/blocked, 230000 missing ingredients.");
        Console.WriteLine($"Cumulative thread allocations {totalAllocated:N0} bytes, mean {(double)totalAllocated / (tests.Length * 10000):N1} bytes per activation. Gen0 collections incl. manual samples {GC.CollectionCount(0) - gen0}.");
        Console.WriteLine($"Post-GC heap baseline {baseline:N0} bytes, deltas every 184000 activations [{string.Join(", ", retained)}] bytes.");
        Console.WriteLine("Managed harness only. No Unity heap, GPU, disk save, Harmony patch application, multiplayer or native inventory implementation.");
        GC.KeepAlive(tests);
        GC.KeepAlive(probes);
    }
}
