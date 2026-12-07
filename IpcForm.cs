using System;
using System.Drawing;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TinyOS
{
    // MODULE 2: INTER-PROCESS COMMUNICATION (Named Pipes)
    // Processes have isolated memory, so they need OS-provided channels to talk.
    // A Named Pipe is a kernel object (\\.\pipe\TinyOSPipe) that one process listens on (server)
    // and another connects to (client). Here both ends run in this app on different threads,
    // but a second copy of TINY OS could act as the client just the same.
    public class IpcForm : Form
    {
        const string PipeName = "TinyOSPipe";
        readonly TextBox log = Ui.LogBox();
        readonly TextBox msgBox = new TextBox { Width = 300, Text = "Hello from the client!", Margin = new Padding(4, 9, 4, 4) };
        readonly Label status = new Label { Text = "Server: stopped", AutoSize = true, Margin = new Padding(8, 12, 4, 4) };
        CancellationTokenSource cts;

        public IpcForm()
        {
            Text = "TINY OS - Inter-Process Communication";
            Size = new Size(680, 420);
            log.Dock = DockStyle.Fill;

            var bar1 = Ui.Bar(Ui.Btn("Start Receiver", (s, e) => StartServer()),
                              Ui.Btn("Stop Receiver", (s, e) => StopServer()), status);
            var bar2 = Ui.Bar(msgBox, Ui.Btn("Send Message", async (s, e) => await Send()));
            Controls.Add(log);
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
                                Ui.Log(log, "RECEIVED: " + msg);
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
                Ui.Log(log, "SENT: " + msgBox.Text);
            }
            catch (TimeoutException) { Ui.Log(log, "No receiver listening. Click 'Start Receiver' first."); }
            catch (Exception ex) { Ui.Log(log, "Send failed: " + ex.Message); }
        }
    }
}
