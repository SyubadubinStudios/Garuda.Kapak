using Blitz.Net.Networking;
using GarudaKapak.Core.Data;

namespace GarudaKapak.Core.Networking;

public sealed record CoopPeerInfo(int Slot, string PlayerName, HeroId Hero, bool IsReady, bool IsLocal);

/// <summary>
/// 4-Player Co-op LAN / UDP Session powered by Blitz.Net.Networking (NetServer / NetClient / BitWriter / BitReader).
/// Works with both real UDP sockets and LoopbackTransport for deterministic automated testing.
/// </summary>
public sealed class CoopNetworkSession : IDisposable
{
    private const ushort ProtocolId = 0x474B; // "GK" (Garuda Kapak Nusantara v1)
    private const byte MsgJoinInfo = 1;
    private const byte MsgInputState = 2;
    private const byte MsgRosterSync = 3;

    private ITransport? _transport;
    private NetServer? _server;
    private NetClient? _client;
    private readonly byte[] _sendBuffer = new byte[256];
    private readonly Dictionary<int, CoopPeerInfo> _peers = new();
    private readonly Dictionary<int, (float X, float Z, int Facing, FighterAction Action)> _remoteStates = new();
    private double _clock;

    public bool IsHost => _server != null;
    public bool IsClient => _client != null;
    public bool IsActive => _server != null || _client != null;
    public string StatusMessage { get; private set; } = "Offline · AI Squad Ready";
    public int LocalSlot { get; private set; }

    public IReadOnlyCollection<CoopPeerInfo> Peers => _peers.Values;
    public event Action? RosterChanged;

    public void StartHost(int port, string hostName, HeroId hostHero, ITransport? customTransport = null)
    {
        Stop();
        _transport = customTransport ?? new UdpTransport(port);
        var cfg = new NetConfig { ProtocolId = ProtocolId, MaxClients = 3, TimeoutSeconds = 12.0 };
        _server = new NetServer(_transport, cfg);
        LocalSlot = 0;
        _peers.Clear();
        _peers[0] = new CoopPeerInfo(0, hostName, hostHero, true, true);

        _server.ClientConnected += conn =>
        {
            int slot = FindNextFreeSlot();
            if (slot < 0) return;
            _peers[slot] = new CoopPeerInfo(slot, $"Pendekar P{slot + 1}", (HeroId)(slot % 5), true, false);
            StatusMessage = $"Host active on UDP :{port} ({_peers.Count}/4 players)";
            BroadcastRoster();
            RosterChanged?.Invoke();
        };

        _server.ClientDisconnected += (conn, _) =>
        {
            StatusMessage = $"Host active on UDP :{port} ({_peers.Count}/4 players)";
            RosterChanged?.Invoke();
        };

        _server.MessageReceived += (_, msg, _) => HandleMessage(msg);
        StatusMessage = $"Hosting 4P Co-op on UDP :{port} (1/4 players)";
        RosterChanged?.Invoke();
    }

    public void ConnectClient(string host, int port, string playerName, HeroId hero, ITransport? customTransport = null, NetAddress? customRemote = null)
    {
        Stop();
        _transport = customTransport ?? new UdpTransport(0);
        var cfg = new NetConfig { ProtocolId = ProtocolId, TimeoutSeconds = 12.0 };
        _client = new NetClient(_transport, cfg);
        LocalSlot = 1;
        _peers.Clear();
        _peers[1] = new CoopPeerInfo(1, playerName, hero, true, true);

        _client.Connected += _ =>
        {
            StatusMessage = $"Connected to {host}:{port}";
            SendJoinInfo(playerName, hero);
            RosterChanged?.Invoke();
        };
        _client.Disconnected += reason =>
        {
            StatusMessage = $"Disconnected: {reason}";
            RosterChanged?.Invoke();
        };
        _client.MessageReceived += (_, msg, _) => HandleMessage(msg);

        NetAddress target = customRemote ?? ((UdpTransport)_transport).Resolve(host, port);
        _client.Connect(target, _clock);
        StatusMessage = $"Connecting to {host}:{port}...";
        RosterChanged?.Invoke();
    }

    public void Update(double dt)
    {
        _clock += dt;
        _server?.Update(_clock);
        _client?.Update(_clock);
    }

    public void SendLocalHeroState(float x, float z, int facing, FighterAction action)
    {
        if (!IsActive) return;
        var writer = new BitWriter(_sendBuffer);
        writer.WriteBits(MsgInputState, 8);
        writer.WriteBits((uint)LocalSlot, 4);
        writer.WriteQuantized(x, -200f, 3200f, 14);
        writer.WriteQuantized(z, 140f, 360f, 10);
        writer.WriteBool(facing >= 0);
        writer.WriteBits((uint)action, 6);
        writer.Align();
        var payload = _sendBuffer.AsSpan(0, writer.BytesWritten);

        if (_server != null) _server.Broadcast(payload, NetDelivery.Unreliable);
        else _client?.Send(payload, NetDelivery.Unreliable);
    }

    public bool TryGetRemoteState(int slot, out (float X, float Z, int Facing, FighterAction Action) state)
        => _remoteStates.TryGetValue(slot, out state);

    private void SendJoinInfo(string name, HeroId hero)
    {
        if (_client == null) return;
        var writer = new BitWriter(_sendBuffer);
        writer.WriteBits(MsgJoinInfo, 8);
        writer.WriteBits((uint)hero, 4);
        writer.WriteString(name);
        writer.Align();
        _client.Send(_sendBuffer.AsSpan(0, writer.BytesWritten), NetDelivery.ReliableOrdered);
    }

    private void BroadcastRoster()
    {
        if (_server == null) return;
        var writer = new BitWriter(_sendBuffer);
        writer.WriteBits(MsgRosterSync, 8);
        writer.WriteBits((uint)_peers.Count, 4);
        foreach (var p in _peers.Values)
        {
            writer.WriteBits((uint)p.Slot, 4);
            writer.WriteBits((uint)p.Hero, 4);
            writer.WriteString(p.PlayerName);
        }
        writer.Align();
        _server.Broadcast(_sendBuffer.AsSpan(0, writer.BytesWritten), NetDelivery.ReliableOrdered);
    }

    private void HandleMessage(ReadOnlySpan<byte> data)
    {
        if (data.Length == 0) return;
        var reader = new BitReader(data);
        byte kind = (byte)reader.ReadBits(8);
        if (kind == MsgJoinInfo)
        {
            HeroId hero = (HeroId)reader.ReadBits(4);
            string name = reader.ReadString();
            if (!reader.Overflowed && _server != null)
            {
                int slot = Math.Max(1, _peers.Count - 1);
                _peers[slot] = new CoopPeerInfo(slot, string.IsNullOrWhiteSpace(name) ? $"P{slot + 1}" : name, hero, true, false);
                BroadcastRoster();
                RosterChanged?.Invoke();
            }
        }
        else if (kind == MsgRosterSync)
        {
            int count = (int)reader.ReadBits(4);
            _peers.Clear();
            for (int i = 0; i < count && !reader.Overflowed; i++)
            {
                int slot = (int)reader.ReadBits(4);
                HeroId hero = (HeroId)reader.ReadBits(4);
                string name = reader.ReadString();
                _peers[slot] = new CoopPeerInfo(slot, name, hero, true, slot == LocalSlot);
            }
            RosterChanged?.Invoke();
        }
        else if (kind == MsgInputState)
        {
            int slot = (int)reader.ReadBits(4);
            float x = reader.ReadQuantized(-200f, 3200f, 14);
            float z = reader.ReadQuantized(140f, 360f, 10);
            int facing = reader.ReadBool() ? 1 : -1;
            FighterAction action = (FighterAction)reader.ReadBits(6);
            if (!reader.Overflowed && slot != LocalSlot)
                _remoteStates[slot] = (x, z, facing, action);
        }
    }

    private int FindNextFreeSlot()
    {
        for (int s = 1; s < 4; s++)
            if (!_peers.ContainsKey(s)) return s;
        return -1;
    }

    public void Stop()
    {
        _server?.Dispose();
        _client?.Dispose();
        if (_transport is IDisposable d) d.Dispose();
        _server = null;
        _client = null;
        _transport = null;
        _remoteStates.Clear();
        _peers.Clear();
        StatusMessage = "Offline · AI Squad Ready";
    }

    public void Dispose() => Stop();
}
