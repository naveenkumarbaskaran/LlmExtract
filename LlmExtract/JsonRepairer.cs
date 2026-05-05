using System.Text;
using System.Text.RegularExpressions;

namespace LlmExtract
{
    /// <summary>
    /// Repairs common JSON syntax issues produced by LLMs:
    /// trailing commas, single quotes, JavaScript-style comments,
    /// unquoted keys, and other minor deviations from strict JSON.
    /// </summary>
    internal static class JsonRepairer
    {
        /// <summary>
        /// Attempt to repair malformed JSON text.
        /// </summary>
        /// <param name="json">Potentially malformed JSON string.</param>
        /// <returns>Repaired JSON string (best effort).</returns>
        internal static string Repair(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return json;

            var result = json;

            // 1. Remove single-line comments (// ...)
            result = RemoveSingleLineComments(result);

            // 2. Remove multi-line comments (/* ... */)
            result = RemoveMultiLineComments(result);

            // 3. Replace single quotes with double quotes (outside of double-quoted strings)
            result = ReplaceSingleQuotes(result);

            // 4. Remove trailing commas before } or ]
            result = RemoveTrailingCommas(result);

            // 5. Quote unquoted keys
            result = QuoteUnquotedKeys(result);

            return result;
        }

        /// <summary>
        /// Remove // comments that are not inside strings.
        /// </summary>
        private static string RemoveSingleLineComments(string json)
        {
            var sb = new StringBuilder(json.Length);
            bool inString = false;
            bool escaped = false;

            for (int i = 0; i < json.Length; i++)
            {
                char c = json[i];

                if (escaped)
                {
                    sb.Append(c);
                    escaped = false;
                    continue;
                }

                if (c == '\\' && inString)
                {
                    sb.Append(c);
                    escaped = true;
                    continue;
                }

                if (c == '"')
                {
                    inString = !inString;
                    sb.Append(c);
                    continue;
                }

                if (!inString && c == '/' && i + 1 < json.Length && json[i + 1] == '/')
                {
                    // Skip to end of line
                    while (i < json.Length && json[i] != '\n')
                        i++;
                    if (i < json.Length)
                        sb.Append('\n');
                    continue;
                }

                sb.Append(c);
            }

            return sb.ToString();
        }

        /// <summary>
        /// Remove /* */ comments that are not inside strings.
        /// </summary>
        private static string RemoveMultiLineComments(string json)
        {
            var sb = new StringBuilder(json.Length);
            bool inString = false;
            bool escaped = false;

            for (int i = 0; i < json.Length; i++)
            {
                char c = json[i];

                if (escaped)
                {
                    sb.Append(c);
                    escaped = false;
                    continue;
                }

                if (c == '\\' && inString)
                {
                    sb.Append(c);
                    escaped = true;
                    continue;
                }

                if (c == '"')
                {
                    inString = !inString;
                    sb.Append(c);
                    continue;
                }

                if (!inString && c == '/' && i + 1 < json.Length && json[i + 1] == '*')
                {
                    // Skip to */
                    i += 2;
                    while (i + 1 < json.Length && !(json[i] == '*' && json[i + 1] == '/'))
                        i++;
                    i++; // skip past '/'
                    continue;
                }

                sb.Append(c);
            }

            return sb.ToString();
        }

        /// <summary>
        /// Replace single-quoted strings with double-quoted strings.
        /// Only operates outside of existing double-quoted strings.
        /// </summary>
        private static string ReplaceSingleQuotes(string json)
        {
            var sb = new StringBuilder(json.Length);
            bool inDoubleQuote = false;
            bool inSingleQuote = false;
            bool escaped = false;

            for (int i = 0; i < json.Length; i++)
            {
                char c = json[i];

                if (escaped)
                {
                    sb.Append(c);
                    escaped = false;
                    continue;
                }

                if (c == '\\' && (inDoubleQuote || inSingleQuote))
                {
                    sb.Append(c);
                    escaped = true;
                    continue;
                }

                if (c == '"' && !inSingleQuote)
                {
                    inDoubleQuote = !inDoubleQuote;
                    sb.Append(c);
                    continue;
                }

                if (c == '\'' && !inDoubleQuote)
                {
                    inSingleQuote = !inSingleQuote;
                    sb.Append('"'); // Replace ' with "
                    continue;
                }

                sb.Append(c);
            }

            return sb.ToString();
        }

        // Matches trailing commas: , followed by whitespace then } or ]
        private static readonly Regex TrailingCommaPattern = new(
            @",(\s*[}\]])",
            RegexOptions.Compiled);

        /// <summary>
        /// Remove trailing commas before closing braces/brackets.
        /// </summary>
        private static string RemoveTrailingCommas(string json)
        {
            return TrailingCommaPattern.Replace(json, "$1");
        }

        // Matches unquoted keys: { key: or , key:
        // Key must be a valid JS identifier (letters, digits, underscore, $)
        private static readonly Regex UnquotedKeyPattern = new(
            @"(?<=[{,])\s*([a-zA-Z_$][a-zA-Z0-9_$]*)\s*:",
            RegexOptions.Compiled);

        /// <summary>
        /// Quote unquoted object keys (JavaScript-style identifiers).
        /// </summary>
        private static string QuoteUnquotedKeys(string json)
        {
            // Only apply if there are obvious unquoted keys
            // Be conservative to avoid breaking valid JSON
            return UnquotedKeyPattern.Replace(json, m =>
            {
                var key = m.Groups[1].Value;
                // Check if it's already quoted (the match shouldn't include quotes, but verify)
                var prefix = m.Value.Substring(0, m.Value.IndexOf(key));
                return $"{prefix}\"{key}\":";
            });
        }
    }
}
