using Brutal.Numerics;
using Brutal.RakNetApi;
using Engine;
using System.Runtime.InteropServices;
using System.Text;

public class NetworkTest
{
    public struct PlayerState { public float2 Position; }
    private PlayerState _playerState;
    private Net _net = new();

    public void Init(ushort port)
    {

        _net.Register<PlayerState>(PacketReliability.UnreliableSequenced);

        _net.OnPlayerJoined += SpawnPlayer;
        _net.OnPlayerLeft += DespawnPlayer;
        _net.Connected += () => Log.Client.Info("Connected to server");
        _net.Disconnected += () => Log.Client.Info("Lost connection to server");
        _net.ConnectionFailed += () => Log.Client.Info("Could not connect");

        _net.Handle<PlayerState>((from, msg) => Log.Client.Info($"{from.Value} moves {msg.Position}"));

        _net.StartHost(port);
    }

    public void Update(float2 playerPos)
    {
        _net.Poll();
        if (_net.IsClient)
        {
            if (playerPos != _playerState.Position)
            {
                _playerState.Position = playerPos;
                _net.SendToServer(_playerState);
            }
        }
    }

    private void SpawnPlayer(ConnectionId id)
    {
        Log.Client.Info($"Player {id.Value} joined");
    }

    private void DespawnPlayer(ConnectionId id)
    {
        Log.Client.Info($"Player {id.Value} left");
    }
}

public readonly record struct ConnectionId(ulong Value);

public unsafe class Net : IDisposable
{
    const byte USER_BASE = (byte)DefaultMessageIDTypes.UserPacketEnum;
    const PacketPriority PRIORITY = PacketPriority.HighPriority;

    public event Action<ConnectionId>? OnPlayerJoined;
    public event Action<ConnectionId>? OnPlayerLeft;
    public event Action? Connected; // client only: we got accepted
    public event Action? Disconnected; // client only: connection lost or closed
    public event Action? ConnectionFailed; // client only: server unreachable or full

    private RakPeerInstance _server;
    private RakPeerInstance _client;
    public bool IsServer => !_server.IsNull();
    public bool IsClient => !_client.IsNull();
    public bool IsHost => IsServer && IsClient;

    private delegate void RawHandler(ConnectionId from, ReadOnlySpan<byte> payload);

    private class MessageInfo
    {
        public byte Id;
        public int Size;
        public PacketReliability Reliability;
        public byte Channel;
        public RawHandler? Handler;
    }

    private readonly Dictionary<Type, MessageInfo> _byType = [];
    private readonly List<MessageInfo> _byId = []; // index = Id - USER_BASE

    // server side: who is connected, id and address to send to
    private readonly Dictionary<ulong, SystemAddress> _players = [];

    // client side: the server we are connected to
    private SystemAddress _serverAddress;
    private ConnectionId _serverId;
    private bool _clientConnected;

    public void Register<T>(PacketReliability reliability, byte channel = 0) where T : unmanaged
    {
        if (_byType.ContainsKey(typeof(T)))
            throw new InvalidCastException($"{typeof(T).Name} is already registered");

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

        Log.Client.Debug($"Registed {typeof(T)}");
    }

    private MessageInfo GetInfo<T>()
    {
        if (!_byType.TryGetValue(typeof(T), out var info))
            throw new InvalidOperationException($"{typeof(T).Name} is not registered");
        return info;
    }

    public void Handle<T>(Action<ConnectionId, T> handler) where T : unmanaged
    {
        var info = GetInfo<T>();
        if (info.Handler != null)
            throw new InvalidOperationException($"{typeof(T).Name} already has a handler");
        info.Handler = (from, payload) => handler(from, MemoryMarshal.Read<T>(payload));
    }

    public void StartServer(ushort port, ushort maxPlayers = 3)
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

        Log.Client.Info("Server started");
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

        var attempt = _client.Connect(Encoding.UTF8.GetBytes(host), port, default, null);
        if (attempt != ConnectionAttemptResult.ConnectionAttemptStarted)
        {
            _client.Dispose();
            throw new InvalidOperationException($"Could not connect to {host}:{port}: {attempt}");
        }

        Log.Client.Info($"Client started & connected to {host}:{port}");
    }

    public void StartHost(ushort port, ushort maxPlayers = 3)
    {
        StartServer(port, maxPlayers);
        StartClient("127.0.0.1", port); // connect to server over loopback
    }

    public void Dispose()
    {
        const uint BLOCK_DURATION = 300;
        if (IsClient)
        {
            _client.Shutdown(BLOCK_DURATION);
            _client.Dispose();
        }
        if (IsServer)
        {
            _server.Shutdown(BLOCK_DURATION);
            _server.Dispose();
        }
        _players.Clear();
        _clientConnected = false;
    }

    private void Send<T>(RakPeerInstance peer, T message, AddressOrGUID target, bool broadcast) where T : unmanaged
    {
        var info = GetInfo<T>();

        Span<byte> buffer = stackalloc byte[1 + sizeof(T)];
        buffer[0] = info.Id;
        MemoryMarshal.Write(buffer[1..], in message);

        Log.Client.Trace($"Sending from {peer} to {target}: {message}");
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
        if (!_players.TryGetValue(player.Value, out var address))
            throw new ArgumentException($"Player {player.Value} is not connected");

        Send(_server, message, new AddressOrGUID(address), false);
    }

    public void SendToAll<T>(T message) where T : unmanaged
    {
        if (!IsServer)
            throw new InvalidOperationException("Not a server");

        Send(_server, message, new AddressOrGUID(SystemAddress.UNASSIGNED_SYSTEM_ADDRESS), true);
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
                    Dispatch(p, from);
                    continue;
                }

                switch ((DefaultMessageIDTypes)id)
                {
                    case DefaultMessageIDTypes.NewIncomingConnection:
                        _players[from.Value] = p->SystemAddress;
                        OnPlayerJoined?.Invoke(from);
                        break;

                    case DefaultMessageIDTypes.DisconnectionNotification:
                    case DefaultMessageIDTypes.ConnectionLost:
                        if (_players.Remove(from.Value))
                            OnPlayerLeft?.Invoke(from);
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
                    Dispatch(p, _serverId);
                    continue;
                }

                switch ((DefaultMessageIDTypes)id)
                {
                    case DefaultMessageIDTypes.ConnectionRequestAccepted:
                        _serverAddress = p->SystemAddress;
                        _serverId = new ConnectionId(p->Guid.G);
                        _clientConnected = true;
                        Connected?.Invoke();
                        break;

                    case DefaultMessageIDTypes.DisconnectionNotification:
                    case DefaultMessageIDTypes.ConnectionLost:
                        _clientConnected = false;
                        Disconnected?.Invoke();
                        break;

                    case DefaultMessageIDTypes.ConnectionAttemptFailed:
                    case DefaultMessageIDTypes.NoFreeIncomingConnections:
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

    private void Dispatch(Packet* p, ConnectionId from)
    {
        var index = p->Data[0] - USER_BASE;
        if (index >= _byId.Count)
        {
            Log.Client.Error($"Dropped packet with unknown id {p->Data[0]} from {from.Value}");
            return;
        }

        var info = _byId[index];
        var payload = new ReadOnlySpan<byte>(p->Data + 1, (int)p->Length - 1);


        if (payload.Length != info.Size)
        {
            Log.Client.Error($"Dropped packet id {info.Id} from {from.Value}, expected {info.Size} bytes but got {payload.Length}");
            return;
        }

        if (info.Handler == null)
        {
            Log.Client.Error($"Dropped packet id {info.Id} from {from.Value}, no handler on this side");
            return;
        }

        info.Handler(from, payload);
    }
}
