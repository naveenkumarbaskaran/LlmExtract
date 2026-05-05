# Contributing to LlmExtract

Thanks for your interest in contributing! Here's how to get started.

## Development Setup

```bash
git clone https://github.com/naveenkumarbaskaran/LlmExtract.git
cd LlmExtract
dotnet restore
dotnet build
```

## Running Tests

```bash
dotnet test
```

All tests should pass. Tests cover fence stripping, preamble removal, JSON repair, streaming accumulation, and edge cases.

## Making Changes

1. Fork the repo and create a feature branch from `main`
2. Make your changes with clear, descriptive commits
3. Add or update tests for any new functionality
4. Ensure all tests pass: `dotnet test`
5. Open a pull request against `main`

## Commit Messages

Follow [Conventional Commits](https://www.conventionalcommits.org/):

- `feat: add YAML extraction support`
- `fix: handle nested code fences in LLM responses`
- `test: add streaming accumulator edge case tests`
- `docs: update API reference for ExtractAll`

## Architecture Overview

```
LLM Response Text → [JsonExtractor] → Raw JSON → [JsonRepairer] → Clean JSON → Deserialize<T>
```

### Key Classes

- `LlmJson` — Public static API (`Extract`, `TryExtract`, `ExtractRaw`, `ExtractAll`)
- `JsonExtractor` — Fence stripping, preamble removal, brace-counting boundary detection
- `JsonRepairer` — Trailing commas, single quotes, JS comments, unquoted keys
- `LlmJsonAccumulator<T>` — Streaming chunk accumulation
- `ExtractionException` — Error details with reason and extracted JSON

## Adding New Repair Rules

1. Add a repair method in `JsonRepairer.cs`
2. Call it from `JsonRepairer.Repair()` in the correct order
3. Add tests in `LlmExtract.Tests/ExtractionTests.cs`

## Reporting Issues

- Use GitHub Issues with a clear title and reproduction steps
- Include the LLM response text that caused the failure (redact sensitive data)
- Include your .NET version and target framework

## License

By contributing, you agree that your contributions will be licensed under the MIT License.
