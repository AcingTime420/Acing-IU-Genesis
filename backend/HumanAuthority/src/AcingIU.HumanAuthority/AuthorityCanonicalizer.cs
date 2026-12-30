using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AcingIU.HumanAuthority;

/// <summary>
/// Implements the Genesis v1 canonical JSON profile used by the Python Gateway.
/// This class is deterministic and stateless; it does not issue or claim grants.
/// </summary>
public static class AuthorityCanonicalizer
{
    private static readonly string[] BoundFields =
    [
        "subjectId", "agentId", "resource", "target", "action",
        "materialParameters", "scope", "policyVersion"
    ];

    private static readonly HashSet<string> RequiredProposalFields =
        new(BoundFields.Append("correlationId"), StringComparer.Ordinal);

    private static readonly HashSet<string> OptionalProposalFields =
        new(["deviceContext", "clientHints"], StringComparer.Ordinal);

    private static readonly HashSet<string> RequiredScopeFields =
        new(["allowedActions", "allowedResources", "allowedTargets", "maxInvocations"], StringComparer.Ordinal);

    private static readonly Regex IdentifierPattern =
        new("^[A-Za-z0-9][A-Za-z0-9._:@/\\-]{0,127}\\z", RegexOptions.CultureInvariant | RegexOptions.Compiled, TimeSpan.FromMilliseconds(100));

    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>Compute lowercase SHA-256 over the eight bound proposal fields.</summary>
    public static string ComputePayloadDigest(ReadOnlyMemory<byte> proposalJson)
    {
        using var document = ParseDocument(proposalJson);
        var proposal = document.RootElement;
        ValidateProposal(proposal);

        var bound = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var field in BoundFields)
        {
            bound.Add(field, GetRequired(proposal, field));
        }

        var canonical = CanonicalizeObject(bound);
        var bytes = StrictUtf8.GetBytes(canonical);
        if (bytes.Length > 65_536)
        {
            throw new AuthorityContractException("canonical JSON exceeds the byte limit");
        }

        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    /// <summary>
    /// Canonicalize a JSON value using UTF-8 lexical object-key ordering, preserved
    /// array order, exact decimal normalization and unescaped valid Unicode.
    /// </summary>
    public static string Canonicalize(JsonElement value)
    {
        var builder = new StringBuilder();
        AppendCanonical(builder, value);
        var result = builder.ToString();
        if (StrictUtf8.GetByteCount(result) > 65_536)
        {
            throw new AuthorityContractException("canonical JSON exceeds the byte limit");
        }

        return result;
    }

    internal static JsonDocument ParseDocument(ReadOnlyMemory<byte> json)
    {
        if (json.Length is 0 or > 65_536)
        {
            throw new AuthorityContractException("expected a bounded UTF-8 JSON document");
        }

        try
        {
            var document = JsonDocument.Parse(
                json,
                new JsonDocumentOptions
                {
                    AllowTrailingCommas = false,
                    CommentHandling = JsonCommentHandling.Disallow,
                    MaxDepth = 24
                });
            var budget = 8_192;
            try
            {
                ValidateTree(document.RootElement, 0, ref budget);
                return document;
            }
            catch
            {
                document.Dispose();
                throw;
            }
        }
        catch (JsonException exception)
        {
            throw new AuthorityContractException("invalid JSON document", exception);
        }
        catch (EncoderFallbackException exception)
        {
            throw new AuthorityContractException("invalid UTF-8 or Unicode string", exception);
        }
    }

    internal static void ValidateProposal(JsonElement proposal)
    {
        EnsureObject(proposal, RequiredProposalFields, OptionalProposalFields);
        foreach (var field in new[] { "subjectId", "agentId", "resource", "target", "action", "policyVersion", "correlationId" })
        {
            ValidateIdentifier(GetRequired(proposal, field), field);
        }

        if (GetRequired(proposal, "materialParameters").ValueKind != JsonValueKind.Object)
        {
            throw new AuthorityContractException("materialParameters must be an object");
        }

        foreach (var metadataName in OptionalProposalFields)
        {
            if (TryGet(proposal, metadataName, out var metadata) && metadata.ValueKind != JsonValueKind.Object)
            {
                throw new AuthorityContractException($"{metadataName} must be an object");
            }
        }

        ValidateScope(GetRequired(proposal, "scope"));
    }

    internal static void ValidateScope(JsonElement scope)
    {
        EnsureObject(scope, RequiredScopeFields, new HashSet<string>(StringComparer.Ordinal));
        foreach (var name in new[] { "allowedActions", "allowedResources", "allowedTargets" })
        {
            var array = GetRequired(scope, name);
            if (array.ValueKind != JsonValueKind.Array || array.GetArrayLength() is < 1 or > 64)
            {
                throw new AuthorityContractException($"invalid scope list: {name}");
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in array.EnumerateArray())
            {
                var identifier = ValidateIdentifier(item, name);
                if (!seen.Add(identifier))
                {
                    throw new AuthorityContractException($"repeated scope member: {name}");
                }
            }
        }

        var maxInvocations = GetRequired(scope, "maxInvocations");
        if (maxInvocations.ValueKind != JsonValueKind.Number ||
            CanonicalizeNumber(maxInvocations.GetRawText()) != "1")
        {
            throw new AuthorityContractException("an approval must be single-use");
        }
    }

    internal static JsonElement GetRequired(JsonElement value, string name)
    {
        if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty(name, out var result))
        {
            throw new AuthorityContractException($"missing required JSON member: {name}");
        }

        return result;
    }

    internal static bool TryGet(JsonElement value, string name, out JsonElement result)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in value.EnumerateObject())
            {
                if (StringComparer.Ordinal.Equals(property.Name, name))
                {
                    result = property.Value;
                    return true;
                }
            }
        }

        result = default;
        return false;
    }

    internal static string ValidateIdentifier(JsonElement value, string name)
    {
        if (value.ValueKind != JsonValueKind.String)
        {
            throw new AuthorityContractException($"invalid identifier: {name}");
        }

        var text = value.GetString();
        if (text is null || !IdentifierPattern.IsMatch(text))
        {
            throw new AuthorityContractException($"invalid identifier: {name}");
        }

        _ = StrictUtf8.GetByteCount(text);
        return text;
    }

    internal static void EnsureObject(
        JsonElement value,
        IReadOnlySet<string> required,
        IReadOnlySet<string> optional)
    {
        if (value.ValueKind != JsonValueKind.Object)
        {
            throw new AuthorityContractException("expected a JSON object");
        }

        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in value.EnumerateObject())
        {
            keys.Add(property.Name);
        }

        if (!required.IsSubsetOf(keys) || keys.Any(key => !required.Contains(key) && !optional.Contains(key)))
        {
            throw new AuthorityContractException("missing or undeclared JSON member");
        }
    }

    private static void ValidateTree(JsonElement value, int depth, ref int budget)
    {
        budget--;
        if (depth > 24 || budget < 0)
        {
            throw new AuthorityContractException("JSON exceeds the structural limits");
        }

        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
            {
                var names = new HashSet<string>(StringComparer.Ordinal);
                foreach (var property in value.EnumerateObject())
                {
                    _ = StrictUtf8.GetByteCount(property.Name);
                    if (!names.Add(property.Name))
                    {
                        throw new AuthorityContractException("duplicate JSON member");
                    }

                    ValidateTree(property.Value, depth + 1, ref budget);
                }

                break;
            }
            case JsonValueKind.Array:
                foreach (var item in value.EnumerateArray())
                {
                    ValidateTree(item, depth + 1, ref budget);
                }

                break;
            case JsonValueKind.String:
                _ = StrictUtf8.GetByteCount(value.GetString() ?? string.Empty);
                break;
            case JsonValueKind.Number:
                _ = CanonicalizeNumber(value.GetRawText());
                break;
            case JsonValueKind.True:
            case JsonValueKind.False:
            case JsonValueKind.Null:
                break;
            default:
                throw new AuthorityContractException("unsupported JSON token");
        }
    }

    private static string CanonicalizeObject(IReadOnlyDictionary<string, JsonElement> properties)
    {
        var ordered = properties.Keys.ToList();
        ordered.Sort(Utf8KeyComparer.Instance);

        var builder = new StringBuilder();
        builder.Append('{');
        for (var index = 0; index < ordered.Count; index++)
        {
            if (index > 0)
            {
                builder.Append(',');
            }

            var key = ordered[index];
            AppendString(builder, key);
            builder.Append(':');
            AppendCanonical(builder, properties[key]);
        }

        builder.Append('}');
        return builder.ToString();
    }

    private static void AppendCanonical(StringBuilder builder, JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
            {
                var properties = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
                foreach (var property in value.EnumerateObject())
                {
                    if (!properties.TryAdd(property.Name, property.Value))
                    {
                        throw new AuthorityContractException("duplicate JSON member");
                    }
                }

                builder.Append(CanonicalizeObject(properties));
                break;
            }
            case JsonValueKind.Array:
            {
                builder.Append('[');
                var first = true;
                foreach (var item in value.EnumerateArray())
                {
                    if (!first)
                    {
                        builder.Append(',');
                    }

                    first = false;
                    AppendCanonical(builder, item);
                }

                builder.Append(']');
                break;
            }
            case JsonValueKind.String:
                AppendString(builder, value.GetString() ?? string.Empty);
                break;
            case JsonValueKind.Number:
                builder.Append(CanonicalizeNumber(value.GetRawText()));
                break;
            case JsonValueKind.True:
                builder.Append("true");
                break;
            case JsonValueKind.False:
                builder.Append("false");
                break;
            case JsonValueKind.Null:
                builder.Append("null");
                break;
            default:
                throw new AuthorityContractException("unsupported JSON token");
        }
    }

    private static void AppendString(StringBuilder builder, string value)
    {
        _ = StrictUtf8.GetByteCount(value);
        builder.Append('"');
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            switch (character)
            {
                case '"':
                    builder.Append("\\\"");
                    break;
                case '\\':
                    builder.Append("\\\\");
                    break;
                case '\b':
                    builder.Append("\\b");
                    break;
                case '\f':
                    builder.Append("\\f");
                    break;
                case '\n':
                    builder.Append("\\n");
                    break;
                case '\r':
                    builder.Append("\\r");
                    break;
                case '\t':
                    builder.Append("\\t");
                    break;
                default:
                    if (character < 0x20)
                    {
                        builder.Append("\\u");
                        builder.Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        if (char.IsHighSurrogate(character))
                        {
                            if (index + 1 >= value.Length || !char.IsLowSurrogate(value[index + 1]))
                            {
                                throw new AuthorityContractException("invalid Unicode surrogate");
                            }

                            builder.Append(character);
                            builder.Append(value[++index]);
                        }
                        else if (char.IsLowSurrogate(character))
                        {
                            throw new AuthorityContractException("invalid Unicode surrogate");
                        }
                        else
                        {
                            builder.Append(character);
                        }
                    }

                    break;
            }
        }

        builder.Append('"');
    }

    private static string CanonicalizeNumber(string raw)
    {
        if (raw.Length is 0 or > 136)
        {
            throw new AuthorityContractException("numeric value exceeds the digest profile");
        }

        var exponentIndex = raw.IndexOfAny(['e', 'E']);
        var mantissa = exponentIndex < 0 ? raw : raw[..exponentIndex];
        var explicitExponent = 0;
        if (exponentIndex >= 0 &&
            !int.TryParse(raw[(exponentIndex + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out explicitExponent))
        {
            throw new AuthorityContractException("numeric exponent exceeds the digest profile");
        }

        var negative = mantissa.StartsWith("-", StringComparison.Ordinal);
        if (negative)
        {
            mantissa = mantissa[1..];
        }

        var decimalPoint = mantissa.IndexOf('.');
        var fractionLength = decimalPoint < 0 ? 0 : mantissa.Length - decimalPoint - 1;
        var decimalExponent = explicitExponent - fractionLength;
        if (decimalExponent is < -128 or > 128)
        {
            throw new AuthorityContractException("numeric value exceeds the digest profile");
        }

        var digits = decimalPoint < 0
            ? mantissa
            : mantissa.Remove(decimalPoint, 1);
        digits = digits.TrimStart('0');
        if (digits.Length == 0)
        {
            return "0";
        }

        string integerPart;
        string fractionPart;
        if (decimalExponent >= 0)
        {
            integerPart = digits + new string('0', decimalExponent);
            fractionPart = string.Empty;
        }
        else
        {
            var point = digits.Length + decimalExponent;
            if (point > 0)
            {
                integerPart = digits[..point];
                fractionPart = digits[point..];
            }
            else
            {
                integerPart = "0";
                fractionPart = new string('0', -point) + digits;
            }

            fractionPart = fractionPart.TrimEnd('0');
        }

        var sign = negative ? "-" : string.Empty;
        return fractionPart.Length == 0
            ? sign + integerPart
            : sign + integerPart + "." + fractionPart;
    }

    private sealed class Utf8KeyComparer : IComparer<string>
    {
        public static Utf8KeyComparer Instance { get; } = new();

        public int Compare(string? left, string? right)
        {
            if (ReferenceEquals(left, right))
            {
                return 0;
            }

            if (left is null)
            {
                return -1;
            }

            if (right is null)
            {
                return 1;
            }

            var leftBytes = StrictUtf8.GetBytes(left);
            var rightBytes = StrictUtf8.GetBytes(right);
            var limit = Math.Min(leftBytes.Length, rightBytes.Length);
            for (var index = 0; index < limit; index++)
            {
                var difference = leftBytes[index].CompareTo(rightBytes[index]);
                if (difference != 0)
                {
                    return difference;
                }
            }

            return leftBytes.Length.CompareTo(rightBytes.Length);
        }
    }
}

/// <summary>A malformed or unsupported authority contract payload.</summary>
public sealed class AuthorityContractException : Exception
{
    public AuthorityContractException(string message) : base(message)
    {
    }

    public AuthorityContractException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
