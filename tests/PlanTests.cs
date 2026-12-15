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
        Check(Prepare(player,3,Standard,3,20,11,out var a) == Result.Ok);
        Check(a[0].Count == 10 && a[1].Count == 20 && a[2].Count == 2 && a[3].Count == 20);
        Check(player[0].Count == 20 && player[1].Count == 19 && player[2].Count == 4);
        Check(Prepare(player,3,Standard,3,20,0,out a) == Result.NoLevel && a == null);
        Check(Prepare(new[]{C(1,10),C(2,1)},2,Standard,3,20,1,out a) == Result.Materials && a == null);
        Check(Prepare(new[]{C(1,20),C(2,5)},2,Standard,3,20,1,out a) == Result.Full && a == null);
        Check(Prepare(new[]{C(1,10),C(2,5)},2,Standard,3,20,1,out a) == Result.Ok);
        Check(a[0].Type == 3 && a[0].Count == 1 && a[1].Count == 3);
        Check(Prepare(new[]{C(1,8),C(2,5),C(1,4),C(0,0)},2,Standard,3,20,1,out a) == Result.Ok);
        Check(a[0].Type == 3 && a[2].Count == 2 && a[3].Count == 0);
        Check(Prepare(new[]{C(1,9),C(2,5),C(1,4,false),C(0,0)},2,Standard,3,20,1,out a) == Result.Materials);
        Check(Prepare(new[]{C(1,20),C(2,5),C(3,20),C(0,0)},3,Standard,3,20,1,out a) == Result.Full);
        Check(Prepare(new[]{C(1,10,true,false,false),C(2,5),C(3,20),C(0,0)},3,Standard,3,20,1,out a) == Result.Full);
        Check(Prepare(new[]{C(1,11),C(2,3),C(0,0)},3,Standard,3,20,1,out a) == Result.Ok);
        Check(a[0].Count == 1 && a[1].Count == 1 && a[2].Type == 3);
        Check(Prepare(a,3,Standard,3,20,0,out var b) == Result.NoLevel && b == null);
        var four = new[] { new Cost(1,4), new Cost(2,2), new Cost(4,1), new Cost(5,3) };
        var equipped = new[] { C(1,7), C(2,2), C(4,1), C(5,4), C(2,1) };
        Check(Prepare(equipped,4,four,3,20,11,out a) == Result.Ok);
        Check(a[0].Count == 3 && a[1].Type == 3 && a[1].Count == 1 && a[2].Count == 0 && a[3].Count == 1 && a[4].Count == 1);
        Check(equipped[0].Count == 7 && equipped[1].Count == 2 && equipped[2].Count == 1 && equipped[3].Count == 4);
        equipped[3] = C(5,2);
        Check(Prepare(equipped,4,four,3,20,11,out a) == Result.Materials && a == null);
        Check(equipped[0].Count == 7 && equipped[1].Count == 2 && equipped[2].Count == 1 && equipped[3].Count == 2);
        Check(Prepare(equipped,4,new[]{new Cost(1,4),new Cost(1,2)},3,20,11,out a) == Result.Invalid && a == null);
        Check(Prepare(equipped,4,new[]{new Cost(1,4),new Cost(5,0)},3,20,11,out a) == Result.Invalid && a == null);
        Check(Prepare(equipped,4,new[]{new Cost(1,4),new Cost(3,1)},3,20,11,out a) == Result.Invalid && a == null);
        Check(Prepare(equipped,9,four,3,20,11,out a) == Result.Invalid && a == null);
        Check(Prepare(equipped,4,Array.Empty<Cost>(),3,20,11,out a) == Result.Invalid && a == null);
        Console.WriteLine(checks + " atomic planning checks passed.");
    }
}
