using System;
using System.Text;

namespace LlmExtract
{
    /// <summary>
    /// Accumulates streaming LLM chunks and emits deserialized objects
    /// as soon as complete JSON blocks are detected.
    /// </summary>
    /// <typeparam name="T">The type to deserialize each JSON block to.</typeparam>
    public class LlmJsonAccumulator<T>
    {
        private readonly StringBuilder _buffer = new();
        private readonly System.Text.Json.JsonSerializerOptions? _options;

        /// <summary>
        /// Creates a new accumulator with optional JSON serializer options.
        /// </summary>
        public LlmJsonAccumulator(System.Text.Json.JsonSerializerOptions? options = null)
        {
            _options = options;
        }

        /// <summary>
        /// Add a text chunk from the LLM stream.
        /// If a complete JSON object/array is detected, it is extracted and deserialized.
        /// </summary>
        /// <param name="chunk">Text chunk from the stream.</param>
        /// <param name="result">Deserialized result if a complete JSON block was found.</param>
        /// <returns>True if a result was emitted.</returns>
        public bool TryAdd(string chunk, out T? result)
        {
            result = default;

            if (string.IsNullOrEmpty(chunk))
                return false;

            _buffer.Append(chunk);

            var current = _buffer.ToString();
            var raw = LlmJson.ExtractRaw(current);

            if (raw == null)
                return false;

            // Verify the JSON block looks complete (balanced braces)
            if (!IsBalanced(raw))
                return false;

            if (LlmJson.TryExtract<T>(current, out result, out _, _options))
            {
                // Remove the consumed content from the buffer
                var idx = current.IndexOf(raw, StringComparison.Ordinal);
                if (idx >= 0)
                {
                    _buffer.Clear();
                    _buffer.Append(current.Substring(idx + raw.Length));
                }
                else
                {
                    _buffer.Clear();
                }
                return true;
            }

            return false;
        }

        /// <summary>
        /// Reset the accumulator, clearing any buffered text.
        /// </summary>
        public void Reset()
        {
            _buffer.Clear();
        }

        /// <summary>
        /// Get the current buffered text (for debugging).
        /// </summary>
        public string CurrentBuffer => _buffer.ToString();

        private static bool IsBalanced(string json)
        {
            int depth = 0;
            bool inString = false;
            bool escaped = false;

            foreach (char c in json)
            {
                if (escaped) { escaped = false; continue; }
                if (c == '\\' && inString) { escaped = true; continue; }
                if (c == '"') { inString = !inString; continue; }
                if (inString) continue;

                if (c == '{' || c == '[') depth++;
                if (c == '}' || c == ']') depth--;
            }

            return depth == 0;
        }
    }
}
