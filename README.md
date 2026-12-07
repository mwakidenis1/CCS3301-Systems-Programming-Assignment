# COMMERCIAL PARKING MANAGEMENT SYSTEM - Commercial Parking Management System (C# Windows Forms)

![Commercial Parking Management System](licensed-image.jpg)

A single Windows Forms application (.NET 8) that models a commercial parking
operation while demonstrating core operating system concepts through working
controls.

## Business Purpose
COMMERCIAL PARKING MANAGEMENT SYSTEM simulates a retail/mall/office parking lot with a gate controller,
bay & attendant monitor, billing & audit worker, and external sensor/attendant
clients. It shows how a business program interacts with the operating system
(process creation, system calls, shared memory, message queues, sockets, I/O,
file subsystem) and how separate components communicate through OS primitives.

## Modules
1. **Process Management** - Launch, stop, suspend, resume gate controller processes using P/Invoke system calls.
2. **IPC - Message Queue** - Named pipe message queue for ordered gate & billing events (producer/consumer).
3. **Shared Memory** - Memory-mapped file + named mutex for live bay/gate state shared across gates & monitor.
4. **Sockets** - TCP listener on 127.0.0.1 for external sensor/attendant client commands.
5. **Memory Management** - Transaction buffers, working set, GC heap, allocation/release.
6. **I/O Subsystem** - Receipt printer, drive I/O with byte counts and timing.
7. **File Subsystem** - Transaction logs, history CSV, receipts (create/read/write/copy/move/delete).

## Run in Visual Studio
1. Open TinyOS.csproj in Visual Studio 2022.
2. Press F5. Targets .NET 8 (net8.0-windows).
3. Or run `dotnet run` from the project folder.

## OS Concepts Demonstrated
- Process lifecycle via `System.Diagnostics` + `kernel32.dll` / `ntdll.dll` P/Invoke.
- Named pipes (`System.IO.Pipes`) as a message queue for IPC.
- Memory-mapped files (`System.IO.MemoryMappedFiles`) + named Mutex as shared memory.
- TCP sockets (`System.Net.Sockets`) on 127.0.0.1 for external clients.
- Drive I/O (`System.IO.DriveInfo`), timed reads/writes.
- File operations (`System.IO`) mapping to Win32 file APIs.

All actions are wrapped in try/catch; cancelled or denied actions log instead of crashing.

