using MitmStudio.App.Models;
using System.Text.RegularExpressions;

namespace MitmStudio.App.Services;

public static class FilterExpressionService
{
    public static bool Matches(CapturedSession session, string? expression)
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            return true;
        }

        foreach (var group in OrGroups(expression))
        {
            if (Tokenize(group).All(token => MatchesTokenWithNegation(session, token)))
            {
                return true;
            }
        }

        return false;
    }

    public static bool MatchesRequest(string url, string host, string method, string? expression)
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            return true;
        }

        foreach (var group in OrGroups(expression))
        {
            if (Tokenize(group).All(token => MatchesRequestTokenWithNegation(url, host, method, token)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool MatchesTokenWithNegation(CapturedSession session, string token)
    {
        var negated = token.StartsWith('!');
        var normalized = negated ? token[1..] : token;
        var result = MatchesToken(session, normalized);
        return negated ? !result : result;
    }

    private static bool MatchesRequestTokenWithNegation(string url, string host, string method, string token)
    {
        var negated = token.StartsWith('!');
        var normalized = negated ? token[1..] : token;
        var result = MatchesRequestToken(url, host, method, normalized);
        return negated ? !result : result;
    }

    private static bool MatchesToken(CapturedSession session, string token)
    {
        if (token.StartsWith("re:", StringComparison.OrdinalIgnoreCase))
        {
            return RegexAny(session, token[3..]);
        }

        if (token.Equals("pinned", StringComparison.OrdinalIgnoreCase))
        {
            return session.IsPinned;
        }

        if (token.Equals("replay", StringComparison.OrdinalIgnoreCase))
        {
            return session.IsReplay;
        }

        if (token.Equals("live", StringComparison.OrdinalIgnoreCase))
        {
            return !session.IsReplay;
        }

        if (token.Equals("https", StringComparison.OrdinalIgnoreCase))
        {
            return session.IsHttps;
        }

        if (TrySplit(token, out var field, out var value))
        {
            return field.ToLowerInvariant() switch
            {
                "host" => MatchValue(session.Host, value),
                "url" => MatchValue(session.Url, value),
                "method" => MatchValue(session.Method, value),
                "status" => MatchValue(session.StatusCode?.ToString(), value),
                "req" or "request" => MatchValue(session.RequestHeaders, value) || MatchValue(session.RequestBody, value),
                "res" or "response" => MatchValue(session.ResponseHeaders, value) || MatchValue(session.ResponseBody, value),
                "body" => MatchValue(session.RequestBody, value) || MatchValue(session.ResponseBody, value),
                "headers" or "header" => MatchValue(session.RequestHeaders, value) || MatchValue(session.ResponseHeaders, value),
                "note" => MatchValue(session.Note, value),
                "source" => MatchValue(session.Source, value),
                _ => ContainsAny(session, token)
            };
        }

        return ContainsAny(session, token);
    }

    private static bool MatchesRequestToken(string url, string host, string method, string token)
    {
        if (token.StartsWith("re:", StringComparison.OrdinalIgnoreCase))
        {
            return RegexMatch(url, token[3..]) || RegexMatch(host, token[3..]) || RegexMatch(method, token[3..]);
        }

        if (token.Equals("https", StringComparison.OrdinalIgnoreCase))
        {
            return url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
        }

        if (TrySplit(token, out var field, out var value))
        {
            return field.ToLowerInvariant() switch
            {
                "host" => MatchValue(host, value) || HostMatches(value, host),
                "url" => MatchValue(url, value),
                "method" => MatchValue(method, value),
                _ => Contains(url, token) || Contains(host, token) || method.Equals(token, StringComparison.OrdinalIgnoreCase)
            };
        }

        return Contains(url, token) || Contains(host, token) || method.Equals(token, StringComparison.OrdinalIgnoreCase) || HostMatches(token, host);
    }

    private static bool ContainsAny(CapturedSession session, string value)
    {
        return Contains(session.Method, value)
            || Contains(session.Url, value)
            || Contains(session.Host, value)
            || Contains(session.Note, value)
            || Contains(session.StatusCode?.ToString(), value)
            || Contains(session.RequestHeaders, value)
            || Contains(session.ResponseHeaders, value)
            || Contains(session.RequestBody, value)
            || Contains(session.ResponseBody, value);
    }

    private static bool MatchValue(string? source, string value)
    {
        if (value.StartsWith("re:", StringComparison.OrdinalIgnoreCase))
        {
            return RegexMatch(source, value[3..]);
        }

        return Contains(source, value);
    }

    private static bool RegexAny(CapturedSession session, string pattern)
    {
        return RegexMatch(session.Method, pattern)
            || RegexMatch(session.Url, pattern)
            || RegexMatch(session.Host, pattern)
            || RegexMatch(session.Note, pattern)
            || RegexMatch(session.StatusCode?.ToString(), pattern)
            || RegexMatch(session.RequestHeaders, pattern)
            || RegexMatch(session.ResponseHeaders, pattern)
            || RegexMatch(session.RequestBody, pattern)
            || RegexMatch(session.ResponseBody, pattern);
    }

    private static bool RegexMatch(string? source, string pattern)
    {
        if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(pattern))
        {
            return false;
        }

        try
        {
            return Regex.IsMatch(source, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
        }
        catch
        {
            return false;
        }
    }

    private static bool Contains(string? source, string value)
    {
        return source?.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool TrySplit(string token, out string field, out string value)
    {
        var index = token.IndexOf(':');
        if (index <= 0 || index == token.Length - 1)
        {
            field = string.Empty;
            value = string.Empty;
            return false;
        }

        field = token[..index];
        value = token[(index + 1)..].Trim('"');
        return true;
    }

    private static IEnumerable<string> Tokenize(string expression)
    {
        return expression.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static IEnumerable<string> OrGroups(string expression)
    {
        return expression.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static bool HostMatches(string rule, string host)
    {
        return string.Equals(rule, host, StringComparison.OrdinalIgnoreCase)
            || (rule.StartsWith("*.") && host.EndsWith(rule[1..], StringComparison.OrdinalIgnoreCase));
    }
}
