# 🗺️ MantisBT MCP Roadmap

Histórico de entregas e próximos passos opcionais do servidor MCP (`v1.3.1`).

## ✅ Entregue (v1.0 → v1.3.1)

### 1. Robustez e Conectividade

- **Políticas de Retry:** Resiliência com Polly (backoff exponencial + jitter) para falhas transitórias no SOAP e REST.
- **Health Checks:** `CheckConnectivity` para validar URL, token e versão do MantisBT (`mc_version`).

### 2. Ferramentas SOAP + Híbrido REST

- **Issues & Workflow:** Leitura (`GetIssue`, `GetIssueBatch`), criação completa (`CreateIssue`), edição de campos nativos e custom fields (`UpdateIssue`), mudança de status/resolução (`UpdateIssueStatus`), exclusão confirmada (`DeleteIssue`), check-in (`CheckinIssue`), relacionamentos e busca (`SearchIssues`, `SearchIssuesByText`, `SearchIssueIds`, `GetMyIssues`, `GetIssueHistory`, `IssueExists`, `GetBiggestIssueId`).
- **Headers Leves:** `GetIssueHeaders`, `GetProjectIssueHeaders`, `GetFilterIssueHeaders` e `SearchIssueHeaders` para economia de contexto.
- **Notas e Anexos:** `AddNote` (com `file_paths` atômico via REST API), `UpdateNote`, `DeleteNote`, `CreateAttachment` (`file_path` ou Base64), `GetAttachment` (`output_path` direto em disco) e `DeleteAttachment`.
- **Watchers / Monitors:** `AddIssueMonitors` e `RemoveIssueMonitor` via MantisBT REST API.
- **Tags:** `GetTags`, `CreateTag`, `DeleteTag` e `SetIssueTags`.
- **Projetos, Versões, Categorias e Filtros:** CRUD de projetos (`CreateProject`, `UpdateProject`, `DeleteProject`), listagem/lookup (`GetMyProjects`, `GetProjectIdByName`), CRUD de versões, categorias, filtros salvos (`GetFilters`, `GetIssuesByFilter`), enums do sistema e preferências/diagnóstico (`GetConfigString`, `GetUserPref`, `GetUserProfiles`).

### 3. Experiência de Uso (UX/AI)

- **MCP Prompts:** `triage_issue`, `summarize_issue`, `draft_update`, `stale_issues_audit` e `new_requests_overview`.
- **Economia de Tokens:** Serialização ignorando campos `null`, modo `compact` nas buscas e download/upload de anexos direto por caminho de arquivo.

## 📌 Próximos Passos Opcionais

- **MCP Resources (Logs):** Exposição de logs locais (`%AppData%\mantisbt-mcp\logs\server.log`) como recurso somente leitura para autodiagnóstico (sem banco local ou cache).
- **Exposição de Tools SOAP já mapeadas no `IMantisSoapClient`:** Anexos de projeto (`mc_project_attachment_*`), usuários do projeto (`mc_project_get_users`), subprojetos (`mc_project_get_all_subprojects`) e definições de custom fields (`mc_project_get_custom_fields`), caso haja demanda.
- **Cobertura de Testes REST:** Testes unitários dedicados ao `MantisRestClient` com `HttpMessageHandler` mockado.

---
Última atualização: Dezembro de 2026
