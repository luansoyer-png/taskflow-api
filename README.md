# TaskFlow API

API REST desenvolvida em **C# / ASP.NET Core 8** para gerenciamento de usuários e tarefas, estruturada em camadas com **Entity Framework Core**, **PostgreSQL**, tratamento global de exceções (RFC 7807 `ProblemDetails`), paginação, filtros, busca por título e cobertura de testes unitários e de integração.

---

## 1. Problema que Resolve

Equipes e usuários frequentemente precisam de um serviço centralizado, consistente e previsível para organizar tarefas vinculadas a responsáveis, consultar demandas por status ou palavra-chave e paginar grandes volumes de registros sem degradar o desempenho da API ou do banco de dados.

A **TaskFlow API** demonstra os fundamentos essenciais de desenvolvimento Back-End moderno: modelagem relacional, separação de responsabilidades, validação rigorosa de entrada, contrato REST bem definido e testabilidade automatizada.

---

## 2. Funcionalidades

- Cadastro, listagem e consulta individual de usuários (`POST /api/users`, `GET /api/users`, `GET /api/users/{id}`).
- Impedimento de cadastro com e-mail duplicado (normalização para lowercase + índice único no banco + `409 Conflict`).
- Criação, consulta, edição e exclusão de tarefas (`POST`, `GET`, `PUT`, `DELETE /api/tasks`).
- Relacionamento relacional `1:N` entre usuários e tarefas (`User -> TaskItems`).
- Listagem de tarefas com **paginação** (`page`, `pageSize`), **filtro por status** (`Pending`, `InProgress`, `Completed`, `Cancelled`), **filtro por usuário** (`userId`) e **pesquisa case-insensitive por título** (`search`).
- Validação de dados com `DataAnnotations` e regras de domínio (ex.: data limite no passado bloqueada).
- Tratamento global de exceções padronizado com `ProblemDetails` e `traceId`.
- Endpoint de verificação de saúde (`GET /health`) e documentação interativa via **Swagger / OpenAPI**.

---

## 3. Tecnologias Utilizadas

| Categoria | Tecnologia |
| :--- | :--- |
| Linguagem & Runtime | C# 12 / .NET 8 (LTS) |
| Framework Web | ASP.NET Core Web API |
| ORM & Banco de Dados | Entity Framework Core 8 + PostgreSQL (`Npgsql`) |
| Documentação | Swagger / OpenAPI (`Swashbuckle.AspNetCore`) |
| Testes | xUnit + `WebApplicationFactory` + EF Core SQLite (in-memory) |
| Containers | Docker & Docker Compose |
| CI | GitHub Actions |

---

## 4. Arquitetura

A aplicação segue uma **Arquitetura em Camadas** clara e desacoplada via **Injeção de Dependências**:

```mermaid
flowchart LR
    Client["Cliente HTTP / Swagger"] --> MW["GlobalExceptionMiddleware"]
    MW --> Ctrl["Controllers (Users, Tasks)"]
    Ctrl --> Svc["Services (Regras de Negócio)"]
    Svc --> Repo["Repositories (Acesso a Dados)"]
    Repo --> Db["TaskFlowDbContext (EF Core)"]
    Db --> PG[("PostgreSQL")]
```

- **Controllers:** recebem requisições HTTP, validam DTOs e retornam códigos de status adequados (`200`, `201`, `204`, `400`, `404`, `409`).
- **Services:** encapsulam regras de negócio, normalizações, validações de domínio e mapeamento para DTOs.
- **Repositories:** isolam consultas LINQ, filtros, paginação e operações do EF Core.
- **Middleware:** intercepta exceções de domínio e erros inesperados, convertendo-os em `application/problem+json`.

---

## 5. Estrutura de Diretórios

```text
01-taskflow-api/
├── .config/
│   └── dotnet-tools.json
├── .github/workflows/
│   └── ci.yml
├── src/
│   └── TaskFlow.Api/
│       ├── Controllers/        # UsersController, TasksController
│       ├── Data/               # TaskFlowDbContext e Migrations EF Core
│       ├── Domain/             # Entidades (User, TaskItem) e Enums
│       ├── DTOs/               # Contratos de entrada/saída e PagedResult
│       ├── Exceptions/         # DomainException, NotFoundException, ConflictException
│       ├── Middleware/         # GlobalExceptionMiddleware
│       ├── Repositories/       # IUserRepository, ITaskRepository e implementações
│       ├── Services/           # IUserService, ITaskService e implementações
│       ├── Program.cs
│       └── appsettings.json
├── tests/
│   ├── TaskFlow.UnitTests/
│   └── TaskFlow.IntegrationTests/
├── .env.example
├── Dockerfile
├── docker-compose.yml
├── LICENSE
└── TaskFlow.sln
```

---

## 6. Pré-requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [PostgreSQL 16+](https://www.postgresql.org/) (ou [Docker + Docker Compose](https://www.docker.com/))

---

## 7. Instalação

```bash
git clone https://github.com/luansoyer-png/taskflow-api.git
cd taskflow-api
dotnet restore TaskFlow.sln
```

---

## 8. Configuração do Ambiente

Copie o arquivo de exemplo e ajuste as variáveis conforme seu ambiente local:

```bash
cp .env.example .env
```

Principais variáveis:
- `ConnectionStrings__DefaultConnection`: string de conexão PostgreSQL.
- `ASPNETCORE_ENVIRONMENT`: `Development` ou `Production`.

> **Importante:** nunca versionar o arquivo `.env` com credenciais reais.

---

## 9. Como Executar

### Opção A — Via .NET CLI (com PostgreSQL local)

```bash
dotnet tool restore
dotnet tool run dotnet-ef database update --project src/TaskFlow.Api
dotnet run --project src/TaskFlow.Api
```

Acesse o Swagger em: `http://localhost:5000/swagger` (ou porta exibida no console).

### Opção B — Via Docker Compose

```bash
docker compose up --build
```

API disponível em `http://localhost:8080/swagger`.

---

## 10. Como Executar os Testes

```bash
dotnet test TaskFlow.sln --configuration Release --verbosity normal
```

### Evidências de Testes Executados

| Suíte | Projeto | Testes Executados | Aprovados |
| :--- | :--- | :---: | :---: |
| Testes Unitários | `TaskFlow.UnitTests` | 9 | 9 |
| Testes de Integração | `TaskFlow.IntegrationTests` | 5 | 5 |
| **Total** | **TaskFlow.sln** | **14** | **14** |

- **Unitários:** cobrem normalização de e-mail, conflito de e-mail duplicado, usuário inexistente, criação com status padrão `Pending`, validação de prazo no passado, atualização, exclusão e cálculo de paginação.
- **Integração:** sobem a aplicação completa com `WebApplicationFactory<Program>` e SQLite in-memory para validar endpoints HTTP, códigos de status, filtros, busca case-insensitive, paginação, exclusão e `GlobalExceptionMiddleware`.

---

## 11. Exemplos de Endpoints

### Criar usuário

```bash
curl -X POST http://localhost:8080/api/users \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Luan Matos",
    "email": "luan@example.com"
  }'
```

### Criar tarefa

```bash
curl -X POST http://localhost:8080/api/tasks \
  -H "Content-Type: application/json" \
  -d '{
    "title": "Configurar CI no GitHub Actions",
    "description": "Executar build e testes automaticamente em push na main",
    "userId": "SEU_USER_ID_AQUI"
  }'
```

### Listar tarefas com filtro, pesquisa e paginação

```bash
curl "http://localhost:8080/api/tasks?status=Pending&search=github&page=1&pageSize=10"
```

### Atualizar tarefa

```bash
curl -X PUT http://localhost:8080/api/tasks/{id} \
  -H "Content-Type: application/json" \
  -d '{
    "title": "Configurar CI no GitHub Actions",
    "description": "Workflow validado com sucesso",
    "status": "Completed"
  }'
```

### Excluir tarefa

```bash
curl -X DELETE http://localhost:8080/api/tasks/{id}
```

---

## 12. Decisões Técnicas

- **DTOs separados das Entidades:** evita over-posting e desacopla o contrato HTTP do modelo de persistência.
- **Enums serializados como string:** melhora a legibilidade das payloads JSON e da documentação Swagger (`Pending` em vez de `0`).
- **Índices no banco de dados:** criados em `users.Email` (único), `tasks.Status`, `tasks.UserId` e `tasks.Title` para otimizar filtros frequentes.
- **SQLite in-memory nos testes de integração:** garante execução rápida e determinística em qualquer máquina e no GitHub Actions sem depender de serviço externo, preservando validações relacionais de chave estrangeira.

---

## 13. Limitações Conhecidas

- Não possui autenticação/autorização (esse foco é tratado de forma dedicada no projeto `identity-api`).
- Busca por título utiliza `ToLower().Contains(...)`, adequado para portfólio/volumes moderados, mas não substitui Full-Text Search em grandes bases.

---

## 14. Melhorias Futuras

- Adicionar ordenação dinâmica (`sortBy`, `sortDirection`).
- Integrar testes de integração contra PostgreSQL real usando **Testcontainers**.
- Implementar versionamento de API (`/api/v1/...`) e suporte a soft delete.
