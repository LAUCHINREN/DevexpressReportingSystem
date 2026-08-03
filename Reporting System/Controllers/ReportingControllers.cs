using DevExpress.AspNetCore.Reporting.QueryBuilder;
using DevExpress.AspNetCore.Reporting.QueryBuilder.Native.Services;
using DevExpress.AspNetCore.Reporting.ReportDesigner;
using DevExpress.AspNetCore.Reporting.ReportDesigner.Native.Services;
using DevExpress.AspNetCore.Reporting.WebDocumentViewer;
using DevExpress.AspNetCore.Reporting.WebDocumentViewer.Native.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reporting_System.Security;

namespace Reporting_System.Controllers;

// Thin passthrough controllers that expose the DevExpress client widgets' AJAX
// endpoints (open/save/preview/export). No custom behavior needed here — report
// resolution and per-request company ownership checks happen in
// CustomReportProvider. [Authorize] here just keeps these endpoints from being
// reachable by anonymous requests, since the client widgets call them directly
// rather than through our own controller actions.
[Authorize]
public class CustomReportDesignerController : ReportDesignerController
{
    public CustomReportDesignerController(IReportDesignerMvcControllerService controllerService) : base(controllerService) { }
}

[Authorize]
public class CustomQueryBuilderController : QueryBuilderController
{
    public CustomQueryBuilderController(IQueryBuilderMvcControllerService controllerService) : base(controllerService) { }
}

// Export happens through the viewer's own toolbar now (not a separate custom
// action), so it has to be gated here: this is the actual AJAX endpoint the
// "Export To" button calls, and it's the only place that request passes through.
[Authorize]
public class CustomWebDocumentViewerController : WebDocumentViewerController
{
    private readonly CurrentUserContext _access;

    public CustomWebDocumentViewerController(IWebDocumentViewerMvcControllerService controllerService, CurrentUserContext access)
        : base(controllerService)
    {
        _access = access;
    }

    public override async Task<IActionResult> Invoke()
    {
        var request = HttpContext.Request;
        request.EnableBuffering();

        string bodyText;
        using (var reader = new StreamReader(request.Body, leaveOpen: true))
        {
            bodyText = await reader.ReadToEndAsync();
        }
        request.Body.Position = 0;

        // The body arrives as form-encoded "actionKey=...&arg=<url-encoded JSON>",
        // so literal quote characters are percent-escaped away — match the bare
        // keyword instead of a quoted JSON property name.
        bool isExportRequest = bodyText.Contains("ExportTo", StringComparison.OrdinalIgnoreCase);
        if (isExportRequest && !await _access.CanExportAsync())
        {
            return Forbid();
        }

        return await base.Invoke();
    }
}
