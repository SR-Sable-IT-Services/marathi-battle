# Ganimi Kava

At the start of every new chat read, in order: docs/PROGRESS.md, docs/PLAN.md, docs/DECISIONS.md,
docs/CHANGELOG.md, docs/BACKEND_PLAN.md, docs/CONTENT_SCHEMA.md. Full brief: docs/BRIEF.md.
Continue from PROGRESS.md.

- One module at a time; update the docs after every step and commit.
- Nothing hardcoded: all content and tuning is JSON data.
- Unity cannot run here: provide scripts + Editor menu generators, short numbered Editor steps, and always say
  what is untested.
- Test engine-free code with `dotnet test tools/dotnet-tests/Tests/Tests.csproj` (install `dotnet-sdk-8.0` with apt).
- Keep explanations short.
