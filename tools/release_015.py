"""Apply the 0.1.4 -> 0.1.5 changes in a clean checkout before release checks."""
from pathlib import Path
from xml.etree import ElementTree as ET

root = Path(__file__).resolve().parents[1]
info = root / 'SkillBookExtraction/ModInfo.xml'
version = ET.parse(info).find('Version').get('value')
if version == '0.1.5':
    raise SystemExit(0)
assert version == '0.1.4'

def change(path, *pairs):
    file = root / path
    s = file.read_text()
    for before, after in pairs:
        assert s.count(before) == 1, (path, before)
        s = s.replace(before, after)
    file.write_text(s)

change('code/Plan.cs',
    ('            var remaining = quantity;', '''            // Preserve the native debit order whenever the output already fits.
            if (!InsertBooks(next, backpackCount, book, outputCapacity, quantity))
            {
                next = (Cell[])current.Clone();
                foreach (var cost in costs)
                    if (!SpendForSpace(next, backpackCount, cost.Type, (long)cost.Count * quantity)) return Result.Materials;
                if (!InsertBooks(next, backpackCount, book, outputCapacity, quantity)) return Result.Full;
            }
            proposed = next;
            return Result.Ok;
        }

        // For a single ingredient, spending the smallest eligible whole stacks first
        // frees the most backpack slots. Different ingredients never share a cell.
        private static bool SpendForSpace(Cell[] slots, int backpackCount, int type, long amount)
        {
            var usable = new List<int>();
            for (int i = 0; i < backpackCount; ++i)
                if (slots[i].Type == type && slots[i].CanDebit && slots[i].CanInsert && slots[i].Count > 0 && slots[i].Count <= amount)
                    usable.Add(i);
            usable.Sort((a, b) => slots[a].Count == slots[b].Count ? a.CompareTo(b) : slots[a].Count.CompareTo(slots[b].Count));
            foreach (int i in usable)
            {
                if (slots[i].Count > amount) break;
                amount -= slots[i].Count;
                slots[i].Count = slots[i].Type = 0;
            }
            return Spend(slots, type, amount);
        }

        private static bool InsertBooks(Cell[] next, int backpackCount, int book, int outputCapacity, int remaining)
        {'''),
    ('''            if (remaining != 0) return Result.Full;
            proposed = next;
            return Result.Ok;''', '            return remaining == 0;'),
    ('foreach (var cost in costs) Spend(projected, cost.Type,', 'foreach (var cost in costs) SpendForSpace(projected, backpackCount, cost.Type,'))

change('code/Extraction.cs',
    ('''                GameManager.ShowTooltip(player, result == "maryBookComplete" ?
                    string.Format(L(result), quantity, oldLevel, oldLevel - quantity) : L(result));''', '''                try
                {
                    GameManager.ShowTooltip(player, result == "maryBookComplete" ?
                        string.Format(L(result), quantity, oldLevel, oldLevel - quantity) : L(result));
                }
                catch (Exception e) { UnityEngine.Debug.LogWarning("[" + Module + "] Tooltip failed after result " + result + ": " + e); }'''),
    ('            game.TriggerSendOfLocalPlayerDataFile(0f);', '''            var completion = "maryBookComplete";
            try { game.TriggerSendOfLocalPlayerDataFile(0f); }
            catch (Exception e)
            {
                completion = "maryBookSaveWarning";
                UnityEngine.Debug.LogWarning("[" + Module + "] Committed. Native save notification failed: " + e);
            }'''),
    ('            return "maryBookComplete";', '            return completion;'))
change('SkillBookExtraction/Config/Localization.csv', ('maryBookFailed,', 'maryBookSaveWarning,Books crafted. Save notification failed. Check inventory before crafting again.,技能书已制作，但未能通知存档。请先查看背包，避免重复制作。,技能書已製作，但未能通知存檔。請先查看背包，避免重複製作。\nmaryBookFailed,'))
change('tests/PlanTests.cs', ('        foreach (var track in Catalog.Tracks)', '''        var medicine = new[] { new Cost(1,4), new Cost(2,1), new Cost(4,2) };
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
        foreach (var track in Catalog.Tracks)'''))
change('package.py', ("out=r.parent/'dist'", "out=r/'dist'"), ('-v0.1.4-', '-v0.1.5-'), ('2026,12,16','2026,12,19'))
change('CHANGELOG.md', ('## v0.1.4', '''## v0.1.5

- 满包时，若按原顺序扣料放不下书，优先用完背包里的小堆材料。腰带和受保护的物品不计为可用空格。
- 完成制作后通知存档失败会提示先检查背包，避免重复扣料和技能等级。界面刷新失败也不会把成功显示成失败。
- 保留 23 类杂志、原配方和每本消耗一级的规则。

## v0.1.4'''))
change(info, ('value="0.1.4"', 'value="0.1.5"'))
