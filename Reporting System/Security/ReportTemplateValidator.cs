using System.Text.RegularExpressions;
using System.Xml;

namespace Reporting_System.Security;

// Validates .repx uploads before they reach storage. A .repx is XML, and a
// DevExpress report can carry embedded C# in a ScriptsSource attribute — on a
// multi-tenant service that accepts uploads from any self-registered company,
// that is a remote code execution path straight past every CompanyId check in
// the application. Script execution is denied globally in Program.cs; this
// rejects the file outright so such a template never gets stored in the first
// place.
public static class ReportTemplateValidator
{
    public const long MaxRepxBytes = 10 * 1024 * 1024;
    public const long MaxJsonBytes = 5 * 1024 * 1024;

    // A .repx here is a composite file, not a single XML document: the report
    // layout comes first, optionally followed by <separator name="..." /> and
    // further payload sections — an "eschema" JSON schema (XML), or a "poco"
    // section that is raw C# source, which is not XML at all and must never be
    // fed to an XML parser.
    //
    // Only the layout is deserialised into a report, so only the layout can
    // carry a script that would ever execute. Everything from the first
    // separator onward is payload this application neither parses nor compiles
    // (verified: nothing in the codebase reads these sections), so the scan
    // stops there.
    private static readonly Regex SeparatorMarker = new(@"<separator\b[^>]*/>", RegexOptions.Compiled);

    // Declarations are stripped so a layout section that itself spans several
    // concatenated documents still reads as one fragment stream.
    private static readonly Regex XmlDeclaration = new(@"<\?xml\b[^>]*\?>", RegexOptions.Compiled);

    // Returns null when the file is acceptable, otherwise the reason to show.
    public static string? ValidateRepx(IFormFile file)
    {
        if (file.Length == 0)
            return "The .repx file is empty.";

        if (file.Length > MaxRepxBytes)
            return $"That .repx file is {file.Length / 1024 / 1024} MB. The limit is {MaxRepxBytes / 1024 / 1024} MB.";

        if (!Path.GetExtension(file.FileName).Equals(".repx", StringComparison.OrdinalIgnoreCase))
            return "Only .repx report layout files can be uploaded.";

        string content;
        using (var reader = new StreamReader(file.OpenReadStream(), detectEncodingFromByteOrderMarks: true))
        {
            content = reader.ReadToEnd();
        }

        var layout = content;
        if (SeparatorMarker.Match(content) is { Success: true } separator)
            layout = content[..separator.Index];

        try
        {
            if (FindEmbeddedScript(XmlDeclaration.Replace(layout, string.Empty)) is string location)
                return $"This template has embedded scripts ({location}), which aren't allowed. Remove them and upload it again.";
        }
        catch (XmlException ex)
        {
            return $"That file isn't a readable .repx layout: {ex.Message}";
        }

        return null;
    }

    public static string? ValidateJsonSize(long byteCount) =>
        byteCount > MaxJsonBytes
            ? $"That JSON data source is {byteCount / 1024 / 1024} MB. The limit is {MaxJsonBytes / 1024 / 1024} MB."
            : null;

    // Streams the whole file as an XML fragment — Fragment conformance is what
    // permits the several root elements described above. DTDs stay prohibited so
    // a crafted upload cannot mount an XML external entity attack.
    private static string? FindEmbeddedScript(string content)
    {
        var settings = new XmlReaderSettings
        {
            ConformanceLevel = ConformanceLevel.Fragment,
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
            IgnoreWhitespace = true
        };

        using var stringReader = new StringReader(content);
        using var reader = XmlReader.Create(stringReader, settings);

        while (reader.Read())
        {
            if (reader.NodeType != XmlNodeType.Element)
                continue;

            if (IsScriptName(reader.LocalName))
                return reader.LocalName;

            if (!reader.HasAttributes)
                continue;

            var elementName = reader.LocalName;
            while (reader.MoveToNextAttribute())
            {
                if (IsScriptName(reader.LocalName) && !string.IsNullOrWhiteSpace(reader.Value))
                    return $"{elementName}.{reader.LocalName}";
            }
            reader.MoveToElement();
        }

        return null;
    }

    // Matched precisely rather than by substring. "Description" contains the
    // letters "script", so a contains-check rejects ordinary templates — every
    // real report has Description attributes and none of them are code.
    private static bool IsScriptName(string name) =>
        name.Equals("Scripts", StringComparison.OrdinalIgnoreCase)
        || name.Equals("ScriptsSource", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("Scripts.", StringComparison.OrdinalIgnoreCase);
}
