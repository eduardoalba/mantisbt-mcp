using System.ComponentModel;
using ModelContextProtocol.Server;

namespace MantisMcpServer.Prompts
{
    [McpServerPromptType]
    public static class MantisPrompts
    {
        [McpServerPrompt(Name = "triage_issue")]
        [Description("Guides a full triage of a MantisBT issue: inspects details, history, project users/enums, checks for potential duplicates, and recommends classification and next action.")]
        public static string TriageIssue(
            [Description("The numeric ID of the issue to triage.")] int issue_id)
        {
            return $"""
                Perform a structured triage of MantisBT issue #{issue_id}:
                1. Call `get_issue` for issue_id={issue_id} and `get_issue_history` to understand current state and past changes.
                2. Call `get_categories`, `get_system_enums`, and `get_project_users` (using the issue's project ID) to see valid categories, statuses, priorities, severities, and handlers.
                3. Use `search_issue_headers` with key terms from the summary to check for potential duplicate or related issues.
                4. Present a concise triage summary:
                   - Problem summary & root context
                   - Potential duplicates (if any)
                   - Recommended category, priority, severity, and handler
                   - Suggested next action (ask before applying changes unless explicitly instructed to update).
                """;
        }

        [McpServerPrompt(Name = "summarize_issue")]
        [Description("Creates an executive summary of a long MantisBT issue, extracting original problem, key decisions from notes, current blockers, and next steps.")]
        public static string SummarizeIssue(
            [Description("The numeric ID of the issue to summarize.")] int issue_id)
        {
            return $"""
                Produce an executive summary of MantisBT issue #{issue_id}:
                1. Call `get_issue` for issue_id={issue_id} and inspect its description, custom fields, and all notes chronologically.
                2. Call `get_issue_history` if status transitions or reassignments are relevant.
                3. Output a structured summary with:
                   - **Objective / Original Problem** (2-3 sentences)
                   - **Timeline of Key Decisions** (bullet points from notes/history)
                   - **Current State & Owner** (status, resolution, handler, target version)
                   - **Blockers / Open Questions**
                   - **Recommended Next Step**
                """;
        }

        [McpServerPrompt(Name = "draft_update")]
        [Description("Drafts a status update note for a MantisBT issue tailored to the target audience (technical team or client/stakeholder).")]
        public static string DraftUpdate(
            [Description("The numeric ID of the issue.")] int issue_id,
            [Description("Target audience: 'technical' for internal team or 'client' for external/business stakeholders.")] string audience = "technical")
        {
            return $"""
                Draft a clear status update note for MantisBT issue #{issue_id} tailored for a '{audience}' audience:
                1. Call `get_issue` for issue_id={issue_id} to read the current status, resolution, custom fields, and recent notes.
                2. Draft a concise update:
                   - If audience is 'client': avoid internal jargon, focus on impact, current progress, what is needed from them (if anything), and expected next milestone.
                   - If audience is 'technical': include technical context, findings, pending validations, and concrete next steps.
                3. Present the draft for confirmation before calling `add_note`.
                """;
        }

        [McpServerPrompt(Name = "stale_issues_audit")]
        [Description("Audits open issues in a project to identify stale tickets with no recent updates and suggests follow-up or closure.")]
        public static string StaleIssuesAudit(
            [Description("The numeric ID of the project to audit.")] int project_id,
            [Description("Minimum number of days without update to consider an issue stale (default: 14).")] int days_inactive = 14)
        {
            return $"""
                Audit stale open issues in MantisBT project #{project_id} (inactive for >= {days_inactive} days):
                1. Call `get_project_issue_headers` for project_id={project_id} (paginate if needed) to inspect open issues without flooding context.
                2. Filter out closed/resolved issues and identify issues whose `last_updated` is older than {days_inactive} days from today.
                3. Group the stale issues by handler/status and present a prioritized table with: ID, Summary, Status, Handler, Last Updated, and Recommended Action (follow-up, request feedback, or close).
                4. Ask before modifying any issues or adding follow-up notes.
                """;
        }

        [McpServerPrompt(Name = "new_requests_overview")]
        [Description("Lists and prioritizes new system requests / project demands in a MantisBT project using lightweight headers and filters.")]
        public static string NewRequestsOverview(
            [Description("The numeric ID of the project.")] int project_id)
        {
            return $"""
                Provide an overview of new system requests / open project demands in MantisBT project #{project_id}:
                1. Call `get_project_issue_headers` for project_id={project_id} (and `get_filters` / `get_categories` if helpful to identify demand/feature/request categories).
                2. Focus on open/incoming requests (e.g., New, Feedback, Acknowledged, Confirmed, or unassigned items).
                3. Group them by Category and Priority, highlighting:
                   - Issue ID & Summary
                   - Current Status & Handler
                   - Reporter & Last Updated
                4. Suggest which requests need triage, owner assignment, or clarification first.
                """;
        }
    }
}
