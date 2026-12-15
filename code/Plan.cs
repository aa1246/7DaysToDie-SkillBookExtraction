using System;
namespace MarySkillBookExtraction
{
    internal static class Plan
    {
        internal const int Paper = 10, Glue = 2;
        internal struct Cell
        {
            internal int Type, Count, Capacity;
            internal bool CanDebit, CanStack, CanInsert;
            internal Cell(int type, int count, int capacity, bool debit, bool stack, bool insert)
            { Type = type; Count = count; Capacity = capacity; CanDebit = debit; CanStack = stack; CanInsert = insert; }
        }

        internal enum Result { Ok, NoLevel, Materials, Full }
        internal static Result Prepare(Cell[] current, int backpackCount, int paper, int glue, int book, int outputCapacity, int level, out Cell[] proposed)
        {
            proposed = null;
            if (level < 1) return Result.NoLevel;
            var next = (Cell[])current.Clone();
            if (!Spend(next, paper, Paper) || !Spend(next, glue, Glue)) return Result.Materials;
            for (var i = 0; i < backpackCount; i++)
            {
                if (next[i].Type == book && next[i].CanStack && next[i].Count < next[i].Capacity)
                {
                    next[i].Count++;
                    proposed = next;
                    return Result.Ok;
                }
            }
            for (var i = 0; i < backpackCount; i++)
            {
                if (!next[i].CanInsert || next[i].Count != 0) continue;
                next[i] = new Cell(book, 1, outputCapacity, false, true, true);
                proposed = next;
                return Result.Ok;
            }
            return Result.Full;
        }

        private static bool Spend(Cell[] slots, int type, int amount)
        {
            for (var i = 0; i < slots.Length && amount > 0; i++)
            {
                if (!slots[i].CanDebit || slots[i].Type != type) continue;
                var debit = Math.Min(slots[i].Count, amount);
                slots[i].Count -= debit;
                amount -= debit;
                if (slots[i].Count == 0) slots[i].Type = 0;
            }
            return amount == 0;
        }
    }
}
