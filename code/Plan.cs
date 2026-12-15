using System;
namespace MarySkillBookExtraction
{
    internal static class Plan
    {
        internal readonly struct Cost
        {
            internal readonly int Type, Count;
            internal Cost(int type, int count) { Type = type; Count = count; }
        }

        internal struct Cell
        {
            internal int Type, Count, Capacity;
            internal bool CanDebit, CanStack, CanInsert;
            internal Cell(int type, int count, int capacity, bool debit, bool stack, bool insert)
            { Type = type; Count = count; Capacity = capacity; CanDebit = debit; CanStack = stack; CanInsert = insert; }
        }

        internal enum Result { Ok, NoLevel, Materials, Full, Invalid }

        internal static bool ValidCosts(Cost[] costs, int book)
        {
            if (book <= 0 || costs == null || costs.Length < 2 || costs.Length > 4) return false;
            for (int i = 0; i < costs.Length; i++)
            {
                if (costs[i].Type <= 0 || costs[i].Type == book || costs[i].Count < 1) return false;
                for (int j = 0; j < i; j++) if (costs[j].Type == costs[i].Type) return false;
            }
            return true;
        }

        internal static Result Prepare(Cell[] current, int backpackCount, Cost[] costs, int book, int outputCapacity, int level, out Cell[] proposed)
        {
            proposed = null;
            if (current == null || backpackCount < 0 || backpackCount > current.Length || outputCapacity < 1 || !ValidCosts(costs, book))
                return Result.Invalid;
            if (level < 1) return Result.NoLevel;
            var next = (Cell[])current.Clone();
            foreach (var cost in costs)
                if (!Spend(next, cost.Type, cost.Count)) return Result.Materials;
            for (var i = 0; i < backpackCount; i++)
            {
                if (next[i].Type == book && next[i].CanStack && next[i].Count > 0 && next[i].Count < next[i].Capacity)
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
                if (!slots[i].CanDebit || slots[i].Type != type || slots[i].Count <= 0) continue;
                var debit = Math.Min(slots[i].Count, amount);
                slots[i].Count -= debit;
                amount -= debit;
                if (slots[i].Count == 0) slots[i].Type = 0;
            }
            return amount == 0;
        }
    }
}
