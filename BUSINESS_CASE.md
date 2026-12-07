BUSINESS CASE - COMMERCIAL PARKING MANAGEMENT SYSTEM Commercial Parking Management System
==============================================================

1. PURPOSE
--------------------------------------------------------------------------------
COMMERCIAL PARKING MANAGEMENT SYSTEM is a desktop business application that simulates a commercial parking
operation (mall, office garage, event lot) while demonstrating how core
operating system concepts - system calls, shared memory, message queues,
sockets, processes, memory management, I/O, and the file subsystem - interact
with the OS kernel and with external programs.

It is built as a single C# Windows Forms (.NET 8) project. It is not a
production parking system; it is a working lab that shows *how* a business
system talks to the operating system and how separate business components
(gate controller, bay monitor, billing worker, external sensor simulator)
communicate through OS-provided mechanisms.

2. BUSINESS SCENARIO
--------------------------------------------------------------------------------
Commercial parking lots, malls, and office garages lose revenue and cause
bottlenecks when:

  - Gate lag during peak entry/exit: fee calculation, receipt file writes, or
    external ticket/log viewers block the gate controller while cars wait
    behind a barrier.
  - Stale bay availability: entrance signs and attendant screens show wrong
    open-slot counts when multiple gates or simulators update state
    concurrently.
  - Unverified external triggers: loop sensors, license-plate/ticket
    simulators, or external audit tools need a clear OS interface rather than
    direct in-memory coupling.

COMMERCIAL PARKING MANAGEMENT SYSTEM models a multi-process parking architecture:

  | Process                  | Business Role                                                                 |
  |--------------------------|-------------------------------------------------------------------------------|
  | Gate Controller          | Simulates vehicle arrival, checks open bays, opens/closes gates, triggers    |
  |                          | checkout. Invokes OS process/file/clock APIs; updates shared memory under a  |
  |                          | lock; enqueues gate & billing events.                                         |
  | Bay & Attendant Monitor  | Shows live open/occupied bays per zone, gate state (OPEN/CLOSED/FULL),       |
  |                          | active vehicle count. Reads shared memory fast without blocking; inspects    |
  |                          | running helper processes via OS calls.                                        |
  | Billing & Audit Worker   | Consumes exit/payment messages, computes parking duration/fee, writes        |
  |                          | durable receipts/logs, updates history. Dequeues messages FIFO; calls OS     |
  |                          // file/flush APIs; launches external receipt/log   |
  |                          | viewer when requested.                                                        |

3. HOW THE SYSTEM INTERACTS WITH THE OS AND OTHER PROGRAMS
--------------------------------------------------------------------------------

  a) System Calls & OS Interaction
     - Launch or inspect helper/external programs (opening a generated receipt
       or log file in Notepad, or a standalone gate-simulator client) via
       System.Diagnostics.Process and read PID/status.
     - File & clock calls: query system/monotonic timestamps for entry/exit
     times, create/append/flush durable transaction logs, check disk/file
     attributes.
     - Activity Log: record each OS interaction (API/operation name, target
     path/PID/handle, status, timestamp) to demonstrate kernel/OS interaction.

  b) Shared Memory (Fast Bay & Gate State)
     - What goes in shared memory: total capacity, occupied bay count,
       available bays by zone, active gate status flags, last heartbeat.
     - Synchronization: guard reads/writes with a named mutex/semaphore so two
       gates or a monitor reader never read half-updated counts or over-allocate
       the last bay.
     - Why shared memory: entrance displays and attendant screens need
       near-instant state reads every tick without serializing full status
       payloads over a queue. Implemented via memory-mapped files
       (CreateFileMapping / MapViewOfFile via P/Invoke, wrapped by
       System.IO.MemoryMappedFiles).

  c) Message Queues (Ordered Gate & Billing Events)
     - What goes in the queue: ordered discrete events such as VEHICLE_ENTERED
       (plate/ticket ID, zone, timestamp), VEHICLE_EXITED (plate/ticket ID,
       exit time), FEE_CALCULATED, BARRIER_FAULT.
     - Why message queues: decouples fast gate triggers from slower disk writes
       or receipt generation, preserving exact event order even if the billing
       worker pauses briefly. Implemented via Named Pipe
       (NamedPipeServerStream/NamedPipeClientStream, \\.\pipe\COMMERCIAL PARKING MANAGEMENT SYSTEMEvents)
       plus an in-memory ConcurrentQueue dispatcher.

  d) Sockets & External Program Interaction
     - Socket Listener (127.0.0.1 TCP): allows an external simulated entry/exit
       sensor or remote attendant client to connect over TCP and send
       commands/events (e.g. "ENTER KDA 123A" or "EXIT KDA 123A") to the
       system.
     - External Helper Process: spawns or checks external helper executables
       (receipt viewer, simulator script) via OS process APIs and logs their
       PID and exit status.

  e) Memory Management, I/O, File Subsystem
     - Memory: transaction buffers, working set, GC heap, allocation/release
       for receipt text and event payloads.
     - I/O: receipt/log writes timed via Stopwatch; DriveInfo enumerates
       volumes where logs live; reads/writes go through OS system calls.
     - File: transaction logs, history CSV, receipts created/read/appended/
       copied/moved/deleted via System.IO (mapping to Win32 file APIs).

4. OS CONCEPTS DEMONSTRATED BY MODULE
--------------------------------------------------------------------------------
  Module                   | OS Concept                                  | Parking Role
  -------------------------|---------------------------------------------|------------------------------------------------
  Process Management       | Process lifecycle, P/Invoke system calls    | Gate controller, spawn external helpers/viewers
  IPC Message Queues       | Named pipes, message queue, producer/consumer | Ordered gate & billing events between processes
  Shared Memory            | Memory-mapped files + named mutex           | Live bay/gate state shared across gates & monitor
  Sockets                  | TCP listener on 127.0.0.1                   | External sensor/attendant client commands
  Memory Management        | Working set, GC, allocation/release         | Receipt text & event buffers
  I/O Subsystem            | Drive I/O, system calls, timed byte counts  | Receipt printer & durable log writes
  File Subsystem           | File create/read/write/delete, metadata     | Transaction logs, history CSV, receipts

5. TECHNOLOGY
--------------------------------------------------------------------------------
  - Language: C#
  - Framework: .NET 8 (net8.0-windows)
  - UI: Windows Forms (WinExe)
  - System calls: P/Invoke to kernel32.dll and ntdll.dll
  - IPC: NamedPipeServerStream / NamedPipeClientStream
  - Shared memory: MemoryMappedFile + named Mutex (P/Invoke CreateMutex/WaitForSingleObject/ReleaseMutex)
  - Sockets: System.Net.Sockets TcpListener/TcpClient
  - Build: Visual Studio 2022 or `dotnet run`

6. WHO USES THIS
--------------------------------------------------------------------------------
  - University systems programming students learning OS concepts.
  - Instructors demonstrating process control, IPC, shared memory, sockets, and
    file I/O through a single coherent business scenario.
  - Anyone needing a working template showing how a business program talks to
    the operating system and to sibling/external programs.

==============================================================
END OF BUSINESS CASE
==============================================================
