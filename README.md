# MantisBT MCP Server (.NET)

A [Model Context Protocol (MCP)](https://modelcontextprotocol.io/) server for [Mantis Bug Tracker](https://www.mantisbt.org/) (v2.x+), built on .NET 10 with SOAP (`MantisConnect`) and hybrid REST support.

## Highlights

- **Token-Efficient:** `WhenWritingNull` JSON serialization, `compact` mode on searches, lightweight issue headers, and direct-to-disk attachment downloads (`output_path`) / uploads (`file_path`).
- **Atomic Note + Attachments:** `add_note` accepts `file_paths` to attach files directly to the created note via MantisBT REST API.
- **Resilient:** Polly retry with exponential backoff + jitter for transient SOAP/REST errors, plus persistent logs in `%AppData%\mantisbt-mcp\logs\server.log`.

## Setup

1. Download `MantisMcpServer-Win64.zip` from [Releases](../../releases) and extract `MantisMcpServer.exe` to a folder (e.g., `C:\MantisMCP\MantisMcpServer.exe`).
2. Add the server to your MCP client config (or ask your AI assistant to configure it for you) with `MANTIS_URL`, `MANTIS_USERNAME`, and `MANTIS_TOKEN`:

```json
{
  "mcpServers": {
    "mantis": {
      "command": "C:/MantisMCP/MantisMcpServer.exe",
      "env": {
        "MANTIS_URL": "https://your-mantis.com/",
        "MANTIS_USERNAME": "your_user",
        "MANTIS_TOKEN": "your_api_token"
      }
    }
  }
}
```

## Available Tools & Prompts

- **Issues (Read & Search):** `get_issue`, `get_issue_batch`, `get_issue_headers`, `get_project_issue_headers`, `get_filter_issue_headers`, `search_issues`, `search_issues_by_text`, `search_issue_by_summary`, `search_issue_headers`, `search_issue_ids`, `get_my_issues`, `get_issue_history`, `issue_exists`, `get_biggest_issue_id`
- **Issues (Write & Workflow):** `create_issue`, `update_issue`, `update_issue_status`, `delete_issue`, `checkin_issue`, `add_issue_relationship`, `delete_issue_relationship`, `add_issue_monitors`, `remove_issue_monitor`
- **Notes & Attachments:** `add_note` *(supports `file_paths` via REST)*, `update_note`, `delete_note`, `create_attachment` *(supports `file_path` or Base64)*, `get_attachment` *(supports `output_path`)*, `delete_attachment`
- **Tags:** `get_tags`, `create_tag`, `delete_tag`, `set_issue_tags`
- **Projects, Versions & Categories:** `get_my_projects`, `get_project_id_by_name`, `create_project`, `update_project`, `delete_project`, `get_subprojects`, `get_project_users`, `get_project_custom_fields`, `get_project_attachments`, `get_project_attachment`, `create_project_attachment`, `delete_project_attachment`, `get_project_versions`, `get_released_versions`, `get_unreleased_versions`, `create_project_version`, `update_project_version`, `delete_project_version`, `get_categories`, `create_category`, `rename_category`, `delete_category`
- **Filters, Enums & Diagnostics:** `get_filters`, `get_issues_by_filter`, `get_system_enums`, `get_enum`, `get_projections`, `get_etas`, `get_project_view_states`, `get_view_states`, `get_custom_field_types`, `check_connectivity`, `get_config_string`, `get_user_pref`, `get_user_profiles`
- **MCP Prompts & Resources:** Prompts (`triage_issue`, `summarize_issue`, `draft_update`, `stale_issues_audit`, `new_requests_overview`) and Resource (`mantis://logs/latest`)

## Development

```powershell
dotnet build MantisMcpServer/MantisMcpServer.csproj
dotnet test MantisMcpServer.Tests/MantisMcpServer.Tests.csproj
```

## License

[MIT](LICENSE)
