# LAN discovery a platformní poznámky (přesunuto z CLAUDE.md)

Sekce LAN Discovery / Platform Notes z CLAUDE.md.

## LAN Discovery / Platform Notes

- Flow: every instance listens for UDP broadcasts on port 47777 (5 s desktop / 10 s
  mobile, + per-instance 0–2 s jitter) → on timeout it becomes host, broadcasts once
  per second, game runs on UDP 7777. First device to give up searching hosts;
  everyone else joins.
- Split-brain guard: a host with an empty lobby keeps listening (host-watch mode);
  when it hears a competing host's broadcast, the one with the larger `instanceId`
  shuts down and joins the other (deterministic tie-break, mirrors the NativeP2P
  path).
- Broadcast goes to the subnet-directed address computed from the interface netmask
  (works on non-/24 nets like iPhone hotspot) plus 255.255.255.255 as fallback.
- Own broadcasts are filtered by a per-process `instanceId` (not by IP), so
  ParrelSync clones on one machine can discover each other.
- **iOS:** `iOSLocalNetworkPostProcess` auto-adds `NSLocalNetworkUsageDescription`
  at build time. UDP broadcast on iOS 14+ additionally needs the Apple-granted
  `com.apple.developer.networking.multicast` entitlement — flip
  `AddMulticastEntitlement` in that file to true once Apple grants it
  (request: https://developer.apple.com/contact/request/networking-multicast).
  Without it, iOS devices may not pair over broadcast even after the user accepts
  the local-network prompt.
- **Android:** `NetworkDiscovery` acquires a `WifiManager.MulticastLock` while
  listening (many devices drop inbound broadcasts without it) and releases it after.
- **Android transport** (`ConnectionManager.DetermineMode`): Wi-Fi or own hotspot → LAN; carrier
  data or no network at all (airplane mode, no signal) → Nearby. The choice is made when PARTY starts.
