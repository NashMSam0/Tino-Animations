# PostgreSQL hosting

The production database for The African Imagination Library is hosted by Supabase in the `eu-west-1` region. The project is on the Free plan and currently contains the initial EF Core schema and catalogue seed rows.

## Free plan limits

- 500 MB database per project and 5 GB monthly egress.
- Free projects can pause after a week of low activity.
- The Free plan has no production SLA or automatic backups.

Treat this as a launch-preparation environment. Before relying on it for paying readers, review the current Supabase plan, backup and uptime terms.

## API connection

The backend uses `Npgsql.EntityFrameworkCore.PostgreSQL`. Its connection key remains `ConnectionStrings:Tino`; supply the Supabase connection string only through the API host's secret manager as `ConnectionStrings__Tino`.

For a persistent API host on IPv4, choose Connect > Session pooler in the Supabase dashboard. For migrations, use the direct database connection where IPv6 is available, or the session pooler otherwise. Keep SSL enabled. Never put the password in this file, the frontend, or Git.

The PostgreSQL migrations live in `Tino.PostgresMigrations`, selected by the API at runtime. The previous SQL Server migrations remain in `Tino.Infrastructure` for reference and are not used by the PostgreSQL API. PostgreSQL Identity tables are placed in the `identity` schema, separate from the public Data API schema.

Row Level Security is enabled on all 14 application tables. No Supabase client policies are defined, so the Supabase Data API cannot read or write these tables. The ASP.NET backend must use its private PostgreSQL connection. The checked-in SQL for this security step is `Tino.PostgresMigrations/Scripts/enable_rls_all_tino_tables.sql`.

## Apply future migrations

From the repository root, set `ConnectionStrings__Tino` in the current PowerShell session to the database connection string from Supabase, then run:

```powershell
dotnet ef database update --project backend/src/Tino.PostgresMigrations/Tino.PostgresMigrations.csproj --startup-project backend/src/Tino.Api/Tino.Api.csproj --context TinoDbContext
```

`Database:AutoMigrate` remains false in production; run schema changes as a reviewed deployment step.
