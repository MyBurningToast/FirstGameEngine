using Brutal.Numerics;
using Brutal.RakNetApi;
using Engine;

public struct PlayerState { public float2 Position; } // client -> server
public struct RemotePlayerState { public ulong Id; public float2 Position; } // server -> clients
public struct RemotePlayerLeft { public ulong Id; } // server -> clients

public class RemotePlayers
{
    public class Remote
    {
        public float2 Target; // last position received
        public float2 Shown; // smoothed towards target
    }

    private const float SEND_RATE = 20f; // updates per second
    private const float SMOOTHING = 15f;

    private readonly Network _network;
    private readonly Dictionary<ulong, Remote> _remotes = [];
    private readonly HashSet<ulong> _gone = []; // ids never get reused, so late packets from someone who left can be ignored
    private float _sendTimer;

    public Dictionary<ulong, Remote>.ValueCollection All => _remotes.Values;
    public int Count => _remotes.Count;

    public RemotePlayers(Network net)
    {
        _network = net;

        // every peer has to register in this exact order
        _network.Register<PlayerState>(PacketReliability.UnreliableSequenced);
        _network.Register<RemotePlayerState>(PacketReliability.UnreliableSequenced);
        _network.Register<RemotePlayerLeft>(PacketReliability.ReliableOrdered, channel: 1);

        // server side
        _network.OnServerReceive<PlayerState>(OnServerPlayerState);
        _network.PeerDisconnected += OnPeerDisconnected;

        // client side
        _network.OnClientReceive<RemotePlayerState>(OnRemoteState);
        _network.OnClientReceive<RemotePlayerLeft>(OnRemoteLeft);
        _network.Disconnected += () =>
        {
            _remotes.Clear();
            _gone.Clear();
        };
    }

    public void OnUpdate(Timestep ts, float2 localPosition)
    {
        // smooth, updates only arrive SEND_RATE times a second
        var t = 1f - MathF.Exp(-SMOOTHING * ts);
        foreach (var remote in _remotes.Values)
            remote.Shown += (remote.Target - remote.Shown) * t;

        // sent at a fixed rate even when standing still, so a lost packet never leaves someone stuck in the wrong spot
        if (!_network.IsConnected) return;

        _sendTimer += ts;
        if (_sendTimer < 1f / SEND_RATE) return;
        _sendTimer = 0f;

        _network.SendToServer(new PlayerState { Position = localPosition });
    }

    private void OnServerPlayerState(ConnectionId from, PlayerState msg)
    {
        // stamp who it came from, the sender already knows its own position so it gets nothing back
        _network.SendToAllExcept(from, new RemotePlayerState { Id = from.Value, Position = msg.Position });
    }

    private void OnPeerDisconnected(ConnectionId id)
    {
        _network.SendToAll(new RemotePlayerLeft { Id = id.Value });
    }

    private void OnRemoteState(RemotePlayerState msg)
    {
        if (_gone.Contains(msg.Id)) return;

        if (!_remotes.TryGetValue(msg.Id, out var remote))
        {
            remote = new Remote { Shown = msg.Position };
            _remotes.Add(msg.Id, remote);
            Log.Client.Info($"Player {msg.Id} appeared");
        }
        remote.Target = msg.Position;
    }

    private void OnRemoteLeft(RemotePlayerLeft msg)
    {
        _gone.Add(msg.Id);
        if (_remotes.Remove(msg.Id))
            Log.Client.Info($"Player {msg.Id} left");
    }
}

