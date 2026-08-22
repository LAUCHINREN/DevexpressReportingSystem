using System.Xml;
using System.Xml.Linq;

namespace Reporting_System.Security;

// Validates .repx uploads before they reach storage. A .repx is just XML, and a
// DevExpress report can carry embedded C# in a ScriptsSource attribute — on a
// multi-tenant service that accepts uploads from any self-registered company,
// that is a remote code execution path straight past every CompanyId check in
// the application. Script execution is denied globally in Program.cs; this
// rejects the file outright so such a template never gets stored in the first
// place.
public static class ReportTemplateValidator
{
    public const long MaxRepxBytes = 5 * 1024 * 1024;
    public const long MaxJsonBytes = 5 * 1024 * 1024;

    // Returns null when the file is acceptable, otherwise the reason to show.
    public static string? ValidateRepx(IFormFile file)
    {
        if (file.Length == 0)
            return "The .repx file is empty.";

        if (file.Length > MaxRepxBytes)
            return $"That .repx file is {file.Length / 1024 / 1024} MB. The limit is {MaxRepxBytes / 1024 / 1024} MB.";

        if (!Path.GetExtension(file.FileName).Equals(".repx", StringComparison.OrdinalIgnoreCase))
            return "Only .repx report layout files can be uploaded.";

        XDocument doc;
        try
        {
            using var stream = file.OpenReadStream();
            // Prohibiting DTDs blocks XML external entity attacks. This is already
            // the default on .NET Core; it's set explicitly so the protection is
            // visible and survives a future refactor.
            using var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null
            });
            doc = XDocument.Load(reader);
        }
        catch (XmlException ex)
        {
            return $"That file isn't a readable .repx layout: {ex.Message}";
        }

        if (FindEmbeddedScript(doc) is string location)
            return $"This template has embedded scripts ({location}), which aren't allowed. Remove them and upload it again.";

        return null;
    }

    public static string? ValidateJsonSize(long byteCount) =>
        byteCount > MaxJsonBytes
            ? $"That JSON data source is {byteCount / 1024 / 1024} MB. The limit is {MaxJsonBytes / 1024 / 1024} MB."
            : null;

    // Report-level scripts live in a ScriptsSource attribute on the layout root,
    // and individual controls can carry their own. Matching any attribute whose
    // name mentions "Script" covers the variants rather than only the one case
    // we happen to know about.
    private static string? FindEmbeddedScript(XDocument doc)
    {
        foreach (var element in doc.Descendants())
        {
            foreach (var attribute in element.Attributes())
            {
                if (attribute.Name.LocalName.Contains("Script", StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrWhiteSpace(attribute.Value))
                {
                    return $"{element.Name.LocalName}.{attribute.Name.LocalName}";
                }
            }
        }

        return null;
    }
}
