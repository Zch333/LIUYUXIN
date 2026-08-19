# CLAUDE.md

> XinYi 当前工程与发布状态统一见 [`../docs/CURRENT-STATUS.md`](../docs/CURRENT-STATUS.md)：2026-08-19 为 **No-Go**。本文件提供执行约束，不替代供应链审计、运行验收或发布证据。

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

Admin.NET is a .NET-based universal permission management framework (通用权限开发框架). Backend: **Furion (.NET 10) + SqlSugarCore**. All backend build/run/test commands must use `C:\Program Files\dotnet\dotnet.exe` with the root and backend `global.json` files pinned to .NET SDK **10.0.303** and target framework **net10.0** unless a user explicitly authorizes otherwise. Frontend: **Vue 3.5 + Vite 8 + Element Plus 2 + TypeScript 6 + Pinia**. Packager manager: **pnpm 11.x**, requires Node >= 22.

## Repository Structure

```
Admin.NET-v2/
├── Admin.NET/                          # Backend .NET Solution
│   ├── Admin.NET.sln
│   ├── Admin.NET.Core/                 # Core library: entities, services, SqlSugar, Redis, ES, SignalR, infrastructure
│   ├── Admin.NET.Application/          # Business application layer (references Core + Plugins)
│   ├── Admin.NET.Web.Core/             # Web startup: DI, middleware, JWT/Signature auth (Furion AppStartup)
│   ├── Admin.NET.Web.Entry/            # Host entry point, Controllers, static files (wwwroot)
│   ├── Admin.NET.Test/                 # Test project
│   └── Plugins/                        # Plugin modules (ApprovalFlow, DingTalk, GoView, K3Cloud, ReZero, WorkWeixin)
└── Web/                                # Frontend SPA
    ├── src/
    │   ├── api/                        # Axios base setup (interceptors, request helpers)
    │   ├── api-services/               # Generated TypeScript API service classes (from `build-api`)
    │   ├── api-plugins/                # Plugin-specific API endpoints
    │   ├── components/                 # Shared Vue components (CardPro, TagSwitch, sysDict, etc.)
    │   ├── layout/                     # App shell (sidebar, navBars, routerView, main, logo, etc.)
    │   ├── router/                     # Vue Router: `route.ts` (static routes), `frontEnd.ts` / `backEnd.ts` (two routing modes)
    │   ├── stores/                     # Pinia stores (userInfo, routesList, tagsViewRoutes, themeConfig, keepAliveNames, etc.)
    │   ├── theme/                      # SCSS theme
    │   ├── utils/                      # Utilities (axios-utils, storage, loading, etc.)
    │   └── views/                      # Page views grouped by domain (system, home, login, approvalFlow, etc.)
    ├── lang/                           # i18n source (zh-cn → zh-hk, zh-tw, en, it)
    ├── api_build/                      # API generation scripts (build.bat / build.ps1)
    └── scripts/                        # translate.cjs, etc.
```

## Common Commands

### Frontend (Web/)

```bash
pnpm install                # Install dependencies (run first)
pnpm run dev                # Start dev server (default port from .env VITE_PORT)
pnpm run build              # Production build (terser minify, gzip, drop console)
pnpm run typecheck:xinyi    # XinYi TypeScript gate
pnpm run format:check:xinyi # Read-only XinYi first-party Prettier gate
pnpm run audit:prod         # Official-registry production dependency gate
pnpm run lint-fix           # ESLint --fix src/
pnpm run format             # Prettier --write .
pnpm run build-api          # Generate TS API service classes from C# controllers (Windows .bat)
pnpm run build-api-ps       # Same, using PowerShell
pnpm run translate          # Generate i18n lang/index.json
```

Dev server proxies `/Upload` to `VITE_API_URL` (configured in `.env` / `.env.development`).

### Backend (Admin.NET/)

```powershell
& 'C:\Program Files\dotnet\dotnet.exe' --version
& 'C:\Program Files\dotnet\dotnet.exe' build Admin.NET\Admin.NET.sln
& 'C:\Program Files\dotnet\dotnet.exe' run --project Admin.NET\Admin.NET.Web.Entry\Admin.NET.Web.Entry.csproj
& 'C:\Program Files\dotnet\dotnet.exe' test Admin.NET\Admin.NET.Test\Admin.NET.Test.csproj
```

If `--version` is not exactly `10.0.303`, stop and report the SDK mismatch. Do not validate backend work with SDK `10.0.302`, `8.0.423`, `6.0.428`, or any other installed SDK.

Shipped configuration must not auto-generate schemas or seed data. `Database.json` keeps connection strings empty, `AllowDangerousInitialization=false`, and every initialization flag disabled; use an approved secure configuration source and migration window for runtime provisioning.

## Architecture Notes

### Backend Layering & Dependency Direction

```
Admin.NET.Web.Entry  →  Admin.NET.Web.Core  →  Admin.NET.Core
                                    ↓
                         Admin.NET.Application  →  Admin.NET.Core + Plugins
```

- **Admin.NET.Core**: All infrastructure — SqlSugar (ORM), Redis (NewLife.Redis), Elasticsearch (NEST), SignalR hubs, Sundial job scheduler, JWT/Signature auth, OSS (file storage), SMS/mail, WeChat/Alipay SDKs, entity models (SysUser, SysRole, SysMenu, etc.), and service interfaces.
- **Admin.NET.Application**: Default example business layer. Per README convention, each application system should create its own Application project referencing Core. Switch apps by changing the project reference in Web.Entry.
- **Admin.NET.Web.Core**: `Startup.cs` configures all DI services (`AddSqlSugar`, `AddJwt`, `AddCache`, `AddSchedule`, `AddCorsAccessor`, etc.) via Furion's `[AppStartup]` convention.

### Frontend Dual Routing Mode

The router supports two modes, toggled via `stores/themeConfig.ts` → `isRequestRoutes`:

1. **Back-end control** (`isRequestRoutes = true`): Menu routes are fetched from the backend API (`SysMenuApi`). Used when the system has menu/role management UIs.
2. **Front-end control** (`isRequestRoutes = false`): Routes are defined statically in `router/route.ts` and filtered by user roles from `userInfo`.

### API Generation Pipeline

`api_build/build.bat` (or `build.ps1`) generates TypeScript API service files in `src/api-services/` from the C# controllers. The generated files are checked into source control. Run this when backend controllers change.

### Key Stores (Pinia)

- `userInfo` — current user, roles, permissions, constant enums, dictionary data
- `routesList` — processed menu routes (nested, ready for rendering)
- `tagsViewRoutes` — open tab/tag views (multi-tab page system)
- `themeConfig` — theme settings, layout mode, `isRequestRoutes` toggle

### Path Alias

Frontend uses `/@/` alias mapping to `Web/src/` (configured in both `tsconfig.json` paths and `vite.config.ts` resolve.alias).

## .NET 10 / C# 14 Coding Style

To guide AI coding agents toward utilizing modern backend features, follow these guidelines:

### 1. Framework & SDK Constraints
- **Primary Framework**: Target `net10.0` for new backend features.
- **SDK Verification**: Ensure build/test commands execute under .NET SDK `10.0.303`.
- **Language Version**: Do not set `LangVersion=latest` in project files. Prefer omitting `<LangVersion>` entirely and let the SDK select the C# version from the target framework. Only add an explicit conditional `<PropertyGroup Condition="'$(TargetFramework)' == 'net10.0'"><LangVersion>14.0</LangVersion></PropertyGroup>` when there is a proven build reason.

### 2. Recommended C# Syntax
- **`record` / `record struct`**:
  - Use `sealed record` for immutable DTOs, query outputs, command results, domain events, and small value objects (leveraging value equality and `with` expressions).
  - Use `readonly record struct` only for small, immutable, allocation-sensitive value objects such as IDs, quantities, percentages, or coordinates.
  - Do not convert SqlSugar database entities, mutable persistence models, controllers, services, or framework-bound models to records.
- **`required` / `init`**:
  - Prefer `required` and `init` for command objects, options, configuration models, immutable DTOs, and explicit construction models when framework binding and serializers support them.
  - Avoid applying `required` / `init` blindly to ORM entities, generated API models, or models that require mutable setters for framework binding.
- **Switch Expressions**: Prefer `switch` expressions over verbose `switch-case` statements to simplify branching logic.
- **Pattern Matching**: Actively use property, positional, relational, and logical patterns to simplify type testing and conditions.
- **Null Operators**: Use `??`, `??=`, `?.`, and `?[]` to prevent null-reference exceptions cleanly.
- **C# 14 Null-Conditional Assignment**: Use `obj?.Property = value` or `obj?[index] = value` for trivial conditional assignment when skipping the assignment on null is the intended behavior. Do not use it when null should be treated as an invariant violation; fail fast instead of silently swallowing the issue.
- **C# 14 Field-Backed Properties**: Use the `field` keyword in property accessors to reference the compiler-generated backing field instead of declaring private fields manually. Be careful when a type already contains a member named `field`; use `@field` for the existing member if needed, or avoid this syntax to prevent ambiguity.
- **Collection Expressions**: Use `[item1, item2]` instead of `new[]` or `new List<T>()`, and use the spread operator `..` for collection manipulation.
- **Primary Constructors**:
  - Use primary constructors for small services, handlers, validators, and immutable dependency holders when they reduce constructor boilerplate.
  - Avoid them when the type has complex initialization, multiple constructors, inheritance constraints, or framework requirements for a parameterless constructor. Note: parameters are available in the type body; compilers only generate storage if used by members, it is not direct automatic field binding.
- **Extension Methods & C# 14 Extension Members**:
  - Use extension methods or C# 14 extension members (extension properties, static members, operators) only for pure, side-effect-free domain semantics and utility behavior.
  - Extension properties are allowed only when they express cheap, low-cost derived state.
  - Do not hide database access, HTTP calls, Redis access, file IO, message queue operations, workflow submission, or major state transitions inside extension methods or extension members.
- **LINQ**: Prefer LINQ method chains for declarative collection processing.
- **`nameof`**: Always use `nameof(variable)` instead of hardcoded strings in exceptions, logging, and validations.

### 3. Usage Rules & Prohibitions
- **Maintain Readability**: Do not write overly clever, nested, or compressed expressions that compromise readability.
- **Side-Effect-Free Extensions**: Never hide side effects (e.g., database writes, major state mutations) inside extension methods.
- **No records for ORM Entities**: SqlSugar relies on mutable models and tracking. Do not convert database entities to `record` or apply `init`/`required` modifiers to them unless explicitly designed.
- **No `dynamic`**: Avoid `dynamic` in business logic to ensure compiler-enforced type safety.
- **No Public API or Schema Changes**: Modern syntax updates must not modify public APIs, database structures, permissions, menus, or seed data unless authorized.
- **Modernize only touched code paths**: Modernize only the code path touched by the current task. Do not run repository-wide or wide-ranging syntax modernization unless explicitly requested.
