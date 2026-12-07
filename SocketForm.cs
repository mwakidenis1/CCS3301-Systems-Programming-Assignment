using System;
using System.Drawing;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TinyOS
{
    // MODULE: SOCKETS - External Sensor / Attendant Client Interface
    // A socket is a network endpoint identified by an IP address + port.
    // Unlike named pipes (same-machine IPC), sockets let programs on the same
    // or different machines talk over TCP/IP. Here we bind a TcpListener to
    // 127.0.0.1 (loopback) so an external simulated entry/exit sensor or
    // remote attendant client can connect and send commands/events.
    //
    // BUSINESS ROLE: An external gate-simulator or attendant client connects
    // over TCP and sends commands like "ENTER KDA 123A" or "EXIT KDA 123A".
    // The COMMERCIAL PARKING MANAGEMENT SYSTEM socket listener accepts the connection, reads the command,
    // and logs the OS socket interaction (accept/recv/close).
    public class SocketForm : Form
    {
        const int Port = 54321;
        readonly IPAddress ListenAddr = IPAddress.Loopback; // 127.0.0.1
        readonly TextBox log = Ui.LogBox();
        readonly Label status = new Label { Text = "Socket listener: stopped", AutoSize = true, Margin = new Padding(8, 12, 4, 4) };
        readonly TextBox cmdBox = new TextBox { Width = 300, Text = "ENTER KDA 123A", Margin = new Padding(4, 9, 4, 4) };
        CancellationTokenSource cts;
        TcpListener listener;

        public SocketForm()
        {
            Text = "COMMERCIAL PARKING MANAGEMENT SYSTEM - Sockets (External Sensor / Attendant)";
            Size = new Size(740, 460);
            log.Dock = DockStyle.Fill;

            var bar1 = Ui.Bar(Ui.Btn("Start Listener", (s, e) => StartListener()),
                              Ui.Btn("Stop Listener", (s, e) => StopListener()), status);
            var bar2 = Ui.Bar(new Label { Text = "Send test command:", AutoSize = true, Margin = new Padding(4, 12, 0, 4) }, cmdBox,
                Ui.Btn("Connect & Send", async (s, e) => await SendTestCommand()), status);
            Controls.Add(log);
            Controls.Add(bar2);
            Controls.Add(bar1);
            FormClosing += (s, e) => StopListener();
        }

        void StartListener()
        {
            if (cts != null) { Ui.Log(log, "Listener already running."); return; }
            cts = new CancellationTokenSource();
            var token = cts.Token;
            try
            {
                listener = new TcpListener(ListenAddr, Port);
                listener.Start();
                status.Text = $"Socket listener: 127.0.0.1:{Port}";
                Ui.Log(log, "Socket listener started on 127.0.0.1:" + Port);

                // Background accept loop - OS socket accept() blocks until a client connects.
                Task.Run(async () =>
                {
                    while (!token.IsCancellationRequested)
                    {
                        try
                        {
                            TcpClient client = await listener.AcceptTcpClientAsync();
                            Ui.Log(log, "ACCEPT: client connected from " + client.Client.RemoteEndPoint);
                            _ = HandleClient(client, token);
                        }
                        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.OperationAborted) { break; }
                        catch (OperationCanceledException) { break; }
                        catch (Exception ex) { Ui.Log(log, "Accept error: " + ex.Message); await Task.Delay(500); }
                    }
                });
            }
            catch (Exception ex) { Ui.Log(log, "Listener start failed: " + ex.Message); StopListener(); }
        }

        async Task HandleClient(TcpClient client, CancellationToken token)
        {
            try
            {
                using (client)
                using (var stream = client.GetStream())
                {
                    var buf = new byte[1024];
                    while (!token.IsCancellationRequested && client.Connected)
                    {
                        int read = await stream.ReadAsync(buf, 0, buf.Length, token);
                        if (read == 0) break; // client disconnected
                        string cmd = Encoding.UTF8.GetString(buf, 0, read).Trim();
                        Ui.Log(log, "RECV(socket): " + cmd);
                        // Echo a simple acknowledgement back over the socket.
                        string ack = "ACK " + cmd + "\n";
                        var ackBytes = Encoding.UTF8.GetBytes(ack);
                        await stream.WriteAsync(ackBytes, 0, ackBytes.Length, token);
                        await stream.FlushAsync(token);
                    }
                }
                Ui.Log(log, "CLOSE(socket): client disconnected from " + client.Client.RemoteEndPoint);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { Ui.Log(log, "Client handler error: " + ex.Message); }
        }

        void StopListener()
        {
            if (cts == null) return;
            cts.Cancel(); cts = null;
            try { listener?.Stop(); } catch { }
            listener = null;
            if (!status.IsDisposed) status.Text = "Socket listener: stopped";
            Ui.Log(log, "Socket listener stopped.");
        }

        async Task SendTestCommand()
        {
            try
            {
                using (var client = new TcpClient())
                {
                    await client.ConnectAsync("127.0.0.1", Port);
                    using (var stream = client.GetStream())
                    {
                        var data = Encoding.UTF8.GetBytes(cmdBox.Text.Trim() + "\n");
                        await stream.WriteAsync(data, 0, data.Length);
                        await stream.FlushAsync();
                        var buf = new byte[1024];
                        int read = await stream.ReadAsync(buf, 0, buf.Length);
                        Ui.Log(log, "SENT(socket): " + cmdBox.Text + " -> " + Encoding.UTF8.GetString(buf, 0, read).Trim());
                    }
                }
            }
            catch (SocketException) { Ui.Log(log, "No socket listener running. Click 'Start Listener' first."); }
            catch (Exception ex) { Ui.Log(log, "Socket send failed: " + ex.Message); }
        }
    }
}

