using System;
using System.Collections.Generic;

namespace MarySkillBookExtraction
{
    internal static class Names
    {
        private static readonly Dictionary<string,string> Exact = new Dictionary<string,string>(StringComparer.Ordinal);
        private static readonly Dictionary<string,string> IgnoreCase = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);

        static Names()
        {
            foreach (var book in Catalog.Tracks)
            {
                var key = OutputKey(book.Track);
                Exact.Add(key, book.StockMagazine);
                IgnoreCase.Add(key, book.StockMagazine);
            }
        }

        internal static string OutputKey(string track) => "maryExtracted" + track + "Book";
        internal static bool TryResolve(string key, bool ignoreCase, out string stockName)
        {
            stockName = null;
            return key != null && (ignoreCase ? IgnoreCase : Exact).TryGetValue(key, out stockName);
        }
    }
}
