using System.ComponentModel;
using System.Text.Json;
using MantisMcpServer.Services;
using MantisService;
using ModelContextProtocol.Server;
using Microsoft.Extensions.Logging;

namespace MantisMcpServer.Tools
{
    [McpServerToolType]
    public class IssueTools
    {
        private readonly IMantisClient _mantisClient;
        private readonly ILogger<IssueTools> _logger;

        public IssueTools(IMantisClient mantisClient, ILogger<IssueTools> logger)
        {
            _mantisClient = mantisClient;
            _logger = logger;
        }

        [McpServerTool]
        [Description("Retrieves all details of a specific MantisBT issue (bug) by its numeric ID. This includes notes (comments), relationships, tags, and attachments.")]
        public async Task<string> GetIssueAsync(
            [Description("The numeric ID of the issue (bug) in MantisBT. Example: 123")] int issue_id)
        {
            try
            {
                using var client = _mantisClient.CreateSoapClient();
                var issue = await client.mc_issue_getAsync(_mantisClient.Username, _mantisClient.Token, issue_id.ToString());
                return JsonHelper.Serialize(issue);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving issue {IssueId}", issue_id);
                return $"Error retrieving issue {issue_id}: {ex.Message}. Make sure the ID is correct and you have permission to view it.";
            }
        }

        [McpServerTool]
        [Description("Searches for issues within a specific MantisBT project with pagination support. Set compact=true to return lightweight summaries and save tokens.")]
        public async Task<string> SearchIssuesAsync(
            [Description("The numeric ID of the project.")] int project_id,
            [Description("The page number to retrieve (starts at 1).")] int page_number = 1,
            [Description("Number of issues to return per page (default is 50).")] int per_page = 50,
            [Description("When true, returns a compact projection without descriptions/notes to save tokens.")] bool compact = false)
        {
            try
            {
                using var client = _mantisClient.CreateSoapClient();
                var issues = await client.mc_project_get_issuesAsync(
                    _mantisClient.Username, 
                    _mantisClient.Token, 
                    project_id.ToString(), 
                    page_number.ToString(), 
                    per_page.ToString());
                
                return JsonHelper.SerializeIssues(issues, compact);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching issues in project {ProjectId}", project_id);
                return $"Error searching issues in project {project_id}: {ex.Message}. Check if the project ID exists.";
            }
        }

        [McpServerTool]
        [Description("Searches for issues across projects or within a specific project using a text search string. Set compact=true to save tokens.")]
        public async Task<string> SearchIssuesByTextAsync(
            [Description("The text to search for in issues (summary, description, notes, etc.).")] string search_text,
            [Description("Optional numeric ID of the project to limit the search.")] int? project_id = null,
            [Description("The page number to retrieve (starts at 1).")] int page_number = 1,
            [Description("Number of issues to return per page (default is 50).")] int per_page = 50,
            [Description("When true, returns a compact projection without descriptions/notes to save tokens.")] bool compact = false)
        {
            try
            {
                var filter = new FilterSearchData
                {
                    search = search_text
                };

                if (project_id.HasValue)
                {
                    filter.project_id = new[] { project_id.Value.ToString() };
                }

                using var client = _mantisClient.CreateSoapClient();
                var issues = await client.mc_filter_search_issuesAsync(
                    _mantisClient.Username,
                    _mantisClient.Token,
                    filter,
                    page_number.ToString(),
                    per_page.ToString());

                return JsonHelper.SerializeIssues(issues, compact);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching issues for text: {SearchText}", search_text);
                return $"Error searching issues: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Retrieves all issues assigned to the current user in a specific project or all accessible projects. Set compact=true to save tokens.")]
        public async Task<string> GetMyIssuesAsync(
            [Description("Optional numeric ID of the project. If not provided, it will search across all accessible projects.")] int? project_id = null,
            [Description("The page number to retrieve (starts at 1).")] int page_number = 1,
            [Description("Number of issues to return per page (default is 50).")] int per_page = 50,
            [Description("When true, returns a compact projection without descriptions/notes to save tokens.")] bool compact = false)
        {
            try
            {
                using var client = _mantisClient.CreateSoapClient();
                
                // Get current user info to get the ID
                var userData = await client.mc_loginAsync(_mantisClient.Username, _mantisClient.Token);
                var currentUser = userData.account_data;

                // filter_type: "assigned" means issues assigned to the user
                // Other options in Mantis: "reporter", "monitored", "unassigned"
                string filterType = "assigned";
                string projectIdStr = project_id?.ToString() ?? "0"; // 0 often means all projects in Mantis SOAP

                var issues = await client.mc_project_get_issues_for_userAsync(
                    _mantisClient.Username,
                    _mantisClient.Token,
                    projectIdStr,
                    filterType,
                    currentUser,
                    page_number.ToString(),
                    per_page.ToString());

                return JsonHelper.SerializeIssues(issues, compact);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving assigned issues for user {Username}", _mantisClient.Username);
                return $"Error retrieving issues: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Creates a new issue (bug report) in a specific MantisBT project with optional metadata, custom fields, and file attachments.")]
        public async Task<string> CreateIssueAsync(
            [Description("The numeric ID of the target project.")] int project_id,
            [Description("A brief title or summary of the issue.")] string summary,
            [Description("A detailed description of the problem, including steps to reproduce.")] string description,
            [Description("The category name for the issue (must exist in the project). Use GetCategories to find valid names.")] string category,
            [Description("Optional priority ID (uses MantisBT server default if omitted). Use get_system_enums to see valid IDs.")] int? priority_id = null,
            [Description("Optional severity ID (uses MantisBT server default if omitted). Use get_system_enums to see valid IDs.")] int? severity_id = null,
            [Description("Optional steps to reproduce.")] string? steps_to_reproduce = null,
            [Description("Optional additional information.")] string? additional_information = null,
            [Description("Optional username of the assigned handler.")] string? handler_username = null,
            [Description("Optional target version name.")] string? target_version = null,
            [Description("Optional reproducibility ID.")] int? reproducibility_id = null,
            [Description("Optional view state ID (10=public, 50=private).")] int? view_state_id = null,
            [Description("Optional JSON object of custom field name/value pairs.")] string? custom_fields_json = null,
            [Description("Optional list of local file paths to attach right after creating the issue.")] string[]? file_paths = null)
        {
            try
            {
                var issue = new IssueData
                {
                    project = new ObjectRef { id = project_id.ToString() },
                    summary = summary,
                    description = description,
                    category = category,
                    steps_to_reproduce = steps_to_reproduce,
                    additional_information = additional_information,
                    target_version = target_version
                };

                if (priority_id.HasValue)
                {
                    issue.priority = new ObjectRef { id = priority_id.Value.ToString() };
                }
                if (severity_id.HasValue)
                {
                    issue.severity = new ObjectRef { id = severity_id.Value.ToString() };
                }

                if (!string.IsNullOrWhiteSpace(handler_username))
                {
                    issue.handler = new AccountData { name = handler_username };
                }
                if (reproducibility_id.HasValue)
                {
                    issue.reproducibility = new ObjectRef { id = reproducibility_id.Value.ToString() };
                }
                if (view_state_id.HasValue)
                {
                    issue.view_state = new ObjectRef { id = view_state_id.Value.ToString() };
                }
                if (!string.IsNullOrWhiteSpace(custom_fields_json))
                {
                    var customFields = JsonSerializer.Deserialize<Dictionary<string, string>>(custom_fields_json);
                    if (customFields != null && customFields.Count > 0)
                    {
                        ApplyCustomFields(issue, customFields);
                    }
                }

                using var client = _mantisClient.CreateSoapClient();
                var issueId = await client.mc_issue_addAsync(_mantisClient.Username, _mantisClient.Token, issue);

                if (file_paths != null && file_paths.Length > 0)
                {
                    var attached = 0;
                    foreach (var path in file_paths)
                    {
                        var (name, mime, content) = await AttachmentHelper.ReadFromPathAsync(path);
                        await client.mc_issue_attachment_addAsync(_mantisClient.Username, _mantisClient.Token, issueId, name, mime, content);
                        attached++;
                    }
                    return $"Issue created successfully! ID: {issueId} (with {attached} attachment(s))";
                }

                return $"Issue created successfully! ID: {issueId}";
            }
            catch (JsonException)
            {
                return "Error creating issue: 'custom_fields_json' must be a valid JSON object of name/value pairs.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating issue in project {ProjectId}", project_id);
                return $"Error creating issue: {ex.Message}. Ensure the category exists and project ID is valid.";
            }
        }

        [McpServerTool]
        [Description("Adds a new note (comment) to an existing MantisBT issue. Optionally attaches one or more local files directly to the same note (requires MantisBT REST API enabled on the server).")]
        public async Task<string> AddNoteAsync(
            [Description("The numeric ID of the issue.")] int issue_id,
            [Description("The text content of the note/comment.")] string text,
            [Description("Whether the note should be private (only visible to authorized users).")] bool is_private = false,
            [Description("Optional list of local file paths to attach directly to this note (via MantisBT REST API).")] string[]? file_paths = null)
        {
            try
            {
                if (file_paths != null && file_paths.Length > 0)
                {
                    var files = new List<RestAttachmentFile>(file_paths.Length);
                    foreach (var path in file_paths)
                    {
                        var (name, _, content) = await AttachmentHelper.ReadFromPathAsync(path);
                        files.Add(new RestAttachmentFile(name, content));
                    }

                    var restClient = _mantisClient.CreateRestClient();
                    var restNoteId = await restClient.AddNoteWithAttachmentsAsync(issue_id, text, is_private, files);
                    return $"Note with {files.Count} attachment(s) added successfully! ID: {restNoteId}";
                }

                var note = new IssueNoteData
                {
                    text = text,
                    view_state = new ObjectRef { id = is_private ? "50" : "10" } // 10=public, 50=private
                };

                using var client = _mantisClient.CreateSoapClient();
                var noteId = await client.mc_issue_note_addAsync(_mantisClient.Username, _mantisClient.Token, issue_id.ToString(), note);
                return $"Note added successfully! ID: {noteId}";
            }
            catch (FileNotFoundException ex)
            {
                return $"Error adding note: {ex.Message}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding note to issue {IssueId}", issue_id);
                return $"Error adding note: {ex.Message}. Check if the issue ID is valid.";
            }
        }

        [McpServerTool]
        [Description("Updates the status, resolution, or adds a note to an existing MantisBT issue. Useful for progressing workflows.")]
        public async Task<string> UpdateIssueStatusAsync(
            [Description("The numeric ID of the issue.")] int issue_id,
            [Description("The numeric ID of the new status (e.g., 10=new, 20=feedback, 30=acknowledged, 40=confirmed, 50=assigned, 80=resolved, 90=closed).")] int status_id,
            [Description("Optional numeric ID for the resolution (e.g., 10=open, 20=fixed, 30=reopened, 40=unable to duplicate, 50=not fixable, 60=duplicate, 70=not a bug, 80=suspended, 90=won't fix).")] int? resolution_id = null,
            [Description("Optional note to explain the status change.")] string? note = null)
        {
            try
            {
                using var client = _mantisClient.CreateSoapClient();
                
                // Fetch the issue to maintain existing data
                var issue = await client.mc_issue_getAsync(_mantisClient.Username, _mantisClient.Token, issue_id.ToString());
                
                issue.status = new ObjectRef { id = status_id.ToString() };
                if (resolution_id.HasValue)
                {
                    issue.resolution = new ObjectRef { id = resolution_id.Value.ToString() };
                }

                // Limpa notas existentes para não reprocessar o histórico nem atualizar last_modified das notas
                issue.notes = null;

                if (!string.IsNullOrEmpty(note))
                {
                    issue.notes = new[] { new IssueNoteData { text = note } };
                }

                var success = await client.mc_issue_updateAsync(_mantisClient.Username, _mantisClient.Token, issue_id.ToString(), issue);
                return success ? "Issue status updated successfully!" : "Failed to update issue status.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating status for issue {IssueId}", issue_id);
                return $"Error updating status: {ex.Message}. Ensure the status ID and issue ID are valid.";
            }
        }

        [McpServerTool]
        [Description("Retrieves the full history of changes for a specific issue (auditing).")]
        public async Task<string> GetIssueHistoryAsync(
            [Description("The numeric ID of the issue.")] int issue_id)
        {
            try
            {
                using var client = _mantisClient.CreateSoapClient();
                var history = await client.mc_issue_get_historyAsync(_mantisClient.Username, _mantisClient.Token, issue_id.ToString());
                return JsonSerializer.Serialize(history, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving history for issue {IssueId}", issue_id);
                return $"Error retrieving history: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Adds a relationship between two issues (e.g., child of, parent of, related to, duplicate of).")]
        public async Task<string> AddIssueRelationshipAsync(
            [Description("The source issue ID.")] int issue_id,
            [Description("The target issue ID.")] int target_issue_id,
            [Description("The relationship type ID (1=duplicate, 2=related, 3=parent, 4=child).")] int type_id)
        {
            try
            {
                var relationship = new RelationshipData
                {
                    target_id = target_issue_id.ToString(),
                    type = new ObjectRef { id = type_id.ToString() }
                };

                using var client = _mantisClient.CreateSoapClient();
                var relationshipId = await client.mc_issue_relationship_addAsync(_mantisClient.Username, _mantisClient.Token, issue_id.ToString(), relationship);
                return $"Relationship added successfully! ID: {relationshipId}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding relationship to issue {IssueId}", issue_id);
                return $"Error adding relationship: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Removes an existing relationship from an issue.")]
        public async Task<string> DeleteIssueRelationshipAsync(
            [Description("The numeric ID of the issue.")] int issue_id,
            [Description("The numeric ID of the relationship to delete.")] int relationship_id)
        {
            try
            {
                using var client = _mantisClient.CreateSoapClient();
                var success = await client.mc_issue_relationship_deleteAsync(_mantisClient.Username, _mantisClient.Token, issue_id.ToString(), relationship_id.ToString());
                return success ? "Relationship deleted successfully!" : "Failed to delete relationship.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting relationship {RelId} from issue {IssueId}", relationship_id, issue_id);
                return $"Error deleting relationship: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Lists all available tags in the MantisBT system with pagination.")]
        public async Task<string> GetTagsAsync(
            [Description("The page number to retrieve (starts at 1).")] int page_number = 1,
            [Description("Number of tags per page (default 50).")] int per_page = 50)
        {
            try
            {
                using var client = _mantisClient.CreateSoapClient();
                var result = await client.mc_tag_get_allAsync(_mantisClient.Username, _mantisClient.Token, page_number.ToString(), per_page.ToString());
                return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving tags");
                return $"Error retrieving tags: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Sets the tags for a specific issue. This overwrites existing tags on the issue.")]
        public async Task<string> SetIssueTagsAsync(
            [Description("The numeric ID of the issue.")] int issue_id,
            [Description("Comma-separated list of tag names to set.")] string tag_names)
        {
            try
            {
                var tags = tag_names.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(t => new TagData { name = t.Trim() })
                    .ToArray();

                using var client = _mantisClient.CreateSoapClient();
                var success = await client.mc_issue_set_tagsAsync(_mantisClient.Username, _mantisClient.Token, issue_id.ToString(), tags);
                return success ? "Issue tags updated successfully!" : "Failed to update issue tags.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting tags for issue {IssueId}", issue_id);
                return $"Error setting tags: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Downloads an attachment. Prefer providing 'output_path' to save directly to disk without flooding the prompt with Base64; otherwise returns Base64.")]
        public async Task<string> GetAttachmentAsync(
            [Description("The numeric ID of the attachment.")] int attachment_id,
            [Description("Optional local file path to save the attachment directly to disk.")] string? output_path = null)
        {
            try
            {
                using var client = _mantisClient.CreateSoapClient();
                var content = await client.mc_issue_attachment_getAsync(_mantisClient.Username, _mantisClient.Token, attachment_id.ToString());

                if (!string.IsNullOrWhiteSpace(output_path))
                {
                    var fullPath = Path.GetFullPath(output_path);
                    var dir = Path.GetDirectoryName(fullPath);
                    if (!string.IsNullOrEmpty(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                    await File.WriteAllBytesAsync(fullPath, content);
                    return JsonHelper.Serialize(new { attachment_id, saved_path = fullPath, bytes = content.Length });
                }

                return Convert.ToBase64String(content);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving attachment {AttachmentId}", attachment_id);
                return $"Error retrieving attachment: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Uploads a file as an attachment to a specific issue. Prefer 'file_path' to upload directly from disk without encoding Base64 in the prompt, or provide 'content_base64'.")]
        public async Task<string> CreateAttachmentAsync(
            [Description("The numeric ID of the issue.")] int issue_id,
            [Description("The filename (e.g., 'screenshot.png'). Optional when 'file_path' is provided.")] string? name = null,
            [Description("The MIME type (e.g., 'image/png'). Optional; inferred from filename if omitted.")] string? file_type = null,
            [Description("The file content encoded in Base64. Optional when 'file_path' is provided.")] string? content_base64 = null,
            [Description("Local path to the file to upload. Avoids putting Base64 content in the prompt.")] string? file_path = null)
        {
            try
            {
                string resolvedName;
                string resolvedMime;
                byte[] content;

                if (!string.IsNullOrWhiteSpace(file_path))
                {
                    (resolvedName, resolvedMime, content) = await AttachmentHelper.ReadFromPathAsync(file_path, name, file_type);
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(content_base64))
                    {
                        return "Error uploading attachment: provide either 'file_path' or 'content_base64'.";
                    }
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        return "Error uploading attachment: 'name' is required when uploading via 'content_base64'.";
                    }

                    resolvedName = name;
                    resolvedMime = string.IsNullOrWhiteSpace(file_type) ? AttachmentHelper.InferMimeType(name) : file_type;
                    content = Convert.FromBase64String(content_base64);
                }

                using var client = _mantisClient.CreateSoapClient();
                var attachmentId = await client.mc_issue_attachment_addAsync(
                    _mantisClient.Username,
                    _mantisClient.Token,
                    issue_id.ToString(),
                    resolvedName,
                    resolvedMime,
                    content);

                return $"Attachment uploaded successfully! ID: {attachmentId}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading attachment for issue {IssueId}", issue_id);
                return $"Error uploading attachment: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Deletes a note (comment) from an issue. Use when a note needs to be removed entirely.")]
        public async Task<string> DeleteNoteAsync(
            [Description("The numeric ID of the issue containing the note.")] int issue_id,
            [Description("The numeric ID of the note to delete.")] int note_id)
        {
            try
            {
                using var client = _mantisClient.CreateSoapClient();
                var success = await client.mc_issue_note_deleteAsync(_mantisClient.Username, _mantisClient.Token, note_id.ToString());
                return success ? $"Note {note_id} deleted successfully from issue {issue_id}!" : $"Failed to delete note {note_id}.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting note {NoteId} from issue {IssueId}", note_id, issue_id);
                return $"Error deleting note: {ex.Message}. Check if the note ID is valid.";
            }
        }

        [McpServerTool]
        [Description("Updates fields and/or custom fields of an existing issue. Only specified parameters are modified; existing notes are never touched.")]
        public async Task<string> UpdateIssueAsync(
            [Description("The numeric ID of the issue.")] int issue_id,
            [Description("Optional JSON object of custom field name/value pairs to set, e.g. {\"Backlogs\": \"item1\\nitem2\"}.")] string? custom_fields_json = null,
            [Description("Optional new summary (title).")] string? summary = null,
            [Description("Optional new description.")] string? description = null,
            [Description("Optional new steps to reproduce.")] string? steps_to_reproduce = null,
            [Description("Optional new additional information.")] string? additional_information = null,
            [Description("Optional new category name.")] string? category = null,
            [Description("Optional numeric priority ID.")] int? priority_id = null,
            [Description("Optional numeric severity ID.")] int? severity_id = null,
            [Description("Optional numeric reproducibility ID.")] int? reproducibility_id = null,
            [Description("Optional numeric status ID.")] int? status_id = null,
            [Description("Optional numeric resolution ID.")] int? resolution_id = null,
            [Description("Optional username of the assigned handler (pass empty string to unassign).")] string? handler_username = null,
            [Description("Optional target version name.")] string? target_version = null,
            [Description("Optional fixed-in version name.")] string? fixed_in_version = null,
            [Description("Optional numeric view state ID (10=public, 50=private).")] int? view_state_id = null)
        {
            try
            {
                Dictionary<string, string>? updates = null;
                if (!string.IsNullOrWhiteSpace(custom_fields_json))
                {
                    updates = JsonSerializer.Deserialize<Dictionary<string, string>>(custom_fields_json);
                }

                bool hasAnyChange =
                    (updates != null && updates.Count > 0) ||
                    summary != null || description != null || steps_to_reproduce != null ||
                    additional_information != null || category != null || priority_id.HasValue ||
                    severity_id.HasValue || reproducibility_id.HasValue || status_id.HasValue ||
                    resolution_id.HasValue || handler_username != null || target_version != null ||
                    fixed_in_version != null || view_state_id.HasValue;

                if (!hasAnyChange)
                {
                    return "No fields specified to update.";
                }

                using var client = _mantisClient.CreateSoapClient();
                var issue = await client.mc_issue_getAsync(_mantisClient.Username, _mantisClient.Token, issue_id.ToString());

                if (summary != null) issue.summary = summary;
                if (description != null) issue.description = description;
                if (steps_to_reproduce != null) issue.steps_to_reproduce = steps_to_reproduce;
                if (additional_information != null) issue.additional_information = additional_information;
                if (category != null) issue.category = category;
                if (priority_id.HasValue) issue.priority = new ObjectRef { id = priority_id.Value.ToString() };
                if (severity_id.HasValue) issue.severity = new ObjectRef { id = severity_id.Value.ToString() };
                if (reproducibility_id.HasValue) issue.reproducibility = new ObjectRef { id = reproducibility_id.Value.ToString() };
                if (status_id.HasValue) issue.status = new ObjectRef { id = status_id.Value.ToString() };
                if (resolution_id.HasValue) issue.resolution = new ObjectRef { id = resolution_id.Value.ToString() };
                if (handler_username != null)
                {
                    issue.handler = string.IsNullOrWhiteSpace(handler_username)
                        ? null
                        : new AccountData { name = handler_username };
                }
                if (target_version != null) issue.target_version = target_version;
                if (fixed_in_version != null) issue.fixed_in_version = fixed_in_version;
                if (view_state_id.HasValue) issue.view_state = new ObjectRef { id = view_state_id.Value.ToString() };

                if (updates != null && updates.Count > 0)
                {
                    ApplyCustomFields(issue, updates);
                }

                // Limpa notas existentes para não reprocessar o histórico de notas
                issue.notes = null;

                var success = await client.mc_issue_updateAsync(_mantisClient.Username, _mantisClient.Token, issue_id.ToString(), issue);
                return success ? $"Issue {issue_id} updated successfully!" : $"Failed to update issue {issue_id}.";
            }
            catch (JsonException)
            {
                return "Error updating issue: 'custom_fields_json' must be a valid JSON object of name/value pairs.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating issue {IssueId}", issue_id);
                return $"Error updating issue: {ex.Message}. Check if the issue ID is valid.";
            }
        }

        [McpServerTool]
        [Description("Updates the text (and optionally visibility) of an existing note (comment) on a MantisBT issue. The existing note metadata (reporter, timestamps) is preserved. If the visibility is not specified, the current visibility is kept.")]
        public async Task<string> UpdateNoteAsync(
            [Description("The numeric ID of the issue containing the note.")] int issue_id,
            [Description("The numeric ID of the note to update.")] int note_id,
            [Description("The new text content of the note.")] string text,
            [Description("Whether the note should be private (only visible to authorized users). If not specified, the current visibility is kept.")] bool? is_private = null)
        {
            try
            {
                using var client = _mantisClient.CreateSoapClient();
                var issue = await client.mc_issue_getAsync(_mantisClient.Username, _mantisClient.Token, issue_id.ToString());
                var existing = issue.notes?.FirstOrDefault(n => n.id == note_id.ToString());
                if (existing == null)
                {
                    return $"Note {note_id} not found on issue {issue_id}.";
                }

                var updated = new IssueNoteData
                {
                    id = existing.id,
                    text = text,
                    view_state = new ObjectRef
                    {
                        id = is_private.HasValue
                            ? (is_private.Value ? "50" : "10") // 10=public, 50=private
                            : (existing.view_state?.id ?? "10")
                    }
                };

                await client.mc_issue_note_updateAsync(_mantisClient.Username, _mantisClient.Token, updated);

                // Confirm the update actually persisted (the SOAP return can be unreliable).
                var verify = await client.mc_issue_getAsync(_mantisClient.Username, _mantisClient.Token, issue_id.ToString());
                var verified = verify.notes?.FirstOrDefault(n => n.id == note_id.ToString());
                if (verified != null && string.Equals(verified.text, text, StringComparison.Ordinal))
                {
                    return $"Note {note_id} updated successfully on issue {issue_id}!";
                }

                return $"Failed to update note {note_id} (change did not persist).";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating note {NoteId} on issue {IssueId}", note_id, issue_id);
                return $"Error updating note: {ex.Message}. Check if the note ID and issue ID are valid.";
            }
        }

        [McpServerTool]
        [Description("Deletes an attachment from an issue.")]
        public async Task<string> DeleteAttachmentAsync(
            [Description("The numeric ID of the attachment to delete.")] int attachment_id)
        {
            try
            {
                using var client = _mantisClient.CreateSoapClient();
                var success = await client.mc_issue_attachment_deleteAsync(_mantisClient.Username, _mantisClient.Token, attachment_id.ToString());
                return success ? $"Attachment {attachment_id} deleted successfully!" : $"Failed to delete attachment {attachment_id}.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting attachment {AttachmentId}", attachment_id);
                return $"Error deleting attachment: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Checks whether a specific MantisBT issue exists.")]
        public async Task<string> IssueExistsAsync(
            [Description("The numeric ID of the issue.")] int issue_id)
        {
            try
            {
                using var client = _mantisClient.CreateSoapClient();
                var exists = await client.mc_issue_existsAsync(_mantisClient.Username, _mantisClient.Token, issue_id.ToString());
                return exists ? $"Issue {issue_id} exists." : $"Issue {issue_id} does not exist.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking existence of issue {IssueId}", issue_id);
                return $"Error checking issue: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Retrieves full details of multiple issues in a single call. Provide a comma-separated list of issue IDs (e.g., '123,124,125').")]
        public async Task<string> GetIssueBatchAsync(
            [Description("Comma-separated list of issue IDs to retrieve (e.g., '123,124,125').")] string issue_ids)
        {
            try
            {
                var ids = SplitIds(issue_ids);
                using var client = _mantisClient.CreateSoapClient();
                var issues = await client.mc_issues_getAsync(_mantisClient.Username, _mantisClient.Token, ids);
                return JsonSerializer.Serialize(issues, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving issues in batch");
                return $"Error retrieving issues: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Retrieves lightweight headers (id, summary, status, priority, etc.) for multiple issues in a single call. Provide a comma-separated list of issue IDs.")]
        public async Task<string> GetIssueHeadersAsync(
            [Description("Comma-separated list of issue IDs (e.g., '123,124,125').")] string issue_ids)
        {
            try
            {
                var ids = SplitIds(issue_ids);
                using var client = _mantisClient.CreateSoapClient();
                var headers = await client.mc_issues_get_headerAsync(_mantisClient.Username, _mantisClient.Token, ids);
                return JsonSerializer.Serialize(headers, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving issue headers in batch");
                return $"Error retrieving issue headers: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Deletes a MantisBT issue. Warning: this is a destructive and irreversible action.")]
        public async Task<string> DeleteIssueAsync(
            [Description("The numeric ID of the issue to delete.")] int issue_id)
        {
            try
            {
                using var client = _mantisClient.CreateSoapClient();
                var success = await client.mc_issue_deleteAsync(_mantisClient.Username, _mantisClient.Token, issue_id.ToString());
                if (!success)
                {
                    // Confirm via mc_issue_existsAsync since some MantisBT SOAP versions return false even after deleting.
                    var stillExists = await client.mc_issue_existsAsync(_mantisClient.Username, _mantisClient.Token, issue_id.ToString());
                    if (!stillExists)
                    {
                        return $"Issue {issue_id} deleted successfully!";
                    }
                }
                return success ? $"Issue {issue_id} deleted successfully!" : $"Failed to delete issue {issue_id}.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting issue {IssueId}", issue_id);
                return $"Error deleting issue: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Retrieves the highest (biggest) issue ID for a specific project.")]
        public async Task<string> GetBiggestIssueIdAsync(
            [Description("The numeric ID of the project.")] int project_id)
        {
            try
            {
                using var client = _mantisClient.CreateSoapClient();
                var biggest = await client.mc_issue_get_biggest_idAsync(_mantisClient.Username, _mantisClient.Token, project_id.ToString());
                return string.IsNullOrEmpty(biggest) || biggest == "0"
                    ? $"No issues found for project {project_id}."
                    : $"Biggest issue ID in project {project_id}: {biggest}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving biggest issue ID for project {ProjectId}", project_id);
                return $"Error retrieving biggest issue ID: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Performs a check-in on an issue, optionally adding a comment and/or marking it as fixed.")]
        public async Task<string> CheckinIssueAsync(
            [Description("The numeric ID of the issue.")] int issue_id,
            [Description("An optional comment to attach during the check-in.")] string comment = "",
            [Description("Whether to mark the issue as fixed.")] bool mark_fixed = false)
        {
            try
            {
                using var client = _mantisClient.CreateSoapClient();
                var success = await client.mc_issue_checkinAsync(_mantisClient.Username, _mantisClient.Token, issue_id.ToString(), comment, mark_fixed);
                return success ? $"Issue {issue_id} checked in successfully!" : $"Failed to check in issue {issue_id}.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking in issue {IssueId}", issue_id);
                return $"Error checking in issue: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Searches for issues and returns only their numeric IDs, based on a text search string.")]
        public async Task<string> SearchIssueIdsAsync(
            [Description("The text to search for in issues (summary, description, notes, etc.).")] string search_text,
            [Description("Optional numeric ID of the project to limit the search.")] int? project_id = null,
            [Description("The page number to retrieve (starts at 1).")] int page_number = 1,
            [Description("Number of results to return per page (default is 50).")] int per_page = 50)
        {
            try
            {
                var filter = new FilterSearchData
                {
                    search = search_text
                };

                if (project_id.HasValue)
                {
                    filter.project_id = new[] { project_id.Value.ToString() };
                }

                using var client = _mantisClient.CreateSoapClient();
                var ids = await client.mc_filter_search_issue_idsAsync(
                    _mantisClient.Username,
                    _mantisClient.Token,
                    filter,
                    page_number.ToString(),
                    per_page.ToString());

                return ids == null || ids.Length == 0
                    ? "No issues found."
                    : JsonSerializer.Serialize(ids, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching issue IDs for text: {SearchText}", search_text);
                return $"Error searching issue IDs: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Lists lightweight issue headers for a project (no descriptions or notes), ideal for browsing large backlogs without flooding context.")]
        public async Task<string> GetProjectIssueHeadersAsync(
            [Description("The numeric ID of the project.")] int project_id,
            [Description("The page number to retrieve (starts at 1).")] int page_number = 1,
            [Description("Number of headers per page (default is 50).")] int per_page = 50)
        {
            try
            {
                using var client = _mantisClient.CreateSoapClient();
                var headers = await client.mc_project_get_issue_headersAsync(
                    _mantisClient.Username,
                    _mantisClient.Token,
                    project_id.ToString(),
                    page_number.ToString(),
                    per_page.ToString());

                return headers == null || headers.Length == 0
                    ? "No issue headers found."
                    : JsonSerializer.Serialize(headers, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting issue headers for project {ProjectId}", project_id);
                return $"Error getting issue headers: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Lists lightweight issue headers matching a saved filter ID (no descriptions or notes).")]
        public async Task<string> GetFilterIssueHeadersAsync(
            [Description("The numeric ID of the project.")] int project_id,
            [Description("The numeric ID of the saved filter.")] int filter_id,
            [Description("The page number to retrieve (starts at 1).")] int page_number = 1,
            [Description("Number of headers per page (default is 50).")] int per_page = 50)
        {
            try
            {
                using var client = _mantisClient.CreateSoapClient();
                var headers = await client.mc_filter_get_issue_headersAsync(
                    _mantisClient.Username,
                    _mantisClient.Token,
                    project_id.ToString(),
                    filter_id.ToString(),
                    page_number.ToString(),
                    per_page.ToString());

                return headers == null || headers.Length == 0
                    ? "No issue headers found for this filter."
                    : JsonSerializer.Serialize(headers, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting filter issue headers for filter {FilterId}", filter_id);
                return $"Error getting filter issue headers: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Searches issues by text and returns lightweight issue headers (no descriptions or notes).")]
        public async Task<string> SearchIssueHeadersAsync(
            [Description("The text to search for in issues.")] string search_text,
            [Description("Optional numeric ID of the project to limit the search.")] int? project_id = null,
            [Description("The page number to retrieve (starts at 1).")] int page_number = 1,
            [Description("Number of headers per page (default is 50).")] int per_page = 50)
        {
            try
            {
                var filter = new FilterSearchData { search = search_text };
                if (project_id.HasValue)
                {
                    filter.project_id = new[] { project_id.Value.ToString() };
                }

                using var client = _mantisClient.CreateSoapClient();
                var headers = await client.mc_filter_search_issue_headersAsync(
                    _mantisClient.Username,
                    _mantisClient.Token,
                    filter,
                    page_number.ToString(),
                    per_page.ToString());

                return headers == null || headers.Length == 0
                    ? "No issue headers found."
                    : JsonSerializer.Serialize(headers, new JsonSerializerOptions { WriteIndented = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching issue headers for text: {SearchText}", search_text);
                return $"Error searching issue headers: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Creates a new tag in MantisBT.")]
        public async Task<string> CreateTagAsync(
            [Description("The tag name.")] string name,
            [Description("Optional description for the tag.")] string? description = null)
        {
            try
            {
                var tag = new TagData
                {
                    name = name,
                    description = description
                };

                using var client = _mantisClient.CreateSoapClient();
                var tagId = await client.mc_tag_addAsync(_mantisClient.Username, _mantisClient.Token, tag);
                return $"Tag '{name}' created successfully! ID: {tagId}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating tag {TagName}", name);
                return $"Error creating tag: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Deletes a tag from MantisBT by its numeric ID.")]
        public async Task<string> DeleteTagAsync(
            [Description("The numeric ID of the tag to delete.")] int tag_id)
        {
            try
            {
                using var client = _mantisClient.CreateSoapClient();
                var success = await client.mc_tag_deleteAsync(_mantisClient.Username, _mantisClient.Token, tag_id.ToString());
                return success ? $"Tag {tag_id} deleted successfully!" : $"Failed to delete tag {tag_id}.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting tag {TagId}", tag_id);
                return $"Error deleting tag: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Adds one or more users as monitors (watchers) on an issue (requires MantisBT REST API enabled on the server).")]
        public async Task<string> AddIssueMonitorsAsync(
            [Description("The numeric ID of the issue.")] int issue_id,
            [Description("Comma-separated list of usernames to add as monitors.")] string usernames)
        {
            try
            {
                var userList = SplitIds(usernames);
                if (userList.Length == 0)
                {
                    return "Error adding monitors: provide at least one username.";
                }

                var restClient = _mantisClient.CreateRestClient();
                await restClient.AddMonitorsAsync(issue_id, userList);
                return $"Added {userList.Length} monitor(s) to issue {issue_id}: {string.Join(", ", userList)}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding monitors to issue {IssueId}", issue_id);
                return $"Error adding monitors: {ex.Message}";
            }
        }

        [McpServerTool]
        [Description("Removes a user from the monitors (watchers) list of an issue (requires MantisBT REST API enabled on the server).")]
        public async Task<string> RemoveIssueMonitorAsync(
            [Description("The numeric ID of the issue.")] int issue_id,
            [Description("Username of the monitor to remove.")] string username)
        {
            try
            {
                var restClient = _mantisClient.CreateRestClient();
                await restClient.RemoveMonitorAsync(issue_id, username.Trim());
                return $"Removed monitor '{username}' from issue {issue_id}.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing monitor {Username} from issue {IssueId}", username, issue_id);
                return $"Error removing monitor: {ex.Message}";
            }
        }

        private static void ApplyCustomFields(IssueData issue, Dictionary<string, string> updates)
        {
            var existingFields = issue.custom_fields?.ToList() ?? new List<CustomFieldValueForIssueData>();
            foreach (var kvp in updates)
            {
                var existing = existingFields.FirstOrDefault(f =>
                    f.field != null && string.Equals(f.field.name, kvp.Key, StringComparison.OrdinalIgnoreCase));
                if (existing != null)
                {
                    existing.value = kvp.Value;
                }
                else
                {
                    existingFields.Add(new CustomFieldValueForIssueData
                    {
                        field = new ObjectRef { name = kvp.Key },
                        value = kvp.Value
                    });
                }
            }
            issue.custom_fields = existingFields.ToArray();
        }

        private static string[] SplitIds(string ids)
        {
            return ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }
    }
}



