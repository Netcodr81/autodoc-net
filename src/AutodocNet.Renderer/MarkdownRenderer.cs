using System.Net;
using AutodocNet.Core;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace AutodocNet.Renderer;

/// <summary>Renders Markdown with raw HTML disabled and unsafe link schemes removed.</summary>
public static class MarkdownRenderer
{
    /// <summary>Renders standalone Markdown as HTML.</summary>
    /// <param name="markdown">Markdown source.</param>
    /// <returns>Rendered HTML with links checked for supported schemes.</returns>
    public static string Render(string markdown) => Render(markdown, null, null);

    internal static string Render(string markdown, SiteContext? site, Guide? guide)
    {
        var pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().DisableHtml().Build();
        var document = Markdown.Parse(markdown ?? "", pipeline);
        Rewrite(document, site, guide);
        return Markdown.ToHtml(document, pipeline);
    }

    private static void Rewrite(MarkdownObject node, SiteContext? site, Guide? guide)
    {
        if (node is LinkInline link && link.Url is { } url)
        {
            var resolved = site is not null && guide is not null ? Resolve(url, site, guide, link.IsImage) : Safe(url);
            link.Url = resolved ?? "#";
            if (resolved is null) link.Title = "Unavailable link";
        }
        if (node is ContainerBlock block)
            foreach (var child in block) Rewrite(child, site, guide);
        if (node is LeafBlock leaf && leaf.Inline is not null) Rewrite(leaf.Inline, site, guide);
        if (node is ContainerInline inline)
            foreach (var child in inline) Rewrite(child, site, guide);
    }

    private static string? Safe(string value)
    {
        var decoded = Uri.UnescapeDataString(WebUtility.HtmlDecode(value)).Trim();
        if (decoded.Any(char.IsControl) || decoded.StartsWith("//", StringComparison.Ordinal) || decoded.StartsWith('\\')) return null;
        var colon = decoded.IndexOf(':');
        if (colon >= 0 && !decoded[..colon].Contains('/') && !decoded[..colon].Contains('\\'))
        {
            var scheme = decoded[..colon];
            if (!new[] { "http", "https", "mailto", "tel" }.Contains(scheme, StringComparer.OrdinalIgnoreCase)) return null;
        }
        return value;
    }

    private static string? Resolve(string value, SiteContext site, Guide guide, bool image)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var input = WebUtility.HtmlDecode(value).Trim();
        if (input.StartsWith('#')) return input;
        if (input.StartsWith("//", StringComparison.Ordinal)) return null;
        var colon = input.IndexOf(':');
        if (colon >= 0 && !input[..colon].Contains('/') && !input[..colon].Contains('\\'))
        {
            var scheme = input[..colon];
            if (scheme.Equals("http", StringComparison.OrdinalIgnoreCase) || scheme.Equals("https", StringComparison.OrdinalIgnoreCase) ||
                scheme.Equals("mailto", StringComparison.OrdinalIgnoreCase) || scheme.Equals("tel", StringComparison.OrdinalIgnoreCase))
                return input;
            Warn(site, guide, value, "Unsupported or unsafe link scheme");
            return null;
        }
        // Check the decoded form too: an encoded scheme or path must not bypass validation.
        var decoded = Uri.UnescapeDataString(input);
        if (decoded.Any(char.IsControl) || decoded.StartsWith("//", StringComparison.Ordinal) || decoded.StartsWith('\\'))
        {
            Warn(site, guide, value, "Unsafe link");
            return null;
        }
        var encodedColon = decoded.IndexOf(':');
        if (encodedColon >= 0 && !decoded[..encodedColon].Contains('/') && !decoded[..encodedColon].Contains('\\'))
        {
            Warn(site, guide, value, "Unsupported or unsafe link scheme");
            return null;
        }
        var hash = decoded.IndexOf('#');
        var fragment = hash >= 0 ? decoded[hash..] : "";
        var path = hash >= 0 ? decoded[..hash] : decoded;
        var query = path.IndexOf('?');
        if (query >= 0) path = path[..query];
        if (string.IsNullOrWhiteSpace(path)) return input;
        if (path.StartsWith('/') && !path.StartsWith("//", StringComparison.Ordinal))
        {
            var rootedGuide = site.GuideByPath(path.TrimStart('/'));
            if (rootedGuide is not null) return SiteGenerator.Relative(site.GuideUrl(guide)!, rootedGuide) + fragment;
            var rootedAsset = site.Asset(path.TrimStart('/'));
            if (rootedAsset is not null) return SiteGenerator.Relative(site.GuideUrl(guide)!, rootedAsset) + fragment;
            Warn(site, guide, value, "Broken guide link");
            return null;
        }
        var guidePath = guide.Path.Replace('\\', '/');
        var baseDir = guidePath.Contains('/') ? guidePath[..guidePath.LastIndexOf('/')] : "";
        var relative = string.IsNullOrEmpty(baseDir) ? path : baseDir + "/" + path;
        string? target = null;
        if (!string.IsNullOrWhiteSpace(site.Model.Root))
        {
            var root = Path.GetFullPath(site.Model.Root);
            var full = Path.GetFullPath(relative, root);
            if (!SiteGenerator.IsWithin(root, full) && !SiteGenerator.SamePath(root, full))
            {
                Warn(site, guide, value, "Guide link escapes the source root");
                return null;
            }
            target = site.GuideByPath(Path.GetRelativePath(root, full));
            if (target is null) target = site.Asset(full);
        }
        else target = site.GuideByPath(relative);
        if (target is null) target = site.GuideByPath(path);
        if (target is not null) return SiteGenerator.Relative(site.GuideUrl(guide)!, target) + fragment;
        if (image && !string.IsNullOrWhiteSpace(site.Model.Root))
        {
            Warn(site, guide, value, "Missing guide asset");
            return null;
        }
        Warn(site, guide, value, "Broken guide link");
        return null;
    }

    private static void Warn(SiteContext site, Guide guide, string target, string reason)
    {
        var message = $"{reason}: {target}";
        if (site.Model.Diagnostics.Any(x => x.Code == "broken-guide-link" && x.Message == message && x.Source.File == guide.Path)) return;
        site.Model.Diagnostics.Add(new Diagnostic { Code = "broken-guide-link", Message = message, Severity = "warning", Source = new SourceLocation { File = guide.Path, Line = 1 } });
    }
}
