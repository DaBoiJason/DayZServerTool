using System.Net.Sockets;
using System.Text;

namespace DayZ_Server_Tool
{
    public enum RconState { Connected, ConnectionLost, Stopped }

    /// <summary>
    /// Client for the BattlEye RCon protocol v2 (UDP).
    /// Keeps the login alive and logs in again if the server stops answering,
    /// for example while it restarts.
    /// Events are raised on background threads.
    /// </summary>
    public sealed class BattlEyeRconClient : IDisposable
    {
        private const byte LoginPacket = 0x00;
        private const byte CommandPacket = 0x01;
        private const byte MessagePacket = 0x02;

        // The server drops a client after 45 seconds without a command packet
        private static readonly TimeSpan KeepAliveInterval = TimeSpan.FromSeconds(20);
        private static readonly TimeSpan ReplyTimeout = TimeSpan.FromSeconds(2);
        private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(5);
        private const int Attempts = 5;

        private readonly string _host;
        private readonly int _port;
        private readonly string _password;
        private readonly CancellationTokenSource _stop = new();
        private readonly SemaphoreSlim _commandLock = new(1, 1); // one command in flight at a time
        private volatile Session? _session;

        public event Action<string>? MessageReceived;
        public event Action<RconState, string>? StateChanged;

        public bool IsConnected => _session != null;

        public BattlEyeRconClient(string host, int port, string password)
        {
            _host = host;
            _port = port;
            _password = password;
        }

        /// <summary>Logs in once. Throws if that fails. Afterwards the connection is maintained until Dispose.</summary>
        public async Task ConnectAsync()
        {
            Session session = await LoginAsync();
            _session = session;
            StateChanged?.Invoke(RconState.Connected, "Connected");
            _ = Task.Run(() => MaintainAsync(session));
        }

        /// <summary>Sends a command and returns the server's reply (empty for many commands).</summary>
        public async Task<string> SendCommandAsync(string command)
        {
            await _commandLock.WaitAsync(_stop.Token);
            try
            {
                Session session = _session ?? throw new InvalidOperationException("Not connected to RCon.");
                return await session.SendCommandAsync(command, _stop.Token);
            }
            finally
            {
                _commandLock.Release();
            }
        }

        public void Dispose()
        {
            if (_stop.IsCancellationRequested) return;
            _stop.Cancel();
            _session?.Dispose();
            _session = null;
        }

        private async Task MaintainAsync(Session session)
        {
            try
            {
                while (true)
                {
                    await Task.Delay(TimeSpan.FromSeconds(1), _stop.Token);
                    if (DateTime.UtcNow - session.LastCommandSent < KeepAliveInterval) continue;

                    try
                    {
                        await SendCommandAsync(""); // empty command = keep-alive
                    }
                    catch (Exception ex) when (ex is TimeoutException or SocketException)
                    {
                        session = await ReconnectAsync(session);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Dispose was called
            }
            catch (Exception ex) when (!_stop.IsCancellationRequested)
            {
                Dispose();
                StateChanged?.Invoke(RconState.Stopped, ex.Message);
            }
        }

        private async Task<Session> ReconnectAsync(Session old)
        {
            _session = null;
            old.Dispose();
            StateChanged?.Invoke(RconState.ConnectionLost, "Server stopped answering. Reconnecting...");

            while (true)
            {
                await Task.Delay(ReconnectDelay, _stop.Token);
                try
                {
                    Session session = await LoginAsync();
                    if (_stop.IsCancellationRequested)
                    {
                        session.Dispose();
                        _stop.Token.ThrowIfCancellationRequested();
                    }
                    _session = session;
                    StateChanged?.Invoke(RconState.Connected, "Reconnected");
                    return session;
                }
                catch (Exception ex) when (ex is TimeoutException or SocketException)
                {
                    // Server is still down, try again
                }
            }
        }

        private async Task<Session> LoginAsync()
        {
            var session = new Session(this);
            try
            {
                await session.LoginAsync(_password, _stop.Token);
                return session;
            }
            catch
            {
                session.Dispose();
                throw;
            }
        }

        /// <summary>One logged-in UDP socket. Replaced as a whole on reconnect.</summary>
        private sealed class Session : IDisposable
        {
            private readonly BattlEyeRconClient _owner;
            private readonly UdpClient _udp;
            private readonly TaskCompletionSource<bool> _login = new(TaskCreationOptions.RunContinuationsAsynchronously);
            private volatile PendingCommand? _pending;
            private byte _nextSequence;
            private int _lastMessageSequence = -1;
            private volatile bool _disposed;

            public DateTime LastCommandSent { get; private set; } = DateTime.UtcNow;

            public Session(BattlEyeRconClient owner)
            {
                _owner = owner;
                _udp = new UdpClient(owner._host, owner._port);
                _ = Task.Run(ReceiveAsync);
            }

            public async Task LoginAsync(string password, CancellationToken stop)
            {
                bool accepted = await SendAndWaitAsync(Build(LoginPacket, Encoding.UTF8.GetBytes(password)), _login.Task, stop);
                if (!accepted) throw new UnauthorizedAccessException("The server rejected the RCon password.");
            }

            public async Task<string> SendCommandAsync(string command, CancellationToken stop)
            {
                var pending = new PendingCommand(_nextSequence++);
                _pending = pending;
                LastCommandSent = DateTime.UtcNow;

                byte[] text = Encoding.UTF8.GetBytes(command);
                byte[] payload = new byte[text.Length + 1];
                payload[0] = pending.Sequence;
                text.CopyTo(payload, 1);

                return await SendAndWaitAsync(Build(CommandPacket, payload), pending.Reply.Task, stop);
            }

            // UDP can lose packets, so resend until the server answers
            private async Task<T> SendAndWaitAsync<T>(byte[] packet, Task<T> reply, CancellationToken stop)
            {
                for (int attempt = 0; attempt < Attempts; attempt++)
                {
                    await _udp.SendAsync(packet, packet.Length);
                    try
                    {
                        return await reply.WaitAsync(ReplyTimeout, stop);
                    }
                    catch (TimeoutException) { }
                }
                throw new TimeoutException("No reply from the RCon server.");
            }

            private async Task ReceiveAsync()
            {
                while (!_disposed)
                {
                    try
                    {
                        UdpReceiveResult result = await _udp.ReceiveAsync();
                        await HandleAsync(result.Buffer);
                    }
                    catch (ObjectDisposedException)
                    {
                        return;
                    }
                    catch (SocketException)
                    {
                        // Windows reports "port unreachable" here while the server is down
                        await Task.Delay(100);
                    }
                }
            }

            private async Task HandleAsync(byte[] data)
            {
                // 'B' 'E' | CRC32 (4) | 0xFF | type | ...
                if (data.Length < 9 || data[0] != 'B' || data[1] != 'E' || data[6] != 0xFF) return;
                if (BitConverter.ToUInt32(data, 2) != Crc32(data, 6)) return;

                byte type = data[7];
                if (type == LoginPacket)
                {
                    _login.TrySetResult(data[8] == 0x01);
                }
                else if (type == CommandPacket)
                {
                    PendingCommand? pending = _pending;
                    if (pending != null && data[8] == pending.Sequence) pending.Add(data, 9);
                }
                else if (type == MessagePacket)
                {
                    byte sequence = data[8];
                    byte[] ack = Build(MessagePacket, new[] { sequence });
                    await _udp.SendAsync(ack, ack.Length);

                    // The server repeats a message if our acknowledgement got lost
                    if (sequence == _lastMessageSequence) return;
                    _lastMessageSequence = sequence;
                    _owner.MessageReceived?.Invoke(Encoding.UTF8.GetString(data, 9, data.Length - 9));
                }
            }

            public void Dispose()
            {
                _disposed = true;
                _udp.Dispose();
            }
        }

        /// <summary>Collects the reply to one command, which may arrive in several packets.</summary>
        private sealed class PendingCommand
        {
            private byte[]?[]? _parts;

            public byte Sequence { get; }
            public TaskCompletionSource<string> Reply { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

            public PendingCommand(byte sequence) => Sequence = sequence;

            public void Add(byte[] data, int start)
            {
                // Multi-packet header: 0x00 | number of packets | index of this packet
                if (data.Length >= start + 3 && data[start] == 0x00)
                {
                    int count = data[start + 1];
                    int index = data[start + 2];
                    if (index >= count) return;

                    if (_parts == null || _parts.Length != count) _parts = new byte[count][];
                    _parts[index] = data[(start + 3)..];
                    if (_parts.Any(part => part == null)) return;

                    Reply.TrySetResult(Encoding.UTF8.GetString(_parts.SelectMany(part => part!).ToArray()));
                }
                else
                {
                    Reply.TrySetResult(Encoding.UTF8.GetString(data, start, data.Length - start));
                }
            }
        }

        private static byte[] Build(byte type, byte[] payload)
        {
            byte[] packet = new byte[8 + payload.Length];
            packet[0] = (byte)'B';
            packet[1] = (byte)'E';
            packet[6] = 0xFF;
            packet[7] = type;
            payload.CopyTo(packet, 8);
            BitConverter.GetBytes(Crc32(packet, 6)).CopyTo(packet, 2);
            return packet;
        }

        private static uint Crc32(byte[] data, int start)
        {
            uint crc = 0xFFFFFFFF;
            for (int i = start; i < data.Length; i++)
            {
                crc ^= data[i];
                for (int bit = 0; bit < 8; bit++)
                    crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
            }
            return ~crc;
        }
    }
}
