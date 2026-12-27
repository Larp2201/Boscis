using System.Text;

namespace Boscis.Core
{
    /// <summary>Finds the useful bits in the page TikTok makes for showing a profile somewhere else (tiktok.com/embed/@name).</summary>
    public static class TellyFeed
    {
        /// <summary>The value that goes with a name: everything between its brackets, or "" when it isn't there.</summary>
        public static string Slice(string text, string name)
        {
            int at = text == null ? -1 : text.IndexOf("\"" + name + "\":", System.StringComparison.Ordinal);
            if (at < 0) return "";
            at += name.Length + 3;
            while (at < text.Length && char.IsWhiteSpace(text[at])) at++;
            if (at >= text.Length || text[at] != '{' && text[at] != '[') return "";
            int deep = 0;
            bool quoted = false;
            for (int i = at; i < text.Length; i++)
            {
                char c = text[i];
                if (quoted) { if (c == '\\') i++; else if (c == '"') quoted = false; continue; }
                if (c == '"') quoted = true;
                else if (c == '{' || c == '[') deep++;
                else if ((c == '}' || c == ']') && --deep == 0) return text.Substring(at, i - at + 1);
            }
            return "";
        }

        /// <summary>Only what the game's letters can show (no emoji), without who's tagged, and without spaces to spare.</summary>
        public static string Plain(string s, int most)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var b = new StringBuilder();
            foreach (var word in s.Split(' ', '\n', '\t'))
            {
                if (word.StartsWith("@")) continue;
                int from = b.Length;
                if (from > 0) b.Append(' ');
                int start = b.Length;
                foreach (char c in word) if (c >= ' ' && c < 0x250 && c != 0x7F) b.Append(c);
                if (b.Length == start) b.Length = from;
            }
            string r = b.ToString().Trim();
            return r.Length <= most ? r : r.Substring(0, most - 3).TrimEnd() + "...";
        }

        /// <summary>Breaks text into lines of at most so many letters.</summary>
        public static string Wrap(string s, int wide, int lines)
        {
            var b = new StringBuilder();
            int line = 0, n = 1;
            foreach (var word in s.Split(' '))
            {
                if (line > 0 && line + 1 + word.Length > wide)
                {
                    if (++n > lines) { b.Append("..."); break; }
                    b.Append('\n');
                    line = 0;
                }
                if (line > 0) { b.Append(' '); line++; }
                b.Append(word);
                line += word.Length;
            }
            return b.ToString();
        }
    }
}
