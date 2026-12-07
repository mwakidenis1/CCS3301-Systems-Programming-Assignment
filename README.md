# Commercial Parking Management System (C# Windows Forms)

![Commercial Parking Management System](licensed-image.jpg)

A single Windows Forms application (.NET 8) that models a commercial parking
operation while demonstrating core operating system concepts through working
controls.

## Business Purpose
Commercial Parking Management System simulates a retail/mall/office parking lot with a gate controller,
bay & attendant monitor, billing & audit worker, and external sensor/attendant
clients. It shows how a business program interacts with the operating system
(process creation, system calls, shared memory, message queues, sockets, I/O,
file subsystem) and how separate components communicate through OS primitives.

## Modules
**GATE CONTROLLER - Process Management**
Launch, stop, suspend, resume gate controller processes using P/Invoke system calls.

**GATE & BILLING MESSAGE QUEUE - IPC**
Named pipe message queue for ordered gate & billing events (producer/consumer).

**BAY & GATE STATE - Shared Memory**
Memory-mapped file + named mutex for live bay/gate state shared across gates & monitor.

**EXTERNAL SENSOR / ATTENDANT - Sockets**
TCP listener on 127.0.0.1 for external sensor/attendant client commands.

**TRANSACTION BUFFERS - Memory Management**
Transaction buffers, working set, GC heap, allocation/release.

**RECEIPT PRINTER & LOGS - I/O Subsystem**
Receipt printer, drive I/O with byte counts and timing.

**TRANSACTION LOGS & REPORTS - File Subsystem**
Transaction logs, history CSV, receipts (create/read/write/copy/move/delete).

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

---

## Documentation (merged from documentation.txt)

### 1. What is Commercial Parking Management System?
Commercial Parking Management System is a desktop application built with C# and Windows Forms on the
.NET 8 framework. It simulates a commercial parking operation (mall, office
garage, event lot) while demonstrating how core operating system concepts
interact with the OS kernel and with other programs.

It is NOT a real parking system. It is a lab/demo app that runs as a normal
Windows program and shows how an OS manages processes, memory, I/O, files,
communication between programs, sockets, and shared memory.

The entry point is Program.cs, which uses the Windows Forms message loop
(Application.Run) and opens a Main Menu form. From the Main Menu you can open
separate module windows, one for each OS concept:

  1. Process Management - Gate Controller
  2. IPC - Gate & Billing Message Queue
  3. Shared Memory - Bay & Gate State
  4. Sockets - External Sensor / Attendant
  5. Memory Management - Transaction Buffers
  6. I/O Subsystem - Receipt Printer & Logs
  7. File Subsystem - Logs & Reports

The UI is built entirely in code (no Visual Studio Designer files). Ui.cs is a
small helper class that creates buttons, toolbars, and log boxes.

### 2. How it is built (.NET Windows Forms)
- Language: C#
- Framework: .NET 8 (net8.0-windows)
- UI library: System.Windows.Forms
- Project type: WinExe (a Windows desktop application with a window)
- Entry point: Program.cs Main() with [STAThread] attribute (required by
  Windows Forms because the UI message loop and COM dialogs run on a
  single-threaded apartment thread).
- Main form: MainMenuForm.cs shows buttons (7 modules + Exit). Clicking a
  module button opens that module's form as a child window.

To run: open TinyOS.csproj in Visual Studio and press F5, or run "dotnet run"
in the folder. The app targets .NET 8, so the .NET 8 SDK or runtime must be
installed.

### 3. Module 1 - Process Management (ProcessForm.cs)
A process is a running program with its own memory space and a unique Process
ID (PID). The OS creates, schedules, suspends, and terminates processes.

Controls:
  - Refresh: lists all running processes (name, PID, working set memory).
  - Start: launches a program using Process.Start() (asks Windows to create a
    new process via CreateProcess).
  - Stop: closes a process politely (CloseMainWindow) then force-kills it.
  - Suspend / Resume: pauses or resumes all threads of the selected process.

Suspend/resume uses P/Invoke to call native ntdll.dll functions
(NtSuspendProcess / NtResumeProcess) after opening the process with
OpenProcess (kernel32.dll). Every action is wrapped in try/catch.

### 4. Module 2 - IPC: Gate & Billing Message Queue (IpcForm.cs)
Processes have isolated memory, so they need OS channels to talk.

Named Pipe: a kernel object (\\.\pipe\COMMERCIAL PARKING MANAGEMENT SYSTEMEvents) that one process
listens on (server) and another connects to (client). It acts as a message
queue: the gate controller writes an event; the billing worker reads it.

RECEIVER (Server) - Start Receiver:
  - Starts a background Task so the UI does not freeze.
  - Loops accepting one client connection at a time via
    NamedPipeServerStream.WaitForConnectionAsync().
  - Reads the incoming text message and logs it with a timestamp.
  - Stop Receiver cancels the token and breaks the loop.

SENDER (Client) - Enqueue Event:
  - Creates NamedPipeClientStream to ".", the pipe name, PipeDirection.Out.
  - Connects with a 2000 ms timeout (fails if no receiver).
  - Writes the event message via StreamWriter and flushes it.

An in-memory ConcurrentQueue models an OS dispatcher holding messages until a
worker consumes them (producer/consumer pattern). All pipe operations are
wrapped in try/catch. Ui.Log marshals background-thread writes to the UI thread.

### 5. Module 3 - Shared Memory: Bay & Gate State (SharedMemoryForm.cs)
Shared memory lets multiple processes read/write the same physical RAM region
without copying data through the kernel on every access. In Windows this is a
memory-mapped file (CreateFileMapping / MapViewOfFile via P/Invoke to
kernel32.dll), wrapped by System.IO.MemoryMappedFiles. A named Mutex
(CreateMutex / WaitForSingleObject / ReleaseMutex) guards reads/writes so two
gates or a monitor never read half-updated counts or over-allocate the last bay.

Controls:
  - Write Shared State: writes zone/capacity/occupied/gate status/heartbeat to
    the shared page under a mutex.
  - Read Shared State: reads the shared page under a mutex.
  - Lock / Unlock (Mutex): acquires/releases a demo mutex to simulate exclusive
    gate access.

Business role: entrance displays and attendant screens get near-instant state
reads every tick without serializing full status payloads over a queue.

### 6. Module 4 - Sockets: External Sensor / Attendant (SocketForm.cs)
A socket is a network endpoint identified by an IP address + port. Sockets let
programs on the same or different machines talk over TCP/IP.

Controls:
  - Start Listener: binds a TcpListener to 127.0.0.1:54321 and accepts
    connections on a background thread.
  - Stop Listener: cancels the token and stops the listener.
  - Connect & Send: opens a TcpClient to 127.0.0.1:54321, sends a command
    (e.g. "ENTER KDA 123A"), and reads the acknowledgement.

Business role: an external gate-simulator or attendant client connects over
TCP and sends commands/events to the system. The listener logs accept/recv/
close as OS socket interactions.

### 7. Module 5 - Memory Management (MemoryForm.cs)
Shows system/process memory info and lets you allocate/release memory buffers
and force GC.Collect(). Live counters show allocation and release are visible.

### 8. Module 6 - I/O Subsystem (IoForm.cs)
Lists system drives (DriveInfo.GetDrives()) and provides timed read/write of a
test receipt file. Shows OS cache behavior and byte counts for receipt printer
and durable log writes.

### 9. Module 7 - File Subsystem (FileForm.cs)
Basic file and directory operations using System.IO: browse/select a folder or
file, create a file or folder, read/append/edit text content, copy/move/delete
a test file, and show basic file metadata (size, creation/modified time,
attributes).

### 10. Error Handling and Safety
- Every module wraps its actions in try/catch blocks.
- Log boxes show timestamped messages so you can see what succeeded or failed.
- Cancellations (file dialogs, process stop confirmation) are respected.
- The socket listener and receiver thread are cancelled cleanly when closed.
- Memory blocks are cleared and GC.Collect() is called when the memory window
  closes.

### 11. Files in this project
  Program.cs        - Entry point; starts the Main Menu form.
  MainMenuForm.cs   - Main menu with 7 module buttons + Exit.
  ProcessForm.cs    - Module 1: Process Management (Gate Controller).
  IpcForm.cs        - Module 2: IPC message queue (Named Pipes).
  SharedMemoryForm.cs - Module 3: Shared Memory (memory-mapped files + mutex).
  SocketForm.cs     - Module 4: Sockets (TCP listener on 127.0.0.1).
  MemoryForm.cs     - Module 5: Memory Management.
  IoForm.cs         - Module 6: I/O Subsystem.
  FileForm.cs       - Module 7: File Subsystem.
  Ui.cs             - Helper class for buttons, toolbars, log boxes, size text.
  TinyOS.csproj     - Project file (.NET 8, Windows Forms).
  BUSINESS_CASE.md  - Parking business case and OS-primitive mapping.
  documentation.txt - This file.

---

END OF DOCUMENTATION
