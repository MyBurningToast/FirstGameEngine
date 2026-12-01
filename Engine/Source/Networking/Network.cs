using Brutal.RakNetApi;
using System.Runtime.InteropServices;
using System.Text;

namespace ToastEngine;

public readonly record struct ConnectionId(ulong Value);

public unsafe class Network : IDisposable
{
    const byte USER_BASE = (byte)DefaultMessageIDTypes.UserPacketEnum;
    const PacketPriority PRIORITY = PacketPriority.HighPriority;
    const uint SHUTDOWN_BLOCK_MS = 300;

    public event Action<ConnectionId>? PeerConnected; // server only: a client connected
    public event Action<ConnectionId>? PeerDisconnected; // server only: someone left or timed out
    public event Action? Connected; // client only: the server accepted this client
    public event Action? Disconnected; // client only: connection lost or closed
    public event Action? ConnectionFailed; // client only: server unreachable or full

    private RakPeerInstance _server;
    private RakPeerInstance _client;
    public bool IsServer => !_server.IsNull();
    public bool IsClient => !_client.IsNull();
    public bool IsHost => IsServer && IsClient;
    public bool IsConnected => _clientConnected; // client only: accepted by the server and still connected

    private delegate void ServerHandler(ConnectionId from, ReadOnlySpan<byte> payload);
    private delegate void ClientHandler(ReadOnlySpan<byte> payload);

    private class MessageInfo
    {
        public byte Id;
        public int Size;
        public PacketReliability Reliability;
        public byte Channel;
        public ServerHandler? OnServer; // runs on the server when a client sends this
        public ClientHandler? OnClient; // runs on a client when the server sends this
    }

    private readonly Dictionary<Type, MessageInfo> _byType = [];
    private readonly List<MessageInfo> _byId = []; // index = Id - USER_BASE

    // server side: who is connected, id -> address to send to
    private readonly Dictionary<ulong, SystemAddress> _peers = [];

    // client side: the server this client is connected to
    private SystemAddress _serverAddress;
    private ConnectionId _serverId;
    private bool _clientConnected;

    // ids are set in call order, so every peer has to register the same messages in the same order
    public void Register<T>(PacketReliability reliability, byte channel = 0) where T : unmanaged
    {
        if (_byType.ContainsKey(typeof(T)))
            throw new InvalidOperationException($"{typeof(T).Name} is already registered");

        var id = USER_BASE + _byId.Count;
        if (id > byte.MaxValue)
            throw new InvalidOperationException($"Too many message types, max is {byte.MaxValue - USER_BASE + 1}");

        var info = new MessageInfo
        {
            Id = (byte)id,
            Size = sizeof(T),
            Reliability = reliability,
            Channel = channel,
        };

        _byType.Add(typeof(T), info);
        _byId.Add(info);

        Log.Core.Debug($"Registered message {typeof(T).Name} (id {info.Id})");
    }

    private MessageInfo GetInfo<T>()
    {
        if (!_byType.TryGetValue(typeof(T), out var info))
            throw new InvalidOperationException($"{typeof(T).Name} is not registered");
        return info;
    }

    /// <summary>Runs on the server when a client sends a <typeparamref name="T"/></summary>
    public void OnServerReceive<T>(Action<ConnectionId, T> handler) where T : unmanaged
    {
        var info = GetInfo<T>();
        if (info.OnServer != null)
            throw new InvalidOperationException($"{typeof(T).Name} already has a server handler");
        info.OnServer = (from, payload) => handler(from, MemoryMarshal.Read<T>(payload));
    }

    /// <summary>Runs on a client when the server sends a <typeparamref name="T"/></summary>
    public void OnClientReceive<T>(Action<T> handler) where T : unmanaged
    {
        var info = GetInfo<T>();
        if (info.OnClient != null)
            throw new InvalidOperationException($"{typeof(T).Name} already has a client handler");
        info.OnClient = payload => handler(MemoryMarshal.Read<T>(payload));
    }

    public void StartServer(ushort port, ushort maxPlayers = 4)
    {
        if (IsServer)
            throw new InvalidOperationException("Server already started");

        _server = RakNetLibrary.CreateInstance();
        var socket = new SocketDescriptor(port);
        var result = _server.Startup(maxPlayers, new Span<SocketDescriptor>(ref socket));
        if (result != StartupResult.RaknetStarted)
        {
            _server.Dispose();
            throw new InvalidOperationException($"Server failed to start on port {port}: {result}");
        }
        _server.SetMaximumIncomingConnections(maxPlayers);

        Log.Core.Info($"Server listening on port {port} (max {maxPlayers} connections)");
    }

    public void StartClient(string host, ushort port)
    {
        if (IsClient)
            throw new InvalidOperationException("Client already started");

        _client = RakNetLibrary.CreateInstance();
        var socket = new SocketDescriptor(0); // any free port
        var result = _client.Startup(1, new Span<SocketDescriptor>(ref socket));
        if (result != StartupResult.RaknetStarted)
        {
            _client.Dispose();
            throw new InvalidOperationException($"Client failed to start: {result}");
        }

        var attempt = _client.Connect(Encoding.UTF8.GetBytes(host + '\0'), port, default, null);
        if (attempt != ConnectionAttemptResult.ConnectionAttemptStarted)
        {
            _client.Dispose();
            throw new InvalidOperationException($"Could not connect to {host}:{port}: {attempt}");
        }

        Log.Core.Info($"Connecting to {host}:{port}...");
    }

    public void StartHost(ushort port, ushort maxPlayers = 4)
    {
        StartServer(port, maxPlayers);
        StartClient("127.0.0.1", port); // connect to server over loopback
    }

    public void Dispose()
    {
        if (IsClient || IsServer) Log.Core.Info("Shutting down network");

        if (IsClient)
        {
            _client.Shutdown(SHUTDOWN_BLOCK_MS);
            _client.Dispose();
        }
        if (IsServer)
        {
            _server.Shutdown(SHUTDOWN_BLOCK_MS);
            _server.Dispose();
        }
        _peers.Clear();
        _clientConnected = false;
    }

    private void Send<T>(RakPeerInstance peer, T message, AddressOrGUID target, bool broadcast) where T : unmanaged
    {
        var info = GetInfo<T>();

        Span<byte> buffer = stackalloc byte[1 + sizeof(T)];
        buffer[0] = info.Id;
        MemoryMarshal.Write(buffer[1..], in message);

        peer.Send(buffer, PRIORITY, info.Reliability, info.Channel, target, broadcast);
    }

    public void SendToServer<T>(T message) where T : unmanaged
    {
        if (!IsClient) throw new InvalidOperationException("not a client");
        if (!_clientConnected) throw new InvalidOperationException("not connected to the server yet");

        Send(_client, message, new AddressOrGUID(_serverAddress), false);
    }

    public void SendTo<T>(ConnectionId player, T message) where T : unmanaged
    {
        if (!IsServer)
            throw new InvalidOperationException("Not a server");
        if (!_peers.TryGetValue(player.Value, out var address))
            throw new ArgumentException($"Player {player.Value} is not connected");

        Send(_server, message, new AddressOrGUID(address), false);
    }

    public void SendToAll<T>(T message) where T : unmanaged
    {
        if (!IsServer)
            throw new InvalidOperationException("Not a server");

        Send(_server, message, new AddressOrGUID(SystemAddress.UNASSIGNED_SYSTEM_ADDRESS), true);
    }

    public void SendToAllExcept<T>(ConnectionId except, T message) where T : unmanaged
    {
        if (!IsServer)
            throw new InvalidOperationException("Not a server");
        if (!_peers.TryGetValue(except.Value, out var address))
            throw new ArgumentException($"Peer {except.Value} is not connected");

        // with broadcast on, the target is who NOT to send to
        Send(_server, message, new AddressOrGUID(address), true);
    }

    public void Poll()
    {
        if (IsServer) PollServer();
        if (IsClient) PollClient();
    }

    private void PollServer()
    {
        for (var p = _server.Receive(); p != null; p = _server.Receive())
        {
            try
            {
                var from = new ConnectionId(p->Guid.G);
                var id = p->Data[0];

                if (id >= USER_BASE)
                {
                    Dispatch(p, from, onServer: true);
                    continue;
                }

                switch ((DefaultMessageIDTypes)id)
                {
                    case DefaultMessageIDTypes.NewIncomingConnection:
                        _peers[from.Value] = p->SystemAddress;
                        Log.Core.Info($"Peer {from.Value} connected");
                        PeerConnected?.Invoke(from);
                        break;

                    case DefaultMessageIDTypes.DisconnectionNotification:
                    case DefaultMessageIDTypes.ConnectionLost:
                        if (_peers.Remove(from.Value))
                        {
                            Log.Core.Info($"Peer {from.Value} disconnected");
                            PeerDisconnected?.Invoke(from);
                        }
                        break;
                }
            }
            finally
            {
                _server.DeallocatePacket(p);
            }
        }
    }

    private void PollClient()
    {
        for (var p = _client.Receive(); p != null; p = _client.Receive())
        {
            try
            {
                var id = p->Data[0];

                if (id >= USER_BASE)
                {
                    Dispatch(p, _serverId, onServer: false);
                    continue;
                }

                switch ((DefaultMessageIDTypes)id)
                {
                    case DefaultMessageIDTypes.ConnectionRequestAccepted:
                        _serverAddress = p->SystemAddress;
                        _serverId = new ConnectionId(p->Guid.G);
                        _clientConnected = true;
                        Log.Core.Info("Connected to server");
                        Connected?.Invoke();
                        break;

                    case DefaultMessageIDTypes.DisconnectionNotification:
                    case DefaultMessageIDTypes.ConnectionLost:
                        _clientConnected = false;
                        Log.Core.Warn("Disconnected from server");
                        Disconnected?.Invoke();
                        break;

                    case DefaultMessageIDTypes.ConnectionAttemptFailed:
                    case DefaultMessageIDTypes.NoFreeIncomingConnections:
                        Log.Core.Warn("Could not connect, server unreachable or full");
                        ConnectionFailed?.Invoke();
                        break;
                }
            }
            finally
            {
                _client.DeallocatePacket(p);
            }
        }
    }

    private void Dispatch(Packet* p, ConnectionId from, bool onServer)
    {
        var index = p->Data[0] - USER_BASE;
        if (index >= _byId.Count)
        {
            Log.Core.Warn($"Dropped packet with unknown id {p->Data[0]} from {from.Value}");
            return;
        }

        var info = _byId[index];
        var payload = new ReadOnlySpan<byte>(p->Data + 1, (int)p->Length - 1);

        if (payload.Length != info.Size)
        {
            Log.Core.Warn($"Dropped packet id {info.Id} from {from.Value}, expected {info.Size} bytes but got {payload.Length}");
            return;
        }

        if (onServer)
        {
            if (info.OnServer == null)
            {
                Log.Core.Warn($"Dropped packet id {info.Id} from {from.Value}, no server handler");
                return;
            }
            info.OnServer(from, payload);
        }
        else
        {
            if (info.OnClient == null)
            {
                Log.Core.Warn($"Dropped packet id {info.Id} from server, no client handler");
                return;
            }
            info.OnClient(payload);
        }
    }
}
