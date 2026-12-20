using System.Diagnostics;
using OpenTelemetry;

namespace AtlasPay.Finance.Api.Observability;

internal sealed class TracePrivacyProcessor : BaseProcessor<Activity>
{
    public override void OnEnd(Activity activity)
    {
        // Exception events can contain SQL or input values and cannot be removed individually.
        if (activity.Events.Any(e => e.Name == "exception"))
        {
            activity.ActivityTraceFlags &= ~ActivityTraceFlags.Recorded;
            return;
        }

        if (activity.Source.Name == "Npgsql")
            activity.DisplayName = "PostgreSQL";

        activity.SetStatus(activity.Status);
        activity.TraceStateString = null;

        // Retain route templates, never raw paths, URLs, headers or database statements.
        foreach (var tag in activity.TagObjects.ToArray())
        {
            if (tag.Key is not ("http.request.method" or "http.route" or
                "http.response.status_code" or "network.protocol.version" or
                "db.system.name" or "db.system" or "error.type"))
            {
                activity.SetTag(tag.Key, null);
            }
        }
    }
}
