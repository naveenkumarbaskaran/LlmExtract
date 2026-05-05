using System;

namespace LlmExtract
{
    /// <summary>
    /// Describes why JSON extraction failed.
    /// </summary>
    public enum ExtractionFailureReason
    {
        /// <summary>No JSON object or array was found in the text.</summary>
        NoJsonFound,

        /// <summary>JSON was found but could not be deserialized to the target type.</summary>
        DeserializationFailed,
    }

    /// <summary>
    /// Exception thrown when JSON extraction from LLM response text fails.
    /// Contains diagnostic information including the extracted JSON (if any)
    /// and the reason for failure.
    /// </summary>
    public class ExtractionException : Exception
    {
        /// <summary>Why the extraction failed.</summary>
        public ExtractionFailureReason Reason { get; }

        /// <summary>
        /// The raw JSON string that was extracted (after fence removal, preamble stripping,
        /// and repair attempts), or null if no JSON was found at all.
        /// Useful for debugging.
        /// </summary>
        public string? ExtractedJson { get; }

        /// <summary>
        /// Creates an ExtractionException.
        /// </summary>
        public ExtractionException(string message, string? extractedJson, ExtractionFailureReason reason, Exception? innerException = null)
            : base(message, innerException)
        {
            Reason = reason;
            ExtractedJson = extractedJson;
        }
    }
}
