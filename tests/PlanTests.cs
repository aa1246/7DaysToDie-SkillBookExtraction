using System;
using MarySkillBookExtraction;
using static MarySkillBookExtraction.Plan;
public class PlanTests
{
    static int checks;
    static void Check(bool ok) { if (!ok) throw new Exception("failed check " + checks); checks++; }
    static Cell C(int type, int count, bool canDebit = true, bool canStack = true, bool canInsert = true) => new Cell(type,count,20,canDebit,canStack,canInsert);
    static readonly Cost[] Standard = { new Cost(1,10), new Cost(2,2) };
    public static void Main()
    {
        var player = new[] { C(1,20), C(3,19), C(2,4), C(1,20) };
        Check(Prepare(player,3,Standard,3,20,11,1,out var a) == Result.Ok);
        Check(a[0].Count == 10 && a[1].Count == 20 && a[2].Count == 2 && a[3].Count == 20);
        Check(player[0].Count == 20 && player[1].Count == 19 && player[2].Count == 4);
        Check(Prepare(player,3,Standard,3,20,0,1,out a) == Result.NoLevel && a == null);
        Check(Prepare(new[]{C(1,10),C(2,1)},2,Standard,3,20,1,1,out a) == Result.Materials && a == null);
        Check(Prepare(new[]{C(1,20),C(2,5)},2,Standard,3,20,1,1,out a) == Result.Full && a == null);
        Check(Prepare(new[]{C(1,10),C(2,5)},2,Standard,3,20,1,1,out a) == Result.Ok);
        Check(a[0].Type == 3 && a[0].Count == 1 && a[1].Count == 3);
        Check(Prepare(new[]{C(1,8),C(2,5),C(1,4),C(0,0)},2,Standard,3,20,1,1,out a) == Result.Ok);
        Check(a[0].Type == 3 && a[2].Count == 2 && a[3].Count == 0);
        Check(Prepare(new[]{C(1,9),C(2,5),C(1,4,false),C(0,0)},2,Standard,3,20,1,1,out a) == Result.Materials);
        Check(Prepare(new[]{C(1,20),C(2,5),C(3,20),C(0,0)},3,Standard,3,20,1,1,out a) == Result.Full);
        Check(Prepare(new[]{C(1,10,true,false,false),C(2,5),C(3,20),C(0,0)},3,Standard,3,20,1,1,out a) == Result.Full);
        Check(Prepare(new[]{C(1,11),C(2,3),C(0,0)},3,Standard,3,20,1,1,out a) == Result.Ok);
        Check(a[0].Count == 1 && a[1].Count == 1 && a[2].Type == 3);
        Check(Prepare(a,3,Standard,3,20,0,1,out var b) == Result.NoLevel && b == null);
        var four = new[] { new Cost(1,4), new Cost(2,2), new Cost(4,1), new Cost(5,3) };
        var equipped = new[] { C(1,7), C(2,2), C(4,1), C(5,4), C(2,1) };
        Check(Prepare(equipped,4,four,3,20,11,1,out a) == Result.Ok);
        Check(a[0].Count == 3 && a[1].Type == 3 && a[1].Count == 1 && a[2].Count == 0 && a[3].Count == 1 && a[4].Count == 1);
        Check(equipped[0].Count == 7 && equipped[1].Count == 2 && equipped[2].Count == 1 && equipped[3].Count == 4);
        equipped[3] = C(5,2);
        Check(Prepare(equipped,4,four,3,20,11,1,out a) == Result.Materials && a == null);
        Check(equipped[0].Count == 7 && equipped[1].Count == 2 && equipped[2].Count == 1 && equipped[3].Count == 2);
        Check(Prepare(equipped,4,new[]{new Cost(1,4),new Cost(1,2)},3,20,11,1,out a) == Result.Invalid && a == null);
        Check(Prepare(equipped,4,new[]{new Cost(1,4),new Cost(5,0)},3,20,11,1,out a) == Result.Invalid && a == null);
        Check(Prepare(equipped,4,new[]{new Cost(1,4),new Cost(3,1)},3,20,11,1,out a) == Result.Invalid && a == null);
        Check(Prepare(equipped,9,four,3,20,11,1,out a) == Result.Invalid && a == null);
        Check(Prepare(equipped,4,Array.Empty<Cost>(),3,20,11,1,out a) == Result.Invalid && a == null);
        var material = new[] { new Cost(1,4), new Cost(2,2) };
        var stackable = new[] { C(1,17), C(2,10), C(3,19), C(0,0), C(0,0) };
        Check(Prepare(stackable,5,material,3,20,11,3,out a) == Result.Ok);
        Check(a[0].Count == 5 && a[1].Count == 4 && a[2].Count == 20 && a[3].Count == 2);
        Check(Prepare(stackable,5,material,3,20,2,3,out a) == Result.NoLevel && a == null);
        Check(Prepare(stackable,5,material,3,20,11,5,out a) == Result.Materials && a == null);
        Check(stackable[0].Count == 17 && stackable[1].Count == 10 && stackable[2].Count == 19);
        Check(MaxCraftable(stackable,5,material,3,20,11) == 4);
        Check(MaxCraftable(stackable,5,material,3,20,2) == 2);
        Check(Prepare(stackable,5,material,3,20,11,0,out a) == Result.Invalid && a == null);
        Check(Prepare(stackable,5,material,3,20,20000,10001,out a) == Result.Invalid && a == null);
        Check(Prepare(stackable,5,new[]{new Cost(1,int.MaxValue),new Cost(2,1)},3,20,100,3,out a) == Result.Materials && a == null);
        var full = new[] { C(1,8), C(2,5), C(4,1) };
        Check(Prepare(full,3,material,3,20,11,1,out a) == Result.Full && a == null);
        Check(Prepare(full,3,material,3,20,11,2,out a) == Result.Ok && a[0].Count == 2);
        Check(MaxCraftable(full,3,material,3,20,11) == 2);
        Check(MaxCraftable(full,3,material,3,20,1) == 0);
        var beltOnly = new[] { C(1,8), C(2,5), C(0,0) };
        Check(Prepare(beltOnly,2,material,3,20,11,1,out a) == Result.Full && a == null);
        var twoStacks = new[] { C(1,60), C(2,26), C(0,0), C(0,0), C(3,19) };
        var cheap = new[] { new Cost(1,1), new Cost(2,1) };
        Check(Prepare(twoStacks,5,cheap,3,20,30,23,out a) == Result.Ok);
        Check(a[2].Count == 20 && a[3].Count == 2 && a[4].Count == 20);
        Check(Prepare(a,5,cheap,3,20,7,3,out b) == Result.Ok && b[3].Count == 5);
        Check(SnapshotMatches(new[]{1,2},new[]{1,2}) && !SnapshotMatches(new[]{1,2},new[]{1,3}));
        Check(!SnapshotMatches(new[]{1,2},new[]{1}) && !SnapshotMatches(new[]{1,2},null));
        var medicine = new[] { new Cost(1,4), new Cost(2,1), new Cost(4,2) };
        foreach (var smaller in new[] { 0, 1 })
        {
            var bag = new[] { C(1,10), C(1,10), C(2,2), C(4,3) };
            bag[smaller] = C(1,4);
            Check(Prepare(bag,4,medicine,3,20,1,1,out a) == Result.Ok);
            Check(a[smaller].Type == 3 && a[smaller].Count == 1 && a[1-smaller].Count == 10);
            Check(a[2].Count == 1 && a[3].Count == 1 && bag[smaller].Count == 4);
            Check(MaxCraftable(bag,4,medicine,3,20,1) == 1);
        }
        var ordered = new[]{ C(1,10), C(1,4), C(2,2), C(4,3), C(0,0) };
        Check(Prepare(ordered,5,medicine,3,20,1,1,out a) == Result.Ok && a[0].Count == 6 && a[1].Count == 4);
        foreach (var protectedSlot in new[] { C(1,4,false), C(1,4,true,false,false) })
        {
            ordered[1] = protectedSlot;
            Check(Prepare(ordered,4,medicine,3,20,1,1,out a) == Result.Full && a == null);
            Check(MaxCraftable(ordered,4,medicine,3,20,1) == 0);
        }
        var beltPaper = new[] { C(1,10), C(2,3), C(4,3), C(1,4), C(0,0) };
        Check(MaxCraftable(beltPaper,3,medicine,3,20,1) == 0);
        var split = new[] { C(1,60), C(1,3), C(1,5), C(2,8), C(4,9) };
        Check(Prepare(split,5,medicine,3,1,2,2,out a) == Result.Ok && a[0].Count == 60 && a[1].Type == 3 && a[2].Type == 3);
        Check(MaxCraftable(split,5,medicine,3,1,4) == 2);
        foreach (var track in Catalog.Tracks)
        {
            var key = Names.OutputKey(track.Track);
            Check(Names.TryResolve(key,false,out string alias) && alias == track.StockMagazine);
            Check(Names.TryResolve(key.ToLowerInvariant(),true,out alias) && alias == track.StockMagazine);
            Check(!Names.TryResolve(key+"Desc",false,out alias));
            Check(!Names.TryResolve(track.StockMagazine,false,out alias));
        }
        Check(Names.TryResolve("maryExtractedMedicalBook",false,out var medical) && medical == "medicalSkillMagazine");
        Check(!Names.TryResolve(null,false,out _) && !Names.TryResolve("maryExtractedUnknownBook",false,out _) &&
            !Names.TryResolve("lblContextActionCraft",false,out _));
        Console.WriteLine(checks + " atomic planning checks passed.");
    }
}
