using System;
using System.Collections.Generic;
namespace MarySkillBookExtraction
{
    internal static class Plan
    {
        internal const int MaximumSelection = 10000;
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

        internal static Result Prepare(Cell[] current, int backpackCount, Cost[] costs, int book, int outputCapacity, int level, int quantity, out Cell[] proposed)
        {
            proposed = null;
            if (!Valid(current, backpackCount, costs, book, outputCapacity) || quantity < 1 || quantity > MaximumSelection)
                return Result.Invalid;
            if (level < quantity) return Result.NoLevel;
            var next = (Cell[])current.Clone();
            foreach (var cost in costs)
                if (!Spend(next, cost.Type, (long)cost.Count * quantity)) return Result.Materials;
            // Preserve the native debit order whenever the output already fits.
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
        {
            for (var i = 0; i < backpackCount && remaining > 0; i++)
            {
                if (next[i].Type != book || !next[i].CanStack || next[i].Count <= 0 || next[i].Count >= next[i].Capacity)
                    continue;
                var add = Math.Min(next[i].Capacity - next[i].Count, remaining);
                next[i].Count += add;
                remaining -= add;
            }
            for (var i = 0; i < backpackCount && remaining > 0; i++)
            {
                if (!next[i].CanInsert || next[i].Count != 0) continue;
                var add = Math.Min(outputCapacity, remaining);
                next[i] = new Cell(book, add, outputCapacity, false, true, true);
                remaining -= add;
            }
            return remaining == 0;
        }

        internal static int MaxCraftable(Cell[] current, int backpackCount, Cost[] costs, int book, int outputCapacity, int level)
        {
            if (!Valid(current, backpackCount, costs, book, outputCapacity) || level < 1) return 0;
            var limit = Math.Min(level, MaximumSelection);
            foreach (var cost in costs)
            {
                long held = 0;
                foreach (var cell in current)
                    if (cell.CanDebit && cell.Type == cost.Type && cell.Count > 0) held += cell.Count;
                limit = (int)Math.Min(limit, held / cost.Count);
            }

            // A larger quantity may free a material slot that a smaller quantity cannot free.
            // Therefore a binary search over backpack feasibility would be incorrect.
            var projected = (Cell[])current.Clone();
            // Space available after debiting the largest possible amount bounds every smaller amount.
            foreach (var cost in costs) SpendForSpace(projected, backpackCount, cost.Type, (long)cost.Count * limit);
            long totalSpace = 0;
            for (var i = 0; i < backpackCount; i++)
            {
                var s = projected[i];
                if (s.Count == 0 && s.CanInsert) totalSpace += outputCapacity;
                else if (s.Type == book && s.CanStack && s.Count > 0 && s.Count < s.Capacity) totalSpace += s.Capacity - s.Count;
            }
            limit = (int)Math.Min(limit, totalSpace);
            for (var quantity = limit; quantity >= 1; quantity--)
                if (Prepare(current, backpackCount, costs, book, outputCapacity, level, quantity, out _) == Result.Ok)
                    return quantity;
            return 0;
        }

        internal static bool SnapshotMatches<T>(T[] old, T[] now)
        {
            if (old == null || now == null || old.Length != now.Length) return false;
            for (var i = 0; i < old.Length; i++)
                if (!EqualityComparer<T>.Default.Equals(old[i], now[i])) return false;
            return true;
        }

        private static bool Valid(Cell[] current, int backpackCount, Cost[] costs, int book, int outputCapacity)
            => current != null && backpackCount >= 0 && backpackCount <= current.Length && outputCapacity > 0 && ValidCosts(costs, book);

        private static bool Spend(Cell[] slots, int type, long amount)
        {
            for (var i = 0; i < slots.Length && amount > 0; i++)
            {
                if (!slots[i].CanDebit || slots[i].Type != type || slots[i].Count <= 0) continue;
                var debit = (int)Math.Min(slots[i].Count, amount);
                slots[i].Count -= debit;
                amount -= debit;
                if (slots[i].Count == 0) slots[i].Type = 0;
            }
            return amount == 0;
        }
    }
}
