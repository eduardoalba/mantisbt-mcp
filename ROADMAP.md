# 🗺️ MantisBT MCP Roadmap

Histórico de entregas do servidor MCP (`v1.3.2`). Todas as frentes planejadas para a cobertura completa da API SOAP + extensões REST foram concluídas.

## ✅ Entregue (v1.0 → v1.3.2)

### 1. Robustez e Conectividade

- **Políticas de Retry:** Resiliência com Polly (backoff exponencial + jitter) para falhas transitórias no SOAP e REST.
- **Health Checks:** `CheckConnectivity` para validar URL, token e versão do MantisBT (`mc_version`).
- **Observabilidade (MCP Resource):** `mantis://logs/latest` lê as últimas 200 linhas do log local (`%AppData%\mantisbt-mcp\logs`) sem cache ou banco local.

### 2. Ferramentas SOAP + Híbrido REST

- **Issues & Workflow:** Leitura (`GetIssue`, `GetIssueBatch`), criação completa (`CreateIssue`), edição de campos nativos e custom fields (`UpdateIssue`), mudança de status/resolução (`UpdateIssueStatus`), exclusão confirmada (`DeleteIssue`), check-in (`CheckinIssue`), relacionamentos e busca (`SearchIssues`, `SearchIssuesByText`, `SearchIssueBySummary`, `SearchIssueIds`, `GetMyIssues`, `GetIssueHistory`, `IssueExists`, `GetBiggestIssueId`).
- **Headers Leves:** `GetIssueHeaders`, `GetProjectIssueHeaders`, `GetFilterIssueHeaders` e `SearchIssueHeaders` para economia de contexto.
- **Notas e Anexos:** `AddNote` (com `file_paths` atômico via REST API), `UpdateNote`, `DeleteNote`, `CreateAttachment` (`file_path` ou Base64), `GetAttachment` (`output_path` direto em disco) e `DeleteAttachment`.
- **Watchers / Monitors:** `AddIssueMonitors` e `RemoveIssueMonitor` via MantisBT REST API.
- **Tags:** `GetTags`, `CreateTag`, `DeleteTag` e `SetIssueTags`.
- **Projetos, Versões, Categorias e Filtros:** CRUD de projetos (`CreateProject`, `UpdateProject`, `DeleteProject`), metadados (`GetMyProjects`, `GetProjectIdByName`, `GetSubprojects`, `GetProjectUsers`, `GetProjectCustomFields`), anexos de projeto (`GetProjectAttachments`, `GetProjectAttachment`, `CreateProjectAttachment`, `DeleteProjectAttachment`), CRUD de versões, categorias, filtros salvos (`GetFilters`, `GetIssuesByFilter`), enums do sistema e preferências/diagnóstico (`GetConfigString`, `GetUserPref`, `GetUserProfiles`).

### 3. Experiência de Uso (UX/AI) & Qualidade

- **MCP Prompts:** `triage_issue`, `summarize_issue`, `draft_update`, `stale_issues_audit` e `new_requests_overview`.
- **Economia de Tokens:** Serialização ignorando campos `null`, modo `compact` nas buscas e download/upload de anexos direto por caminho de arquivo.
- **Testes Automatizados:** Suíte unitária cobrindo tools SOAP, `MantisRestClient` (com `HttpMessageHandler` mockado), prompts e resources.

---
Última atualização: Dezembro de 2026
