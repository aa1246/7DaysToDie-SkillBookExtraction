using System;
using MarySkillBookExtraction;
using static MarySkillBookExtraction.Plan;
public class PlanTests
{
    static int checks;
    static void Check(bool ok) { if (!ok) throw new Exception("failed check " + checks); checks++; }
    static Cell C(int type, int count, bool canDebit = true, bool canStack = true, bool canInsert = true) => new Cell(type,count,20,canDebit,canStack,canInsert);
    public static void Main()
    {
        var player = new[] { C(1,20), C(3,19), C(2,4), C(1,20) };
        Check(Prepare(player,3,1,2,3,20,11,out var a) == Result.Ok);
        Check(a[0].Count == 10 && a[1].Count == 20 && a[2].Count == 2 && a[3].Count == 20);
        Check(player[0].Count == 20 && player[1].Count == 19 && player[2].Count == 4);
        Check(Prepare(player,3,1,2,3,20,0,out a) == Result.NoLevel && a == null);
        Check(Prepare(new[]{C(1,10),C(2,1)},2,1,2,3,20,1,out a) == Result.Materials && a == null);
        Check(Prepare(new[]{C(1,20),C(2,5)},2,1,2,3,20,1,out a) == Result.Full && a == null);
        Check(Prepare(new[]{C(1,10),C(2,5)},2,1,2,3,20,1,out a) == Result.Ok);
        Check(a[0].Type == 3 && a[0].Count == 1 && a[1].Count == 3);
        Check(Prepare(new[]{C(1,8),C(2,5),C(1,4),C(0,0)},2,1,2,3,20,1,out a) == Result.Ok);
        Check(a[0].Type == 3 && a[2].Count == 2 && a[3].Count == 0);
        Check(Prepare(new[]{C(1,9),C(2,5),C(1,4,false),C(0,0)},2,1,2,3,20,1,out a) == Result.Materials);
        Check(Prepare(new[]{C(1,20),C(2,5),C(3,20),C(0,0)},3,1,2,3,20,1,out a) == Result.Full);
        Check(Prepare(new[]{C(1,10,true,false,false),C(2,5),C(3,20),C(0,0)},3,1,2,3,20,1,out a) == Result.Full);
        Check(Prepare(new[]{C(1,11),C(2,3),C(0,0)},3,1,2,3,20,1,out a) == Result.Ok);
        Check(a[0].Count == 1 && a[1].Count == 1 && a[2].Type == 3);
        Check(Prepare(a,3,1,2,3,20,0,out var b) == Result.NoLevel && b == null);
        Console.WriteLine(checks + " atomic planning checks passed.");
    }
}
