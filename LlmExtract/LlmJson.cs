using System;
using System.Collections.Generic;
using System.Text.Json;

namespace LlmExtract
{
    /// <summary>
    /// Static API for extracting structured JSON from raw LLM text responses.
    /// Handles markdown code fences, preamble text, trailing explanations,
    /// and minor JSON syntax issues (trailing commas, single quotes, comments).
    /// </summary>
    public static class LlmJson
    {
        /// <summary>
        /// Extract and deserialize a single JSON object/array from LLM response text.
        /// </summary>
        /// <typeparam name="T">The type to deserialize to.</typeparam>
        /// <param name="text">Raw LLM response text (may contain fences, preamble, etc.).</param>
        /// <param name="options">Optional <see cref="JsonSerializerOptions"/>.</param>
        /// <returns>Deserialized object.</returns>
        /// <exception cref="ExtractionException">When no JSON is found or deserialization fails.</exception>
        public static T Extract<T>(string text, JsonSerializerOptions? options = null)
        {
            if (TryExtract<T>(text, out var result, out var error, options))
                return result!;

            throw error!;
        }

        /// <summary>
        /// Try to extract and deserialize a JSON object/array from LLM response text.
        /// </summary>
        /// <typeparam name="T">The type to deserialize to.</typeparam>
        /// <param name="text">Raw LLM response text.</param>
        /// <param name="result">The deserialized object, or default if extraction fails.</param>
        /// <param name="error">Error details if extraction fails, null on success.</param>
        /// <param name="options">Optional <see cref="JsonSerializerOptions"/>.</param>
        /// <returns>True if extraction and deserialization succeeded.</returns>
        public static bool TryExtract<T>(
            string text,
            out T? result,
            out ExtractionException? error,
            JsonSerializerOptions? options = null)
        {
            result = default;
            error = null;

            if (string.IsNullOrWhiteSpace(text))
            {
                error = new ExtractionException("Input text is null or empty.", null, ExtractionFailureReason.NoJsonFound);
                return false;
            }

            // Step 1: Extract raw JSON string
            var rawJson = ExtractRaw(text);
            if (rawJson == null)
            {
                error = new ExtractionException("No JSON object or array found in the text.", null, ExtractionFailureReason.NoJsonFound);
                return false;
            }

            // Step 2: Try direct deserialization first (fast path)
            try
            {
                result = JsonSerializer.Deserialize<T>(rawJson, options ?? DefaultOptions);
                return true;
            }
            catch (JsonException)
            {
                // Fall through to repair
            }

            // Step 3: Repair and retry
            var repaired = JsonRepairer.Repair(rawJson);
            try
            {
                result = JsonSerializer.Deserialize<T>(repaired, options ?? DefaultOptions);
                return true;
            }
            catch (JsonException ex)
            {
                error = new ExtractionException(
                    $"Deserialization failed: {ex.Message}",
                    repaired,
                    ExtractionFailureReason.DeserializationFailed,
                    ex);
                return false;
            }
        }

        /// <summary>
        /// Extract the raw JSON string from LLM response text without deserializing.
        /// </summary>
        /// <param name="text">Raw LLM response text.</param>
        /// <returns>The extracted JSON string, or null if no JSON found.</returns>
        public static string? ExtractRaw(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            return JsonExtractor.ExtractFirst(text);
        }

        /// <summary>
        /// Extract and deserialize all JSON objects/arrays found in the text.
        /// Useful when the LLM response contains multiple JSON blocks.
        /// </summary>
        /// <typeparam name="T">The type to deserialize each JSON block to.</typeparam>
        /// <param name="text">Raw LLM response text.</param>
        /// <param name="options">Optional <see cref="JsonSerializerOptions"/>.</param>
        /// <returns>List of successfully deserialized objects.</returns>
        public static IReadOnlyList<T> ExtractAll<T>(string text, JsonSerializerOptions? options = null)
        {
            if (string.IsNullOrWhiteSpace(text))
                return Array.Empty<T>();

            var jsonBlocks = JsonExtractor.ExtractAllBlocks(text);
            var results = new List<T>();
            var opts = options ?? DefaultOptions;

            foreach (var block in jsonBlocks)
            {
                var toTry = block;
                // Try direct, then repaired
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    if (attempt == 1)
                        toTry = JsonRepairer.Repair(block);

                    try
                    {
                        // If it's an array, try to deserialize as List<T>
                        var trimmed = toTry.TrimStart();
                        if (trimmed.StartsWith("["))
                        {
                            var items = JsonSerializer.Deserialize<List<T>>(toTry, opts);
                            if (items != null)
                            {
                                results.AddRange(items);
                                break;
                            }
                        }
                        else
                        {
                            var item = JsonSerializer.Deserialize<T>(toTry, opts);
                            if (item != null)
                            {
                                results.Add(item);
                                break;
                            }
                        }
                    }
                    catch (JsonException)
                    {
                        // Try next attempt (repair) or skip
                    }
                }
            }

            return results;
        }

        private static readonly JsonSerializerOptions DefaultOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };
    }
}
