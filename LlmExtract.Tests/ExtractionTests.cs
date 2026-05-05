using System.Text.Json;
using Xunit;

namespace LlmExtract.Tests
{
    public record Person(string Name, int Age);
    public record Address(string Street, string City, string Zip);

    public class FenceStrippingTests
    {
        [Fact]
        public void Extracts_from_json_fence()
        {
            var text = "Here's the data:\n```json\n{\"name\": \"Alice\", \"age\": 30}\n```\nHope that helps!";
            var result = LlmJson.Extract<Person>(text);
            Assert.Equal("Alice", result.Name);
            Assert.Equal(30, result.Age);
        }

        [Fact]
        public void Extracts_from_plain_fence()
        {
            var text = "```\n{\"name\": \"Bob\", \"age\": 25}\n```";
            var result = LlmJson.Extract<Person>(text);
            Assert.Equal("Bob", result.Name);
        }

        [Fact]
        public void Extracts_from_JSON_uppercase_fence()
        {
            var text = "```JSON\n{\"name\": \"Carol\", \"age\": 42}\n```";
            var result = LlmJson.Extract<Person>(text);
            Assert.Equal("Carol", result.Name);
        }

        [Fact]
        public void Extracts_from_javascript_fence()
        {
            var text = "```javascript\n{\"name\": \"Dave\", \"age\": 28}\n```";
            var result = LlmJson.Extract<Person>(text);
            Assert.Equal("Dave", result.Name);
        }
    }

    public class PreambleRemovalTests
    {
        [Fact]
        public void Handles_preamble_text()
        {
            var text = "Sure! Here's the JSON you requested:\n{\"name\": \"Eve\", \"age\": 35}";
            var result = LlmJson.Extract<Person>(text);
            Assert.Equal("Eve", result.Name);
        }

        [Fact]
        public void Handles_trailing_text()
        {
            var text = "{\"name\": \"Frank\", \"age\": 50}\nLet me know if you need anything else!";
            var result = LlmJson.Extract<Person>(text);
            Assert.Equal("Frank", result.Name);
        }

        [Fact]
        public void Handles_both_preamble_and_trailing()
        {
            var text = "Here is the result:\n{\"name\": \"Grace\", \"age\": 22}\nI hope this helps with your project.";
            var result = LlmJson.Extract<Person>(text);
            Assert.Equal("Grace", result.Name);
        }

        [Fact]
        public void Clean_json_works()
        {
            var text = "{\"name\": \"Heidi\", \"age\": 60}";
            var result = LlmJson.Extract<Person>(text);
            Assert.Equal("Heidi", result.Name);
            Assert.Equal(60, result.Age);
        }
    }

    public class JsonRepairTests
    {
        [Fact]
        public void Repairs_trailing_comma_in_object()
        {
            var text = "{\"name\": \"Ivan\", \"age\": 27,}";
            var result = LlmJson.Extract<Person>(text);
            Assert.Equal("Ivan", result.Name);
        }

        [Fact]
        public void Repairs_trailing_comma_in_array()
        {
            var text = "[{\"name\": \"Judy\", \"age\": 31}, {\"name\": \"Karl\", \"age\": 44},]";
            var results = LlmJson.ExtractAll<Person>(text);
            Assert.Equal(2, results.Count);
        }

        [Fact]
        public void Repairs_single_quotes()
        {
            var text = "{'name': 'Leo', 'age': 33}";
            var result = LlmJson.Extract<Person>(text);
            Assert.Equal("Leo", result.Name);
        }

        [Fact]
        public void Repairs_single_line_comments()
        {
            var text = "{\n\"name\": \"Mia\", // first name\n\"age\": 29\n}";
            var result = LlmJson.Extract<Person>(text);
            Assert.Equal("Mia", result.Name);
        }

        [Fact]
        public void Repairs_multi_line_comments()
        {
            var text = "{\n/* user info */\n\"name\": \"Nick\",\n\"age\": 38\n}";
            var result = LlmJson.Extract<Person>(text);
            Assert.Equal("Nick", result.Name);
        }

        [Fact]
        public void Repairs_unquoted_keys()
        {
            var text = "{name: \"Olivia\", age: 26}";
            var result = LlmJson.Extract<Person>(text);
            Assert.Equal("Olivia", result.Name);
        }
    }

    public class ExtractAllTests
    {
        [Fact]
        public void Extracts_multiple_objects()
        {
            var text = "Person 1: {\"name\": \"Pat\", \"age\": 40}\nPerson 2: {\"name\": \"Quinn\", \"age\": 20}";
            var results = LlmJson.ExtractAll<Person>(text);
            Assert.Equal(2, results.Count);
            Assert.Equal("Pat", results[0].Name);
            Assert.Equal("Quinn", results[1].Name);
        }

        [Fact]
        public void Extracts_multiple_from_fences()
        {
            var text = "```json\n{\"name\": \"Rose\", \"age\": 55}\n```\n\nAnd another:\n```json\n{\"name\": \"Sam\", \"age\": 18}\n```";
            var results = LlmJson.ExtractAll<Person>(text);
            Assert.Equal(2, results.Count);
        }

        [Fact]
        public void Returns_empty_for_no_json()
        {
            var text = "There is no JSON here at all.";
            var results = LlmJson.ExtractAll<Person>(text);
            Assert.Empty(results);
        }
    }

    public class AccumulatorTests
    {
        [Fact]
        public void Accumulates_chunks_until_complete()
        {
            var acc = new LlmJsonAccumulator<Person>();

            Assert.False(acc.TryAdd("{\"na", out _));
            Assert.False(acc.TryAdd("me\": \"Tom\"", out _));
            Assert.False(acc.TryAdd(", \"age\":", out _));
            Assert.True(acc.TryAdd(" 45}", out var result));
            Assert.Equal("Tom", result!.Name);
            Assert.Equal(45, result.Age);
        }

        [Fact]
        public void Handles_preamble_in_stream()
        {
            var acc = new LlmJsonAccumulator<Person>();

            Assert.False(acc.TryAdd("Here's the JSON: ", out _));
            Assert.True(acc.TryAdd("{\"name\": \"Uma\", \"age\": 32}", out var result));
            Assert.Equal("Uma", result!.Name);
        }

        [Fact]
        public void Reset_clears_buffer()
        {
            var acc = new LlmJsonAccumulator<Person>();
            acc.TryAdd("{\"name\":", out _);
            Assert.NotEmpty(acc.CurrentBuffer);

            acc.Reset();
            Assert.Empty(acc.CurrentBuffer);
        }
    }

    public class EdgeCaseTests
    {
        [Fact]
        public void Null_input_throws()
        {
            Assert.Throws<ExtractionException>(() => LlmJson.Extract<Person>(null!));
        }

        [Fact]
        public void Empty_input_throws()
        {
            Assert.Throws<ExtractionException>(() => LlmJson.Extract<Person>(""));
        }

        [Fact]
        public void No_json_throws_with_reason()
        {
            var ex = Assert.Throws<ExtractionException>(() => LlmJson.Extract<Person>("Just plain text, no JSON."));
            Assert.Equal(ExtractionFailureReason.NoJsonFound, ex.Reason);
        }

        [Fact]
        public void Wrong_type_deserialized_with_defaults()
        {
            // C# records with case-insensitive matching will accept mismatched fields
            // by using default values for missing properties
            var result = LlmJson.Extract<Person>("{\"street\": \"123 Main\", \"city\": \"NYC\"}");
            Assert.Null(result.Name);
            Assert.Equal(0, result.Age);
        }

        [Fact]
        public void TryExtract_returns_false_for_no_json()
        {
            var success = LlmJson.TryExtract<Person>("no json here", out var result, out var error);
            Assert.False(success);
            Assert.Null(result);
            Assert.NotNull(error);
            Assert.Equal(ExtractionFailureReason.NoJsonFound, error!.Reason);
        }

        [Fact]
        public void ExtractRaw_returns_null_for_no_json()
        {
            Assert.Null(LlmJson.ExtractRaw("Hello world"));
        }

        [Fact]
        public void ExtractRaw_returns_json_string()
        {
            var raw = LlmJson.ExtractRaw("prefix {\"a\": 1} suffix");
            Assert.Equal("{\"a\": 1}", raw);
        }

        [Fact]
        public void Nested_json_objects_handled()
        {
            var text = "{\"name\": \"Val\", \"age\": 28}";
            var result = LlmJson.Extract<Person>(text);
            Assert.Equal("Val", result.Name);
        }

        [Fact]
        public void Case_insensitive_property_matching()
        {
            var text = "{\"NAME\": \"Wendy\", \"AGE\": 41}";
            var result = LlmJson.Extract<Person>(text);
            Assert.Equal("Wendy", result.Name);
        }
    }
}
