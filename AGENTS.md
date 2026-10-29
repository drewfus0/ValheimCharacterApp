# Agent Guidelines — Valheim Character Vault

## Git Commit on Task Completion (Mandatory)
- **Always create a git commit upon completing a task** containing the code (and relevant doc) changes for that task.
- Before committing, verify the project builds cleanly (`dotnet build`) with zero errors and check `git status` / `git diff` so only task-related files are staged (never commit temporary scratch scripts or build artifacts).
- Use clear, descriptive commit messages (e.g., `feat: ...`, `fix: ...`, `perf: ...`, `docs: ...`).

## Task & Documentation Workflow
- **`Todo.md`**: Serves as the active list and scratchpad for incoming tasks, outstanding issues, and features to be done. Clear completed tasks from `Todo.md` once done (keeping only the standing header instructions at the top), and move/record completed feature summaries into `Done.md` where appropriate.
- **`CharacterFileStructure.md` & `Done.md`**: Keep specifications, roadmap status, and completed milestone logs accurate when adding features or parsing changes.

## Project Constraints
- **Strict Read-Only Save Handling**: Never write to, overwrite, or modify `.fch` or `.fwl` Valheim save files. Always open save files in read-only mode with `FileShare.ReadWrite`.
- **Standalone Zero-Dependency Binary**: Maintain compatibility with single-file self-contained publishing (`C# / .NET 9 + Avalonia UI`) without introducing external runtime dependencies.

