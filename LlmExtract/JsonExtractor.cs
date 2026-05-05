using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace LlmExtract
{
    /// <summary>
    /// Extracts JSON blocks from raw LLM response text.
    /// Handles markdown fences, preamble text, and trailing explanations.
    /// </summary>
    internal static class JsonExtractor
    {
        // Matches ```json ... ``` or ``` ... ``` (with optional language identifier)
        private static readonly Regex FencePattern = new(
            @"```(?:json|JSON|Json|js|javascript)?\s*\n([\s\S]*?)```",
            RegexOptions.Compiled);

        /// <summary>
        /// Extract the first JSON object or array from the text.
        /// Priority: fenced blocks > bare JSON in text.
        /// </summary>
        internal static string? ExtractFirst(string text)
        {
            // Priority 1: Look inside markdown fences
            var fenced = ExtractFromFences(text);
            if (fenced != null)
                return fenced;

            // Priority 2: Find bare JSON in text (first { or [)
            return ExtractBareJson(text);
        }

        /// <summary>
        /// Extract all JSON blocks from the text.
        /// </summary>
        internal static IReadOnlyList<string> ExtractAllBlocks(string text)
        {
            var results = new List<string>();

            // Collect from fences
            var fenceMatches = FencePattern.Matches(text);
            foreach (Match match in fenceMatches)
            {
                var content = match.Groups[1].Value.Trim();
                if (LooksLikeJson(content))
                    results.Add(content);
            }

            if (results.Count > 0)
                return results;

            // Fall back to bare JSON extraction (find all)
            var remaining = text;
            while (remaining.Length > 0)
            {
                var json = ExtractBareJson(remaining);
                if (json == null)
                    break;

                results.Add(json);

                // Move past this JSON block
                var idx = remaining.IndexOf(json, StringComparison.Ordinal);
                if (idx < 0)
                    break;
                remaining = remaining.Substring(idx + json.Length);
            }

            return results;
        }

        /// <summary>
        /// Extract JSON from markdown fenced code blocks.
        /// </summary>
        private static string? ExtractFromFences(string text)
        {
            var match = FencePattern.Match(text);
            if (!match.Success)
                return null;

            var content = match.Groups[1].Value.Trim();
            return LooksLikeJson(content) ? content : null;
        }

        /// <summary>
        /// Extract a bare JSON object or array from text, handling preamble and trailing content.
        /// Uses brace/bracket counting to find the complete JSON boundary.
        /// </summary>
        private static string? ExtractBareJson(string text)
        {
            // Find the first { or [
            int start = -1;

            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '{' || text[i] == '[')
                {
                    start = i;
                    break;
                }
            }

            if (start < 0)
                return null;

            // Count braces/brackets to find the matching closer
            int depth = 0;
            bool inString = false;
            bool escaped = false;

            for (int i = start; i < text.Length; i++)
            {
                char c = text[i];

                if (escaped)
                {
                    escaped = false;
                    continue;
                }

                if (c == '\\' && inString)
                {
                    escaped = true;
                    continue;
                }

                if (c == '"')
                {
                    inString = !inString;
                    continue;
                }

                if (inString)
                    continue;

                if (c == '{' || c == '[')
                {
                    depth++;
                }
                else if (c == '}' || c == ']')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return text.Substring(start, i - start + 1);
                    }
                }
            }

            // Unclosed JSON — return what we have (might be repairable)
            return null;
        }

        private static bool LooksLikeJson(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return false;

            var trimmed = text.TrimStart();
            return trimmed.StartsWith("{") || trimmed.StartsWith("[");
        }
    }
}
