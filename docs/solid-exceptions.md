# SOLID exceptions

Every exception to SOLID needs Jerzy's approval before the code is written (see CLAUDE.md). Each approved exception
gets a row here and a code comment on the class that points to its row.

| Date | Class | Principle | Reason | Approved by |
| --- | --- | --- | --- | --- |
| 2026-11-29 | `WindowsRecycleBin` (QMM.Platform, nested `NativeMethods`) | Minimize static classes | `[LibraryImport]` P/Invoke declarations must be `static partial` methods. They are kept private, nested inside the one class that implements the injected `ISystemTrash`, so nothing else can call them. | Jerzy (F05 decision, 2026-11-29) |
| 2026-12-05 | `ShellFileDrag` (QMM.Tests.E2E, nested `NativeMethods`) | Minimize static classes | Same pattern as `WindowsRecycleBin`: the `[LibraryImport]` declarations for OLE's `DoDragDrop`, the shell item and the cursor must be `static partial` methods. They are private, nested inside the one test helper that drags a file onto QMM's window. | Jerzy (standing rule: P/Invoke statics allowed as a private nested class) |
