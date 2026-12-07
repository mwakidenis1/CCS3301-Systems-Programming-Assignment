using System;
using System.Collections.Concurrent;
using System.Drawing;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TinyOS
{
    // MODULE: IPC - Message Queues for Gate & Billing Events
    // Processes have isolated memory, so they need OS-provided channels to talk.
    // A Named Pipe is a kernel object (\\.\pipe\COMMERCIAL PARKING MANAGEMENT SYSTEMEvents) that one
    // process listens on (server) and another connects to (client). It acts as
    // a message queue: the gate controller writes an event; the billing worker
    // reads it. An in-memory ConcurrentQueue models the OS dispatcher holding
    // messages until a worker consumes them (producer/consumer).
    //
    // BUSINESS ROLE: Gate controller enqueues VEHICLE_ENTERED / VEHICLE_EXITED
    // / FEE_CALCULATED / BARRIER_FAULT events; billing worker dequeues FIFO to
    // compute fees and write receipts. Order is preserved even if billing
    // pauses briefly.
    public class IpcForm : Form
    {
        const string PipeName = "COMMERCIAL PARKING MANAGEMENT SYSTEMEvents";
        readonly TextBox log = Ui.LogBox();
        readonly TextBox msgBox = new TextBox { Width = 340, Text = "VEHICLE_ENTERED|KDA 123A|Zone A|2026-12-07T08:00:00", Margin = new Padding(4, 9, 4, 4) };
        readonly Label status = new Label { Text = "Receiver: stopped", AutoSize = true, Margin = new Padding(8, 12, 4, 4) };
        CancellationTokenSource cts;

        // In-memory message queue models an OS dispatcher holding messages until
        // a worker process consumes them (producer/consumer pattern).
        readonly ConcurrentQueue<string> queue = new ConcurrentQueue<string>();
        readonly TextBox queueBox = new TextBox { Width = 340, Multiline = true, Height = 110, ReadOnly = true, Margin = new Padding(4, 9, 4, 4) };

        public IpcForm()
        {
            Text = "COMMERCIAL PARKING MANAGEMENT SYSTEM - IPC: Gate & Billing Message Queue";
            Size = new Size(780, 560);
            log.Dock = DockStyle.Fill;

            var bar1 = Ui.Bar(Ui.Btn("Start Receiver", (s, e) => StartServer()),
                              Ui.Btn("Stop Receiver", (s, e) => StopServer()), status);
            var bar2 = Ui.Bar(msgBox, Ui.Btn("Enqueue Event (Named Pipe)", async (s, e) => await Send()));
            var bar3 = Ui.Bar(new Label { Text = "Local Message Queue (FIFO):", AutoSize = true, Margin = new Padding(4, 12, 0, 4) },
                              queueBox, Ui.Btn("Dequeue (Billing Worker)", (s, e) => Dequeue()));

            Controls.Add(log);
            Controls.Add(bar3);
            Controls.Add(bar2);
            Controls.Add(bar1);
            FormClosing += (s, e) => StopServer();
        }

        void StartServer()
        {
            if (cts != null) { Ui.Log(log, "Receiver already running."); return; }
            cts = new CancellationTokenSource();
            var token = cts.Token;
            status.Text = "Server: listening on \\\\.\\pipe\\" + PipeName;
            Ui.Log(log, "Receiver started.");

            // Background thread: loop accepting one client connection at a time.
            Task.Run(async () =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        using (var server = new NamedPipeServerStream(PipeName, PipeDirection.In, 1,
                                   PipeTransmissionMode.Byte, PipeOptions.Asynchronous))
                        {
                            await server.WaitForConnectionAsync(token); // blocks until a client connects
                            using (var reader = new StreamReader(server))
                            {
                                string msg = await reader.ReadToEndAsync();
                                Ui.Log(log, "RECEIVED (pipe): " + msg);
                            }
                        }
                    }
                    catch (OperationCanceledException) { break; }
                    catch (Exception ex) { Ui.Log(log, "Receiver error: " + ex.Message); await Task.Delay(500); }
                }
            });
        }

        void StopServer()
        {
            if (cts == null) return;
            cts.Cancel(); cts = null;
            if (!status.IsDisposed) status.Text = "Server: stopped";
            Ui.Log(log, "Receiver stopped.");
        }

        async Task Send()
        {
            try
            {
                using (var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out))
                {
                    await client.ConnectAsync(2000); // timeout if no receiver
                    using (var writer = new StreamWriter(client))
                    {
                        await writer.WriteAsync(msgBox.Text);
                        await writer.FlushAsync();
                    }
                }
                Ui.Log(log, "SENT (pipe): " + msgBox.Text);
            }
            catch (TimeoutException) { Ui.Log(log, "No receiver listening. Click 'Start Receiver' first."); }
            catch (Exception ex) { Ui.Log(log, "Send failed: " + ex.Message); }
        }

        void Dequeue()
        {
            if (queue.TryDequeue(out var msg))
            {
                Ui.Log(log, "DEQUEUED (FIFO): " + msg);
                RefreshQueueBox();
            }
            else
            {
                Ui.Log(log, "Queue empty. Enqueue an event first.");
            }
        }

        void RefreshQueueBox()
        {
            queueBox.Text = string.Join(Environment.NewLine, queue.ToArray());
        }

        // Static queue so the Gate Controller form can enqueue events without
        // opening this window (simulating a separate producer process).
        public static ConcurrentQueue<string> EventQueue { get; } = new ConcurrentQueue<string>();

        public static void EnqueueEvent(string ev)
        {
            EventQueue.Enqueue(ev);
        }
    }
}

