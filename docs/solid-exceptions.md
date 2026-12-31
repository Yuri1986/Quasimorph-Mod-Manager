# SOLID exceptions

Every exception to SOLID needs the maintainer's approval before the code is written (see CLAUDE.md). Each approved exception
gets a row here and a code comment on the class that points to its row.

| Date | Class | Principle | Reason | Approved by |
| --- | --- | --- | --- | --- |
| 2026-11-29 | `WindowsRecycleBin` (QMM.Platform, nested `NativeMethods`) | Minimize static classes | `[LibraryImport]` P/Invoke declarations must be `static partial` methods. They are kept private, nested inside the one class that implements the injected `ISystemTrash`, so nothing else can call them. | The maintainer (F05 decision, 2026-11-29) |
