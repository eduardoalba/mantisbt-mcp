# 🗺️ MantisBT MCP Roadmap

Este arquivo serve como o repositório central para discussões arquiteturais, sugestões de melhorias e o planejamento da **Fase 2** do servidor MCP.

## 📌 Tópicos em Discussão

### 1. Robustez e Conectividade

- ✅ **Políticas de Retry:** Implementação de resiliência com Polly para lidar com instabilidades no SOAP e REST.
- ✅ **Health Checks:** Ferramenta para validar token, URL e versão do MantisBT (`CheckConnectivity`).

### 2. Expansão de Ferramentas (Baseado no SOAP API + Híbrido REST)

- ✅ **Gestão de Anexos de Issue:** Upload (`CreateAttachment` com suporte a `file_path` ou Base64) e download (`GetAttachment`) de arquivos.
- ✅ **Anexos na Mesma Nota:** `AddNote` com parâmetro opcional `file_paths` via MantisBT REST API (`/api/rest/issues/{id}/notes`).
- ✅ **Gestão de Anexos de Projeto:** Upload (`CreateProjectAttachment`), download (`GetProjectAttachment`) e listagem (`GetProjectAttachments`).
- ✅ **Filtros Customizados:** Listagem (`GetFilters`) e execução (`GetIssuesByFilter`) de filtros salvos.
- ✅ **Headers Leves:** `GetProjectIssueHeaders`, `GetFilterIssueHeaders` e `SearchIssueHeaders` para economia de contexto.
- ✅ **Gestão de Tags:** Listagem (`GetTags`), criação (`CreateTag`), remoção (`DeleteTag`) e associação (`SetIssueTags`) de tags.
- ✅ **Gestão de Projetos Avançada:** CRUD de projetos (`CreateProject`, `UpdateProject`, `DeleteProject`), usuários (`GetProjectUsers`), subprojetos (`GetSubprojects`) e Custom Fields (`GetProjectCustomFields`).
- ✅ **Edição Completa de Issues:** `UpdateIssue` com suporte a campos nativos (`summary`, `description`, `handler`, `priority`, `severity`, versões, etc.) e `custom_fields_json`.
- ✅ **Busca Avançada:** Busca por resumo exato (`SearchIssueBySummary`).
- ✅ **Enums Expandidos:** Inclusão de Access Levels, Project Status e Reproducibility em `GetSystemEnums`.
- ✅ **Gestão de Versões:** CRUD de versões de projeto para suporte a roadmaps de release.
- ✅ **Diagnóstico e Preferências:** `GetConfigString`, `GetUserPref` e `GetUserProfiles`.

### 3. Melhorias de Experiência (UX/AI)

- ✅ **MCP Prompts:** Fluxos prontos (`triage_issue`, `summarize_issue`, `draft_update`, `stale_issues_audit`, `new_requests_overview`).
- ✅ **Economia de Tokens / Payload:** Serialização ignorando campos `null`, modo `compact` nas buscas e download de anexos direto para arquivo (`output_path`).
- ✅ **Watchers / Monitors:** Adição e remoção de monitores via MantisBT REST API.
- **Resources:** Exposição de logs de erro e estatísticas do projeto como recursos MCP.
- **Busca Semântica Local:** Cache em SQLite para buscas complexas offline.

---
Última atualização: Dezembro de 2026
