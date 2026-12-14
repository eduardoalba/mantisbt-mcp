using System.Text.Json;
using System.Text.Json.Serialization;
using MantisService;

namespace MantisMcpServer.Services
{
    public static class JsonHelper
    {
        public static readonly JsonSerializerOptions DefaultOptions = new()
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public static string Serialize(object? value) =>
            JsonSerializer.Serialize(value, DefaultOptions);

        public static string SerializeIssues(IEnumerable<IssueData>? issues, bool compact)
        {
            if (issues == null)
            {
                return "[]";
            }

            if (!compact)
            {
                return Serialize(issues);
            }

            var projected = issues.Select(i => new
            {
                i.id,
                i.summary,
                i.category,
                project = i.project?.name ?? i.project?.id,
                status = i.status?.name ?? i.status?.id,
                priority = i.priority?.name ?? i.priority?.id,
                severity = i.severity?.name ?? i.severity?.id,
                resolution = i.resolution?.name ?? i.resolution?.id,
                handler = i.handler?.name,
                reporter = i.reporter?.name,
                i.target_version,
                i.fixed_in_version,
                i.last_updated,
                notes_count = i.notes?.Length ?? 0,
                attachments_count = i.attachments?.Length ?? 0
            });

            return Serialize(projected);
        }
    }
}
