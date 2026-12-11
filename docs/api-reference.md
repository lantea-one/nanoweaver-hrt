# REST API Reference & Interactive Documentation

> **Minimal API Catalog, Multi-Format Serialization (JSON, XML & YAML), OpenAPI / Swagger / ReDoc Specifications, and Automated Test Harness**

The **NanoWeaverHrt** (`nanoweaver-hrt`) platform exposes a high-throughput, low-overhead REST API built on ASP.NET Core Minimal APIs. The API supports content negotiation across three representations:

* **JSON**: Strictly formatted in **lower camelCase** (e.g., `nodeName`, `framesParsed`, `targetKd`).
* **XML**: Clean, strongly-typed XML documents with explicit root naming.
* **YAML**: Serialized in **lower snake-case with hyphens** (kebab-case, e.g., `node-name`, `frames-parsed`, `target-kd`).

---

## 1. Interactive API Explorers & Schemas

The microservice automatically serves live, interactive OpenAPI 3.0 documentation with multi-format examples for all request and response contracts:

| Interface | URL Path | Description |
| :--- | :--- | :--- |
| **Swagger UI** | `/swagger` | Interactive, browser-based API explorer allowing live execution of requests, header configuration, and multi-format example preview. Redirects to `/swagger/index.html`. |
| **ReDoc** | `/documentation` | Responsive, three-column API reference rendering full OpenAPI schemas, status codes, and multi-format payload tabs. Redirects to `/documentation/index.html`. |
| **OpenAPI Specification** | `/swagger/v1/swagger.json` | Raw OpenAPI 3.0 JSON specification document containing schemas and multi-format example ASTs. |

### Content Negotiation Mechanics

Clients can request their desired representation using either standard HTTP `Accept` headers or the `?format=` query parameter:

```bash
# 1. Request lower camelCase JSON (Default)
curl -H "Accept: application/json" http://localhost:5000/api/system/telemetry

# 2. Request XML
curl -H "Accept: application/xml" http://localhost:5000/api/system/telemetry
# Or via query parameter:
curl "http://localhost:5000/api/system/telemetry?format=xml"

# 3. Request Hyphenated YAML
curl -H "Accept: application/x-yaml" http://localhost:5000/api/system/telemetry
# Or via query parameter:
curl "http://localhost:5000/api/system/telemetry?format=yaml"
```

Inbound request bodies (`POST`, `PUT`) can similarly be submitted in `application/json`, `application/xml`, or `application/x-yaml` via the `Content-Type` header.

---

## 2. System Hardware & Telemetry Endpoints

Container health endpoints (`GET /health`, `GET /healthz`) and OpenAPI UI endpoints (`GET /swagger`, `GET /documentation`) are exposed natively by the microservice for orchestration container health probes and live interactive API exploration.

### `GET /api/system/telemetry`
Retrieves real-time CPU utilization, process memory, thread pool allocation, and Server GC generation metrics.

* **Method**: `GET`
* **Response Status**: `200 OK`
* **Response Payloads**:

<!-- tabs:start -->
#### **JSON (lower camelCase)**
```json
{
  "nodeName": "sovereign-node-01",
  "framesParsed": 128450,
  "allocatedMemoryMb": 48.25,
  "activeThreadPoolThreads": 4,
  "gen0Collections": 42,
  "gen1Collections": 3,
  "gen2Collections": 0,
  "uptime": "05:08:12.450"
}
```

#### **XML**
```xml
<SystemTelemetry>
  <nodeName>sovereign-node-01</nodeName>
  <framesParsed>128450</framesParsed>
  <allocatedMemoryMb>48.25</allocatedMemoryMb>
  <activeThreadPoolThreads>4</activeThreadPoolThreads>
  <gen0Collections>42</gen0Collections>
  <gen1Collections>3</gen1Collections>
  <gen2Collections>0</gen2Collections>
  <uptime>05:08:12.450</uptime>
</SystemTelemetry>
```

#### **YAML (lower snake-case with hyphens)**
```yaml
node-name: sovereign-node-01
frames-parsed: 128450
allocated-memory-mb: 48.25
active-thread-pool-threads: 4
gen0-collections: 42
gen1-collections: 3
gen2-collections: 0
uptime: 05:08:12.450
```
<!-- tabs:end -->

### `GET /api/system/event-bus`
Retrieves live operational metrics for the internal zero-allocation event bus and external Valkey cluster pub/sub bridge. Requires `Administrator` or `Researcher` role.

* **Method**: `GET`
* **Response Status**: `200 OK`
* **Response Payloads**:

<!-- tabs:start -->
#### **JSON (lower camelCase)**
```json
{
  "isInternalBusActive": true,
  "isValkeyConnected": true,
  "isDistributedCache": true,
  "valkeyEndpoint": "valkey-cluster:6379,password=[REDACTED]",
  "outboundEventsCount": 1420,
  "inboundEventsCount": 890,
  "activeSubscribers": {
    "TrajectoryFrameBatch": 2,
    "SimulationProgress": 4,
    "UserSessionActivity": 1,
    "AuditLogDispatched": 3,
    "SystemTelemetryUpdated": 2
  }
}
```

#### **XML**
```xml
<EventBusTelemetry>
  <isInternalBusActive>true</isInternalBusActive>
  <isValkeyConnected>true</isValkeyConnected>
  <isDistributedCache>true</isDistributedCache>
  <valkeyEndpoint>valkey-cluster:6379,password=[REDACTED]</valkeyEndpoint>
  <outboundEventsCount>1420</outboundEventsCount>
  <inboundEventsCount>890</inboundEventsCount>
  <activeSubscribers>
    <TrajectoryFrameBatch>2</TrajectoryFrameBatch>
    <SimulationProgress>4</SimulationProgress>
    <UserSessionActivity>1</UserSessionActivity>
    <AuditLogDispatched>3</AuditLogDispatched>
    <SystemTelemetryUpdated>2</SystemTelemetryUpdated>
  </activeSubscribers>
</EventBusTelemetry>
```

#### **YAML (lower snake-case with hyphens)**
```yaml
is-internal-bus-active: true
is-valkey-connected: true
is-distributed-cache: true
valkey-endpoint: valkey-cluster:6379,password=[REDACTED]
outbound-events-count: 1420
inbound-events-count: 890
active-subscribers:
  TrajectoryFrameBatch: 2
  SimulationProgress: 4
  UserSessionActivity: 1
  AuditLogDispatched: 3
  SystemTelemetryUpdated: 2
```
<!-- tabs:end -->

### `GET /api/system/health` (Aliases: `/healthz`, `/health`)
Multi-purpose operational and diagnostic health check endpoint.
* **Public & Unauthenticated (Container Healthchecks):** When no user session is present, returns a lightweight high-level overview (`SystemHealthOverview`) of node responsiveness, uptime, version, and first-launch setup status. Used by Docker and container orchestrators (`curl -f http://localhost:5000/healthz`).
* **Authenticated Sessions (Granular Subsystems):** When an authenticated session is present (via `Authorization: Bearer <token>` or `weaver_session` cookie), returns an in-depth diagnostic report (`GranularSystemHealth`) across database connectivity, applied migrations, event bus channels, Valkey pub/sub, distributed caching, memory allocations, storage mount accessibility, simulation campaign backends, and FDA/PQC audit compliance.

* **Method**: `GET`
* **Authentication**: None required (public). Optional Bearer token or `weaver_session` cookie activates granular telemetry.
* **Response Status**: `200 OK`
* **Response Payloads**:

<!-- tabs:start -->
#### **Unauthenticated JSON (SystemHealthOverview)**
```json
{
  "status": "Healthy",
  "timestampUtc": "2026-10-21T18:00:00.000Z",
  "version": "1.0.0",
  "uptime": "0d 4h 12m 30s",
  "uptimeSeconds": 15150.0,
  "setupRequired": false,
  "authenticatedSession": false,
  "description": "System operational. High-level health check. Authenticate with a valid session token for granular subsystem diagnostics."
}
```

#### **Authenticated JSON (GranularSystemHealth)**
```json
{
  "status": "Healthy",
  "timestampUtc": "2026-10-21T18:00:00.000Z",
  "version": "1.0.0",
  "uptime": "0d 4h 12m 30s",
  "uptimeSeconds": 15150.0,
  "setupRequired": false,
  "authenticatedSession": true,
  "description": "Authenticated session detected. Granular subsystem diagnostics active.",
  "user": {
    "username": "admin",
    "role": "Administrator",
    "accessGate": "ApiWeb"
  },
  "subsystems": {
    "database": {
      "status": "Healthy",
      "provider": "PostgreSQL",
      "canConnect": true,
      "appliedMigrationsCount": 2
    },
    "eventBus": {
      "status": "Healthy",
      "isInternalBusActive": true,
      "totalSubscribers": 6,
      "activeSubscribers": {
        "TrajectoryFrameBatchEvent": 2,
        "SimulationProgressEvent": 1,
        "UserSessionActivityEvent": 1,
        "AuditLogDispatchedEvent": 1,
        "SystemTelemetryUpdatedEvent": 1
      },
      "isValkeyBridgeConnected": true,
      "valkeyEndpoint": "valkey:6379,password=[REDACTED]"
    },
    "caching": {
      "status": "Healthy",
      "isDistributed": true,
      "mode": "Distributed (Valkey)"
    },
    "memory": {
      "status": "Healthy",
      "heapMemoryMb": 48.5,
      "workingSetMb": 120.0,
      "serverGc": true,
      "gen0Collections": 24,
      "gen1Collections": 2,
      "gen2Collections": 0
    },
    "storage": {
      "status": "Healthy",
      "incomingDirectory": "/workspace/data",
      "incomingWritable": true,
      "exportDirectory": "/workspace/exports",
      "exportWritable": true,
      "parquetDirectory": "/workspace/parquet",
      "parquetWritable": true
    },
    "simulations": {
      "status": "Healthy",
      "acceleratorBackend": "Intel Arc A770 (Level Zero / SYCL)",
      "totalFramesParsed": 450000,
      "availableCampaignsCount": 4
    },
    "compliance": {
      "status": "Healthy",
      "auditLedgerHealthy": true,
      "pqcProvider": "ML-KEM-768 + ML-DSA-65 (NIST FIPS 203/204)"
    }
  }
}
```

#### **Unauthenticated XML**
```xml
<Response>
  <status>Healthy</status>
  <timestampUtc>2026-10-21T18:00:00.000Z</timestampUtc>
  <version>1.0.0</version>
  <uptime>0d 4h 12m 30s</uptime>
  <uptimeSeconds>15150.0</uptimeSeconds>
  <setupRequired>false</setupRequired>
  <authenticatedSession>false</authenticatedSession>
  <description>System operational. High-level health check. Authenticate with a valid session token for granular subsystem diagnostics.</description>
</Response>
```

#### **Unauthenticated YAML**
```yaml
status: Healthy
timestamp-utc: '2026-10-21T18:00:00.000Z'
version: 1.0.0
uptime: 0d 4h 12m 30s
uptime-seconds: 15150.0
setup-required: false
authenticated-session: false
description: System operational. High-level health check. Authenticate with a valid session token for granular subsystem diagnostics.
```
<!-- tabs:end -->

---

## 3. Configuration & Sovereign Peering Endpoints

### `GET /api/configuration`
Enumerates all active system configuration items stored in the authoritative database.

* **Method**: `GET`
* **Response Status**: `200 OK`
* **Response Payload (JSON)**:
  ```json
  [
    {
      "key": "PipeReaderHighWatermark",
      "value": "4194304",
      "description": "Maximum unconsumed byte buffer size before PipeReader pauses upstream disk I/O.",
      "updatedAtUtc": "2026-10-20T16:00:00Z"
    },
    {
      "key": "SimdVectorizationMode",
      "value": "Auto",
      "description": "Runtime vector engine: Auto, AVX512, AVX2, SSE42, or ScalarFallback.",
      "updatedAtUtc": "2026-10-20T16:00:00Z"
    }
  ]
  ```

---

### `POST /api/configuration/override`
Applies an authoritative configuration override in the database, superseding stack environment variables permanently pursuant to the **Database Precedence Law**.

* **Method**: `POST`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload**:
  ```json
  {
    "key": "PipeReaderHighWatermark",
    "value": "8388608"
  }
  ```
* **Response Status**: `200 OK`

---

### `DELETE /api/configuration/override/{key}`
Removes a configuration override, reverting the parameter to default runtime configuration.

* **Method**: `DELETE`
* **Response Status**: `200 OK`

---

### `GET /api/share-keys`
Lists all active and consumed single-use cryptographic share keys.

* **Method**: `GET`
* **Response Status**: `200 OK`

---

### `POST /api/share-keys/create`
Issues a new single-use cryptographic share key with a configurable expiration window. Set `lifetimeHours` to a whole number of hours, or use a named `expirationWindow` such as `"4h"`. A supplied window takes precedence over valid hours. Supported window values are `1h`, `4h`, `24h`, `7d`, `1m` (30 days), `30d`, `1y` (365 days), `365d`, `never` (alias `infinite`), and positive whole hours expressed as a string. When both durations are omitted, the invitation lasts 24 hours. A null `expirationWindow` requires an explicit `lifetimeHours` value.

The server returns HTTP 400 and creates no invitation for unknown fields (including `lifetime`), unsupported windows, nonpositive hours, or an expiry beyond the UTC timestamp range.

* **Method**: `POST`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload**:
  ```json
  {
    "label": "Lab Beta Collab Key",
    "lifetimeHours": 1
  }
  ```
* **Response Status**: `200 OK`
* **Response excerpt**:
  ```json
  {
    "keyToken": "nanoweaver_hrt_a7f92b41d08e5c1234b6e7890abcdef1234567890abcdef1234567890abcdef1",
    "label": "Lab Beta Collab Key",
    "createdAtUtc": "2026-10-20T20:00:00Z",
    "expiresAtUtc": "2026-10-20T21:00:00Z",
    "isConsumed": false
  }
  ```

---

### `POST /api/share-keys/redeem`
Atomically consumes a single-use share key to authenticate a remote research node.

* **Method**: `POST`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload**:
  ```json
  {
    "token": "nanoweaver_hrt_a7f92b41d08e5c1234b6e7890abcdef1234567890abcdef1234567890abcdef1"
  }
  ```
* **Response Status**:
  * `200 OK`: Key redeemed successfully; federation established.
  * `409 Conflict`: Key already consumed or expired.
  * `401 Unauthorized`: Invalid key token.

---

## 4. Trajectory Streaming, Parquet & Datasets

### `GET /api/datasets`
Lists all available trajectory and simulation files staged in the shared storage mount.

* **Method**: `GET`
* **Response Status**: `200 OK`

---

### `POST /api/datasets/export`
Packages trajectories into a `.tar.gz` archive and signs its SHA-256 provenance manifest with this node's persisted Ed25519 dataset signing key (`dataset_signing_ed25519.key`).

* **Method**: `POST`
* **Request Headers**: `Content-Type: application/json` (also accepts `application/xml`, `application/x-yaml`)
* **Request Payload**:
  ```json
  {
    "datasetName": "nanotube-folding-run",
    "outputDirectory": "simulations/exports"
  }
  ```
* **Response Status**: `200 OK`
* **Response Payload**:
  ```json
  {
    "dataset": "nanotube-folding-run",
    "timestamp": "2026-10-20T20:00:00Z",
    "archive": "nanotube-folding-run.tar.gz",
    "sha256": "4b9e28f7...a812",
    "sizeBytes": 14205849,
    "includedFiles": ["dna_nanotube_sample.xyz"],
    "manifestVersion": 2,
    "signatureAlgorithm": "Ed25519",
    "signerKeyId": "1ee7bc6377fc1f2befef5a5a324d86df31df832a27f9d9bd37846d313db1a5a2",
    "signature": "qCFc7GNE8Owwm6cOY1U0q1WX4QJML7AiLDe0x3JMajF+mBtJIC6gZFP/Og4VViRWuVSfEYd4J0BgyU1idVBJBg=="
  }
  ```

---

### `GET /api/datasets/exports`
Lists the `.tar.gz` export bundles and signed provenance manifests currently present in the export directory.

* **Method**: `GET`
* **Response Status**: `200 OK` — array of `ExportFileItem`.

---

### `DELETE /api/datasets/exports/{fileName}`
Deletes a single export bundle. The supplied name is reduced to its bare filename before use, so path-traversal sequences cannot escape the export directory.

* **Method**: `DELETE`
* **Response Status**: `200 OK`
* **Errors**: `404 Not Found` when no such bundle exists.

---

### `GET /api/trajectories/download/{fileName}`
Streams a raw trajectory file (`.xyz`, `.dcd` or `.dump`) from the incoming trajectory directory. As above, the name is reduced to its bare filename to prevent traversal.

* **Method**: `GET`
* **Response Status**: `200 OK` — the raw file stream.
* **Errors**: `404 Not Found` when the file is absent from the incoming directory.

---

### `GET /api/datasets/download/{fileName}`
Directly streams an exported dataset archive (`.tar.gz`, `.enc.tar.gz`) or provenance manifest (`.manifest.json`) from the exports directory. Requires Administrator or Researcher role.

* **Method**: `GET`
* **Path Parameters**:
  * `fileName` (string, required): Bare filename of the target exported bundle or manifest.
* **Role Requirement**: `Administrator` or `Researcher`
* **Response Status**: `200 OK` — streams the raw binary or JSON file bytes (`application/octet-stream`).
* **Errors**: `404 Not Found` when the file does not exist or has an unapproved extension.

---

### `POST /api/datasets/import`
Authenticates manifest provenance and verifies archive SHA-256 and byte-size integrity before unpacking verified trajectory files into active storage. Provenance is evaluated before a single byte of the uploaded archive stream is read.

> **With strict mode off (the default), signing tells you who sent a bundle. It does not protect you from an uploader who omits the signature.** An unsigned bundle is imported exactly as before. Turn on `Peer:RequireSignedDatasets` to make signatures mandatory.

* **Method**: `POST`
* **Role Requirement**: `Administrator` or `Researcher`
* **Request Headers**: `Content-Type: multipart/form-data`
* **Form Fields**:
  * `archive`: The compressed `.tar.gz` bundle.
  * `manifest`: The accompanying `manifest.json`.
* **Response Status**:
  * `200 OK`: Manifest provenance and archive integrity verified; dataset extracted. Returns `{ message, manifest, provenance: "signed" | "unsigned", signerKeyId }`.
  * `400 Bad Request`:
    1. Missing `archive` or `manifest` multipart file.
    2. Unparseable manifest JSON.
    3. Malformed signature block or cryptographic signature does not verify (`"Dataset import rejected: the manifest signature is malformed or does not verify."`).
    4. Archive SHA-256 checksum or byte size (`sizeBytes`) does not match the manifest (`"Dataset import rejected: the archive does not match the checksum or size recorded in its manifest."`).
    5. Hostile archive member (path traversal, symbolic/hard link, or disallowed entry).
  * `403 Forbidden`:
    1. Caller role is not `Administrator` or `Researcher`.
    2. Manifest is signed by a key that is neither this node's own key nor an active key in `weaver_peer_keys`, including revoked keys (`"Dataset import rejected: the manifest is signed by a key this node does not trust."`).
    3. Manifest is unsigned while `Peer:RequireSignedDatasets` is `true` (or set to an unparseable value, which fails closed) (`"Dataset import rejected: this node accepts only signed datasets from trusted peers."`).

---

### Peer Key Registry (`Administrator` Only)

The Peer Key Registry manages long-lived public keys (`weaver_peer_keys`) used by `POST /api/datasets/import` to authenticate signed dataset manifests from collaborating laboratories.

* **Self-trust**: This node always trusts its own dataset signing key (`localNode.keyId`), while still verifying the cryptographic signature in full.
* **Out-of-band verification**: Always verify a peer's 64-character SHA-256 fingerprint (`keyId`) with the peer operator out of band (for example, from their `GET /api/peer-keys` -> `localNode` output or startup log line) before registering it — never copy a public key from a bundle you received.
* **Permanent revocation**: Revoking a peer key is permanent; revoked rows remain in the registry for audit history and a revoked key can never be re-registered.
* **Key rotation consequence**: Deleting `dataset_signing_ed25519.key` causes a fresh key to be generated on next start, so bundles signed by the old key will return `403 Forbidden` here unless the old public key is registered as a peer key.

#### `POST /api/peer-keys`
Registers a trusted peer laboratory's `Ed25519` or `MlDsa65` SubjectPublicKeyInfo public key and records a `RegisterPeerKey` entry in the compliance audit ledger.

* **Method**: `POST`
* **Role Requirement**: `Administrator`
* **Request Payload (`RegisterPeerKeyRequest`)**:
  ```json
  {
    "label": "Partner Lab Zurich — Molecular Dynamics Node",
    "algorithm": "Ed25519",
    "publicKeyBase64": "MCowBQYDK2VwAyEA19fc992f76edd94695a2690497f26853ab73f29a8f0c86d78e0a7bc9619b04ad"
  }
  ```
* **Response Status**:
  * `201 Created`: Key registered (`Location: /api/peer-keys/{keyId}`); body is the created `PeerKeyRecord` with `isActive: true`.
  * `400 Bad Request`: `label` is not 1 to 128 printable characters, or `publicKeyBase64` is not a valid Base64 SubjectPublicKeyInfo DER public key matching `algorithm`.
  * `401 Unauthorized`: Missing or invalid bearer token.
  * `403 Forbidden`: Caller is not an `Administrator`.
  * `409 Conflict`: Key is already registered (active or revoked) or equals this node's own dataset signing key.

#### `GET /api/peer-keys`
Returns this node's own dataset-signing public key (`localNode`) and all registered peer keys (`peers`, ordered by `registeredAtUtc, keyId`, including revoked keys with `isActive: false`).

* **Method**: `GET`
* **Role Requirement**: `Administrator`
* **Response Status**:
  * `200 OK`: Returns `PeerKeyListResponse`:
    ```json
    {
      "localNode": {
        "keyId": "9f86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08",
        "algorithm": "Ed25519",
        "publicKeyBase64": "MCowBQYDK2VwAyEA..."
      },
      "peers": [
        {
          "keyId": "1ee7bc6377fc1f2befef5a5a324d86df31df832a27f9d9bd37846d313db1a5a2",
          "label": "Partner Lab Zurich — Molecular Dynamics Node",
          "algorithm": "Ed25519",
          "publicKeyBase64": "MCowBQYDK2VwAyEA...",
          "registeredBy": "admin",
          "registeredAtUtc": "2026-10-23T12:00:00+00:00",
          "revokedBy": null,
          "revokedAtUtc": null,
          "isActive": true
        }
      ]
    }
    ```
  * `401 Unauthorized`: Missing or invalid bearer token.
  * `403 Forbidden`: Caller is not an `Administrator`.

#### `POST /api/peer-keys/{keyId}/revoke`
Permanently revokes an active peer key and records a `RevokePeerKey` entry in the compliance audit ledger.

* **Method**: `POST`
* **Role Requirement**: `Administrator`
* **Response Status**:
  * `200 OK`: Returns the updated `PeerKeyRecord` with `revokedBy`, `revokedAtUtc`, and `isActive: false`.
  * `401 Unauthorized`: Missing or invalid bearer token.
  * `403 Forbidden`: Caller is not an `Administrator`.
  * `404 Not Found`: No active peer key has that identifier (unknown, already revoked, or this node's own `localNode.keyId`).

---

### `POST /api/parser/process/{fileName}`
Executes zero-allocation `System.IO.Pipelines` trajectory ingestion across `.xyz`, `.dump`, or `.dcd` files, streaming atomic coordinates through hardware SIMD vectorization and measuring throughput.

* **Method**: `POST`
* **Path Parameters**:
  * `fileName` (string, required): Trajectory filename in shared storage.
* **Role Requirement**: `Administrator` or `Researcher`
* **Response Status**: `200 OK`
* **Response Payload (JSON)**:
  ```json
  {
    "fileName": "sample_nanotube.xyz",
    "format": "Extended XYZ",
    "framesParsed": 1000,
    "totalAtomsProcessed": 1250000,
    "elapsedMilliseconds": 142,
    "framesPerSecond": 7042.25
  }
  ```
* **Errors**: `404 Not Found` when the target trajectory file does not exist.

---

### `POST /api/parser/export-parquet/{fileName}`
Transforms raw text or binary trajectory coordinate frames into compressed columnar Apache Parquet format using DuckDB and SIMD vectorization.

* **Method**: `POST`
* **Path Parameters**:
  * `fileName` (string, required): Source trajectory filename in shared storage.
* **Role Requirement**: `Administrator` or `Researcher`
* **Response Status**: `200 OK`
* **Response Payload (JSON)**:
  ```json
  {
    "source_file": "sample_nanotube.xyz",
    "parquet_file": "sample_nanotube.parquet",
    "format": "Extended XYZ",
    "total_records_serialized": 1000,
    "file_size_bytes": 482910,
    "elapsed_milliseconds": 210
  }
  ```
* **Errors**: `404 Not Found` when the target trajectory file does not exist.

---

## 5. Endocrine Regulatory Engine Endpoints

### `GET /api/endocrine/profile`
Retrieves the active endocrine target setpoints and current blood hormone concentrations.

* **Method**: `GET`
* **Response Status**: `200 OK`
* **Response Payload (JSON)**:
  ```json
  {
    "regimen": "MaleToFemale",
    "targetEstradiolPmolL": 550.0,
    "targetTestosteroneNmolL": 1.2,
    "currentEstradiolPmolL": 520.4,
    "currentTestosteroneNmolL": 1.35,
    "circulatingAptamerCount": 10000,
    "targetKdNm": 45.0,
    "isReleaseSwitchOpen": true
  }
  ```

---

### `POST /api/endocrine/toggle`
Toggles the bistable aptamer conformational state switch (Locked / Open).

* **Method**: `POST`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload**:
  ```json
  {
    "isOpen": true
  }
  ```
* **Response Status**: `200 OK`

---

### `GET /api/endocrine/kinetics`
Retrieves the 72-hour simulated pharmacodynamics curve points.

* **Method**: `GET`
* **Response Status**: `200 OK`
* **Response Payload (JSON)**:
  ```json
  [
    {
      "hour": 0.0,
      "estradiolPmolL": 120.0,
      "testosteroneNmolL": 18.2
    },
    {
      "hour": 1.0,
      "estradiolPmolL": 185.4,
      "testosteroneNmolL": 14.1
    }
  ]
  ```

---

### `POST /api/endocrine/analyze/{fileName}`
Streams trajectory coordinates to compute real-time ligand-pocket contact counts and binding occupancy ratios, evaluating conformational stability.

* **Method**: `POST`
* **Path Parameters**:
  * `fileName` (string, required): Trajectory filename in shared storage.
* **Role Requirement**: `Administrator` or `Researcher`
* **Response Status**: `200 OK`
* **Response Payload (JSON)** — `AptamerTrajectoryMetrics`:
  ```json
  {
    "trajectoryFileName": "aptamer_docking.xyz",
    "framesAnalyzed": 1000,
    "averageContactsPerFrame": 3.85,
    "bindingOccupancyRatio": 0.942,
    "stabilityVerdict": "Optimal Conformation Stable"
  }
  ```
* **Errors**: `404 Not Found` when the target trajectory file does not exist.

---

### `POST /api/endocrine/closed-loop/simulate`
Simulates dynamic closed-loop endocrine feedback and pituitary gonadotropin suppression kinetics over 1 to 720 hours using 4th-order Runge-Kutta numerical integration.

* **Method**: `POST`
* **Role Requirement**: `Administrator` or `Researcher`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload (JSON)** — `ClosedLoopSimulationRequest`:
  ```json
  {
    "initialEstradiolPmolL": 120.0,
    "initialTestosteroneNmolL": 18.0,
    "initialLhIuL": 6.5,
    "initialFshIuL": 5.0,
    "targetEstradiolPmolL": 550.0,
    "targetTestosteroneNmolL": 1.2,
    "targetState": "EstrogenicDominant",
    "totalHours": 72.0,
    "stepHours": 0.5
  }
  ```
* **Response Status**: `200 OK`
* **Response Payload (JSON)** — `ClosedLoopSimulationResult`:
  ```json
  {
    "targetState": "EstrogenicDominant",
    "totalHours": 72.0,
    "stepHours": 0.5,
    "finalEstradiolPmolL": 548.2,
    "finalTestosteroneNmolL": 1.25,
    "finalLhIuL": 1.8,
    "finalFshIuL": 1.4,
    "targetSetpointsAchieved": true,
    "hoursToTargetEquilibrium": 24.5,
    "trajectory": [
      {
        "hour": 0.0,
        "estradiolPmolL": 120.0,
        "testosteroneNmolL": 18.0,
        "lhIuL": 6.5,
        "fshIuL": 5.0
      }
    ]
  }
  ```
* **Errors**: `400 Bad Request` when hours are out of range or request is invalid; `401 Unauthorized`; `403 Forbidden`.

---

## 6. Stack Microservice Orchestration

### `GET /api/services`
Inspects health status, process memory, and ping latencies across all registered microservice containers.

* **Method**: `GET`
* **Authorization**: Requires `Administrator` or `Researcher` role (`Patient` receives `403 Forbidden`).
* **Response Status**: `200 OK`

---

### `POST /api/services/ping/{serviceId}`
Executes an immediate round-trip latency probe against a target service (`oxdna`, `lammps`, `database`, `proxy`).

* **Method**: `POST`
* **Authorization**: Requires `Administrator` or `Researcher` role (`Patient` receives `403 Forbidden`).
* **Response Status**: `200 OK`

---

## 7. Benchtop DNA Origami Fabrication

### `GET /api/fabrication/presets`
Retrieves pre-engineered physical DNA nanocarrier fabrication packages (Feminizing MtF Nanotube, Masculinizing FtM Nanocage, Neutral Carrier).

* **Method**: `GET`
* **Response Status**: `200 OK`

---

### `POST /api/fabrication/generate`
Generates a complete benchtop fabrication package: staple routing, stoichiometric 50 µL pipetting recipe, 6-stage thermal annealing ramp, and quality control guidelines.

* **Method**: `POST`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload**:
  ```json
  {
    "presetName": "FeminizingMtF",
    "reactionVolumeUl": 50.0,
    "targetKdNm": 45.0
  }
  ```
* **Response Status**: `200 OK`
* **Response Payload (JSON)**:
  ```json
  {
    "sample": {
      "sampleId": "SAMPLE-MTF-001",
      "name": "Feminizing MtF Nanotube",
      "regimen": "MaleToFemale",
      "scaffoldType": "M13mp18",
      "scaffoldLengthNt": 7249,
      "stapleCount": 184,
      "targetKdNm": 45.0,
      "thermalMeltingTempCelsius": 62.5
    },
    "guide": {
      "reactionVolumeUl": 50.0,
      "waterVolumeUl": 35.0,
      "foldingBufferVolumeUl": 5.0,
      "scaffoldVolumeUl": 5.0,
      "staplePoolVolumeUl": 5.0
    }
  }
  ```

---

### `POST /api/fabrication/opentrons/generate`
Generates an executable Opentrons Protocol API v2 Python script and deck layout summary for automating DNA origami stoichiometric pipetting on Opentrons OT-2 or Flex liquid handlers.

* **Method**: `POST`
* **Role Requirement**: `Administrator` or `Researcher`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload (JSON)** — `GenerateOpentronsScriptRequest`:
  ```json
  {
    "sequenceOrSampleId": "SAMPLE-MTF-001",
    "regimen": "MaleToFemale",
    "geometry": "Nanotube",
    "targetKd": 4.8,
    "options": {
      "robotModel": "OT-2",
      "pipetteModel": "p20_single_gen2",
      "pipetteMount": "right",
      "tipRackModel": "opentrons_96_tiprack_20ul",
      "plateModel": "nest_96_wellplate_100ul_pcr_full_skirt",
      "reservoirModel": "nest_12_reservoir_15ml",
      "generateThermalRamp": true
    }
  }
  ```
* **Response Status**: `200 OK`
* **Response Payload (JSON)** — `OpentronsProtocolResult`:
  ```json
  {
    "protocolId": "proto_ot2_mtf_001",
    "pythonScript": "# Opentrons Protocol API v2\nfrom opentrons import protocol_api\nmetadata = {\n    'protocolName': 'NanoWeaver DNA Origami Stoichiometric Annealing',\n    'author': 'NanoWeaverHrt Automated Synthesis',\n    'apiLevel': '2.14'\n}\n...",
    "metadata": {
      "protocolName": "NanoWeaver DNA Origami Stoichiometric Annealing",
      "author": "NanoWeaverHrt Automated Synthesis",
      "apiLevel": "2.14"
    },
    "deckLayoutSummary": "Slot 1: 96-well PCR plate; Slot 2: 12-channel reservoir; Slot 3: 20 µL tip rack"
  }
  ```
* **Errors**: `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`.

---

### `POST /api/fabrication/opentrons/download`
Generates and directly streams the Opentrons Protocol API v2 Python script as a downloadable UTF-8 file (`nanoweaver_origami_opentrons.py`).

* **Method**: `POST`
* **Role Requirement**: `Administrator` or `Researcher`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload**: Same as `POST /api/fabrication/opentrons/generate` (`GenerateOpentronsScriptRequest`).
* **Response Status**: `200 OK` — streams file bytes with `Content-Type: text/x-python; charset=utf-8` and `Content-Disposition: attachment; filename="nanoweaver_origami_opentrons.py"`.
* **Errors**: `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`.

---

### Wet-Lab Batch Fabrication & Cryptographic QC Lot Release (Milestone 35)

#### `POST /api/fabrication/lots`
Mints a patient-specific wet-lab nanocarrier fabrication lot linked to an active semi-annual depot formulation (`201 Created`). When `useLatestCalibration` is `true`, automatically inherits the latest Milestone 34 calibration snapshot's `RecommendedNextMassMg` and `RecommendedNextErosionRatePercent`, computes a deterministic Opentrons Protocol API v2 SHA-256 digest if omitted, and logs `FABRICATION_LOT_CREATE` to the 21 CFR Part 11 audit ledger.
* **Role Requirement**: `Administrator` or cohort-authorized `Researcher` (`Patient` receives `403 Forbidden`).

#### `GET /api/fabrication/lots/{patientId}`
Lists all wet-lab fabrication lots and chronological QC check histories for a patient (`200 OK`), ordered newest first with decrypted technician notes.
* **Role Requirement**: `Administrator`, cohort-authorized `Researcher`, or `Patient` self.

#### `POST /api/fabrication/lots/{lotId}/qc`
Records a single pharmaceutical wet-lab quality control reading (`GelFoldingYield`, `EndotoxinSterility`, `HydrodynamicSizePdi`, `PayloadEncapsulation`, or `CpGMethylation`) against a lot (`201 Created`). Evaluates pass/fail against normative limits, encrypts optional `technicianNotes` via AES-256-GCM, transitions `Draft`/`Quarantined` lots to `QcPending`, and logs `FABRICATION_QC_RECORD`.
* **Role Requirement**: `Administrator` or cohort-authorized `Researcher`.

#### `POST /api/fabrication/lots/{lotId}/release`
Executes fail-closed 5-gate wet-lab verification (`200 OK`). When every required gate is present and passes, computes the canonical SHA-256 payload digest, signs a NIST FIPS 204 **ML-DSA-65** Certificate of Analysis (`FabricationLotCertificate`) via the node signing key, transitions the lot to `Released`, and logs `FABRICATION_LOT_RELEASE`. If any required gate is missing or out of specification, quarantines the lot (`Quarantined`), omits any signature, and logs `FABRICATION_LOT_QUARANTINE`.
* **Role Requirement**: `Administrator` or cohort-authorized `Researcher`.

#### `GET /api/fabrication/lots/{lotId}/certificate`
Reconstructs the canonical Certificate of Analysis payload from persisted lot and QC records and verifies both the SHA-256 digest and NIST FIPS 204 **ML-DSA-65** signature live (`200 OK` / `404 Not Found` if unreleased or revoked). Any post-release tampering of target mass, Opentrons digest, or QC readings immediately sets `signatureVerified: false`.
* **Role Requirement**: `Administrator`, cohort-authorized `Researcher`, or `Patient` self.

#### `GET /api/fabrication/lots/{lotId}/certificate/download`
Streams the released lot's signed **ML-DSA-65** Certificate of Analysis as a portable UTF-8 JSON file (`coa_{lotId}.json`, `200 OK` / `404 Not Found` if unreleased or revoked) suitable for air-gapped courier transfer or cross-node verification.
* **Role Requirement**: `Administrator`, cohort-authorized `Researcher`, or `Patient` self.

#### `POST /api/fabrication/lots/{lotId}/revoke`
Permanently transitions a fabrication lot to `Revoked`, persists a recall tombstone in `weaver_fabrication_lot_revocations`, blocks future certificate downloads/trust verification, and logs `FABRICATION_LOT_REVOKE` to the 21 CFR Part 11 audit ledger (`200 OK`).
* **Role Requirement**: `Administrator` only.

#### `POST /api/fabrication/certificates/verify`
Verifies an imported or local **ML-DSA-65** Certificate of Analysis JSON payload against mathematical SHA-256 + ML-DSA-65 integrity, this node's signing key, `IPeerKeyRegistry` (`LocalNode`, `TrustedPeer`, `RevokedSigner`, `UntrustedSigner`, or `InvalidSignature`), both local (`weaver_fabrication_lot_revocations`) and federated (`weaver_federated_lot_revocations`) lot revocation tombstones, local cold-chain stability and SHA-256 custody-chain integrity, and local post-implantation pharmacovigilance posture (`200 OK`), enriching the response with `coldChainStatus`, `remainingPotencyPercent`, `custodyChainValid`, `isSafeForImplantation`, `pharmacovigilancePosture`, and `isPharmacovigilanceFlagged` and logging `FABRICATION_CERT_VERIFY`. When a locally tracked lot is thermally expired/denatured, has a broken custody hash chain, or is flagged for fail-closed CARPA/CTCAE pharmacovigilance quarantine, `isTrusted` fails closed to `false`.
* **Role Requirement**: `Administrator` or `Researcher`.

#### `POST /api/fabrication/lots/{lotId}/thermal-excursions`
Logs a cold-chain sensor temperature (`-196.0` to `+121.0°C`) and exposure duration (`> 0` to `87,600` hours) against a wet-lab fabrication lot (`201 Created` / `ThermalExcursionResponse`). Encrypts optional operator notes via AES-256-GCM, recalculates cumulative first-order Arrhenius remaining potency and shelf life (`-20°C` and `+4°C`), flags `CatastrophicDenaturation` above `42.0°C`, and emits a 21 CFR Part 11 `FABRICATION_THERMAL_LOG_RECORD` audit event.
* **Role Requirement**: `Administrator` or cohort-authorized `Researcher` (`Patient` receives `403 Forbidden`).

#### `GET /api/fabrication/lots/{lotId}/stability`
Evaluates live Arrhenius cold-chain stability (`LotStabilityReport`) for a fabrication lot (`200 OK`), returning remaining active potency percentage, thermal budget utilization, projected safe shelf life at `-20°C` and `+4°C`, `status` (`Optimal`, `AdvisoryExcursion`, `ExpiredOrCompromised`, `CatastrophicDenaturation`), `custodyChainValid`, and `isSafeForImplantation`.
* **Role Requirement**: `Administrator`, cohort-authorized `Researcher`, or `Patient` self.

#### `POST /api/fabrication/lots/{lotId}/custody-handoffs`
Appends a microsecond-normalized, SHA-256 hash-chained physical custody handoff (`CustodyHandoffRecord`, `201 Created`) spanning `WetLabRelease`, `ColdChainDispatch`, `ClinicReceipt`, `PreImplantInspection`, `PatientAdministration`, or terminal `QuarantineDisposal`, emitting `FABRICATION_CUSTODY_HANDOFF_RECORD`. Transitions to `PatientAdministration` fail closed with HTTP `422 Unprocessable Entity` if the lot is recalled, unreleased, expired, denatured below `90.0%` potency, or has a tampered custody hash chain.
* **Role Requirement**: `Administrator` or cohort-authorized `Researcher` (`Patient` receives `403 Forbidden`).

#### `GET /api/fabrication/lots/{lotId}/custody-handoffs`
Retrieves the chronological SHA-256 hash-chained custody handoff ledger (`CustodyHandoffLedgerResponse`) with live genesis-to-tail verification (`200 OK`).
* **Role Requirement**: `Administrator`, cohort-authorized `Researcher`, or `Patient` self.

#### `POST /api/fabrication/lots/{lotId}/adverse-events`
Records a post-implantation CTCAE v5.0 adverse event (`Grade1Mild` through `Grade4LifeThreatening`, symptom category, onset latency in hours, and optional AES-256-GCM encrypted clinical notes) against a fabrication lot (`201 Created` / `AdverseEventResponse`). Severe events (`Grade3Severe` or `Grade4LifeThreatening`) trigger automatic lot quarantine (`LotStatus = Quarantined`) and emit `FABRICATION_ADVERSE_EVENT_RECORD` and `FABRICATION_PHARMACOVIGILANCE_QUARANTINE` 21 CFR Part 11 audit events.
* **Role Requirement**: `Administrator` or cohort-authorized `Researcher` (`Patient` receives `403 Forbidden`).

#### `GET /api/fabrication/lots/{lotId}/adverse-events`
Retrieves all chronologically ordered post-implantation adverse events (`IReadOnlyList<LotAdverseEventSummary>`) with clinician notes decrypted for authorized callers (`200 OK`).
* **Role Requirement**: `Administrator`, cohort-authorized `Researcher`, or `Patient` self.

#### `POST /api/fabrication/lots/{lotId}/immunogenicity`
Records a quantitative post-implantation immunogenicity assay panel (`CH50 %`, `C3a ng/mL`, `C5a ng/mL`, `IL-6 pg/mL`, `TNF-α pg/mL`, `anti-PEG IgM titer`, `anti-dsDNA IgG IU/mL`, and `TLR9 activation index`) (`201 Created` / `ImmunogenicityAssayResponse`). Evaluates CARPA complement depletion, TLR9 cytokine storm, and humoral autoantibody thresholds, automatically quarantining compromised lots and emitting `FABRICATION_IMMUNOGENICITY_RECORD` and `FABRICATION_PHARMACOVIGILANCE_QUARANTINE` audit entries.
* **Role Requirement**: `Administrator` or cohort-authorized `Researcher` (`Patient` receives `403 Forbidden`).

#### `GET /api/fabrication/lots/{lotId}/pharmacovigilance`
Evaluates live post-implantation pharmacovigilance posture (`LotPharmacovigilanceReport`, `200 OK`), returning aggregate posture (`Nominal`, `Monitor`, `CarpaQuarantine`), highest CTCAE grade, CARPA/TLR9/humoral flags, emergency recall recommendation, and chronological adverse event and assay timelines.
* **Role Requirement**: `Administrator`, cohort-authorized `Researcher`, or `Patient` self.

#### `POST /api/fabrication/lots/{lotId}/antidote`
Designs a patient- and lot-matched Watson-Crick complementary invading ssDNA toehold strand-displacement reversal antidote (`PairReversalAntidoteRequest`: optional `targetAptamerLockSequence5To3` 18–80 nt, `toeholdLengthNt` 6–12, `molarExcessRatio` 1.5–20.0, `stockConcentrationMicromolar` 10–1000 µM), computes hybridization thermodynamics (`ΔG°37`, `Tm`) and stoichiometric 5:1 standby rescue injection recipe (`1x PBS, 5 mM Mg²⁺, pH 7.4`), cryptographically pairs the oligo to the primary lot via canonical SHA-256 + NIST FIPS 204 **ML-DSA-65**, persists in `weaver_lot_reversal_antidotes`, and emits `FABRICATION_ANTIDOTE_PAIR` (`201 Created` / `ReversalAntidotePairingReport`).
* **Role Requirement**: `Administrator` or cohort-authorized `Researcher` (`Patient` receives `403 Forbidden`).

#### `GET /api/fabrication/lots/{lotId}/antidote`
Retrieves the latest paired reversal antidote protocol, stoichiometric wet-lab formulation recipe, live `ML-DSA-65` pairing verification verdict (`signatureVerified`), and historical clinical neutralization events (`200 OK` / `404 Not Found` when no lot or antidote exists).
* **Role Requirement**: `Administrator`, cohort-authorized `Researcher`, or `Patient` self.

#### `POST /api/fabrication/lots/{lotId}/antidote/simulate-neutralization`
Computes hourly first-order strand-displacement disassembly and systemic hormone cessation decay over a 6–72 hour horizon (`SimulateNeutralizationRequest`: optional `dosageMg` 0.05–250.0 mg, `horizonHours` 6–72), returning `NeutralizationSimulationReport` (`estimatedHalfLifeHours`, `estimatedClearanceHours` to < 5% basal output, `twentyFourHourCessationPercent`, and hourly `trajectory`). Fails closed with HTTP `422 Unprocessable Entity` if no antidote is paired.
* **Role Requirement**: `Administrator` or cohort-authorized `Researcher`.

#### `POST /api/fabrication/lots/{lotId}/antidote/administer`
Executes irreversible emergency clinical reversal antidote administration (`AdministerAntidoteRequest`: `dosageMg`, `clinicalReason`), failing closed (`422 Unprocessable Entity`) if no `ActiveStandby` antidote is paired or if its `ML-DSA-65` pairing signature fails verification. Transitions the paired antidote to `Neutralized`, permanently updates the primary fabrication lot to `Revoked`, persists an immutable local recall tombstone (`weaver_fabrication_lot_revocations`) and neutralization record (`weaver_lot_neutralization_events`), and emits `FABRICATION_ANTIDOTE_ADMINISTER` (`200 OK` / `AntidoteAdministrationResponse`). When `Fabrication:RequirePairedAntidote` is `"true"`, `POST /api/fabrication/lots/{lotId}/custody-handoffs` at `CustodyStage.PatientAdministration` fails closed unless an active, `ML-DSA-65` verified antidote is on standby.
* **Role Requirement**: `Administrator` or cohort-authorized `Researcher` (`Patient` receives `403 Forbidden`).

#### `GET /api/fabrication/revocations/feed`
Exports all locally issued permanent lot revocation tombstones as a de-identified (zero patient IDs), canonically hashed, **ML-DSA-65** signed `SignedLotRevocationFeed` JSON document ready for peer node synchronization (`200 OK`).
* **Role Requirement**: `Administrator` or `Researcher`.

#### `POST /api/fabrication/revocations/import`
Verifies a peer laboratory's `SignedLotRevocationFeed` against canonical SHA-256 + ML-DSA-65 integrity and active `IPeerKeyRegistry` trust anchors (`422 Unprocessable Entity` fail-closed on tampered, untrusted, or revoked-signer feeds), persists verified recall tombstones into `weaver_federated_lot_revocations`, and logs `FABRICATION_REVOCATION_FEED_IMPORT` (`200 OK`).
* **Role Requirement**: `Administrator` or `Researcher`.

#### `GET /api/fabrication/revocations/federated`
Lists all cryptographically verified upstream peer laboratory recall tombstones persisted in `weaver_federated_lot_revocations`, ordered newest imported first (`200 OK`).
* **Role Requirement**: `Administrator` or `Researcher`.

#### `GET /api/federation/peers/revocation-sync`
Lists all configured automated federated peer revocation pull-sync endpoint subscriptions (`weaver_federated_peer_sync_endpoints`), including pinned ML-DSA-65 key identifiers, polling cadence, and latest sync telemetry (`200 OK`).
* **Role Requirement**: `Administrator` or `Researcher`.

#### `POST /api/federation/peers/revocation-sync`
Creates or updates an automated federated peer revocation pull-sync subscription (`UpsertFederatedPeerSyncEndpointRequest`). Enforces strict SSRF validation (HTTPS required unless `allowLoopbackHttp` is explicitly enabled on loopback-only hosts, zero embedded credentials/query/fragment, zero private/RFC 1918/RFC 4193/link-local/IMDS `169.254.169.254`/CGNAT/multicast IPs) and requires `pinnedKeyId` to match an active `ML-DSA-65` peer key in `weaver_peer_keys`. Logs `FABRICATION_PEER_SUBSCRIPTION_UPSERT` (`200 OK` or `400 Bad Request`).
* **Role Requirement**: `Administrator` only.

#### `DELETE /api/federation/peers/revocation-sync/{peerId}`
Removes a configured automated peer revocation pull-sync subscription and logs `FABRICATION_PEER_SUBSCRIPTION_DELETE` (`204 No Content`, `400 Bad Request`, or `404 Not Found`).
* **Role Requirement**: `Administrator` only.

#### `POST /api/federation/peers/revocation-sync/{peerId}/run`
Executes an immediate SSRF-hardened, redirect-disabled, 512 KiB-bounded revocation pull-sync against the specified peer endpoint, verifying pinned active ML-DSA-65 trust (`TrustedPeer` only) before upserting newly discovered recall tombstones and logging `FABRICATION_PEER_SYNC_SUCCESS` or `FABRICATION_PEER_SYNC_FAILURE` (`200 OK`, `400 Bad Request`, `404 Not Found`, or `422 Unprocessable Entity`).
* **Role Requirement**: `Administrator` or `Researcher`.

#### `POST /api/federation/peers/revocation-sync/run-all`
Executes an immediate revocation pull-sync sweep across all enabled peer subscriptions and returns aggregate per-peer telemetry and newly imported recall counts (`200 OK`).
* **Role Requirement**: `Administrator` or `Researcher`.

---

### `POST /api/fabrication/gel/analyze`
Executes automated computer vision agarose gel electrophoresis image segmentation, lane profiling, and molecular weight band densitometry for DNA origami assembly verification.

* **Method**: `POST`
* **Role Requirement**: `Administrator` or `Researcher`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload (JSON)** — `GelAnalysisRequest`:
  ```json
  {
    "imageBytes": "...",
    "width": 160,
    "height": 100,
    "expectedLaneCount": 8,
    "ladderType": "OneKbDnaLadder",
    "ladderLaneNumber": 1,
    "backgroundThreshold": 0.15
  }
  ```
* **Response Status**: `200 OK`
* **Response Payload (JSON)** — `GelAnalysisResult`:
  ```json
  {
    "imageWidth": 160,
    "imageHeight": 100,
    "lanesDetected": 8,
    "ladderCalibrated": true,
    "lanes": [
      {
        "laneNumber": 1,
        "isLadderLane": true,
        "bands": [
          {
            "bandIndex": 0,
            "pixelY": 25.0,
            "relativeIntensity": 0.85,
            "calibratedBasePairs": 10000.0
          }
        ]
      }
    ],
    "foldingQualityVerdict": "Optimal Yield Monodisperse",
    "qualityScore": 0.92
  }
  ```
* **Errors**: `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`.

---

## 8. Pharmacogenomics & Genetic Screening

### `GET /api/genomics/markers`
Retrieves the catalog of clinically characterized pharmacogenomic and hemostatic markers.

* **Method**: `GET`
* **Response Status**: `200 OK`
* **Response Payload (JSON)**:
  ```json
  [
    {
      "markerId": "F5_LEIDEN",
      "geneSymbol": "F5",
      "variantName": "Factor V Leiden (rs6025, c.1691G>A, p.Arg506Gln)",
      "category": "ThromboticRisk",
      "severity": "Critical",
      "observedGenotype": "G/A (Heterozygous Carrier)",
      "clinicalDescription": "Resistance to Activated Protein C (APC) prevents inactivation of clotting Factor Va...",
      "recommendedAction": "In MtF regimens, cap peak 17β-estradiol setpoint to <= 500 pmol/L...",
      "associatedRegimen": "MaleToFemale",
      "clearanceRateMultiplier": 1.0,
      "targetKdOffsetNm": 0.0,
      "maxSafeEstradiolPmolL": 500.0,
      "thrombosisRiskMultiplier": 4.2
    }
  ]
  ```

---

### `GET /api/genomics/presets`
Retrieves standard clinical genetic test panels for rapid patient profiling.

* **Method**: `GET`
* **Response Status**: `200 OK`

---

### `POST /api/genomics/analyze`
Evaluates patient genetic markers and generates severity-tiered call-out alerts and kinetic modifiers.

* **Method**: `POST`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload**:
  ```json
  {
    "patientId": "PATIENT-001",
    "markerIds": ["F5_LEIDEN", "COMT_VAL158MET"],
    "regimen": "MaleToFemale"
  }
  ```
* **Response Status**: `200 OK`
* **Response Payload**:
  ```json
  {
    "patientId": "PATIENT-001",
    "regimen": "MaleToFemale",
    "alerts": [
      {
        "alertId": "ALERT_F5_LEIDEN",
        "geneSymbol": "F5",
        "severity": "Critical",
        "category": "ThromboticRisk",
        "title": "F5: Factor V Leiden",
        "callOutMessage": "[CRITICAL] Resistance to Activated Protein C...",
        "clinicalGuidance": "Cap peak 17β-estradiol setpoint to <= 500 pmol/L."
      }
    ],
    "thrombosisRiskIndex": 5.04,
    "overallClearanceMultiplier": 0.75,
    "recommendedMaxEstradiolPmolL": 500.0
  }
  ```

---

### `POST /api/genomics/analyze-sequence`
Scans raw nucleotide sequences for CpG dinucleotide density (TLR9 immunogenicity) and tandem CAG repeats (AR sensitivity).

* **Method**: `POST`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload**:
  ```json
  {
    "patientId": "ANON-SEQ",
    "sequence": "5'-CGCGCGCGCGCGCGCGCGCG-3'",
    "regimen": "MaleToFemale"
  }
  ```
* **Response Status**: `200 OK`

---

### `POST /api/genomics/apply-adjustments`
Evaluates markers and applies personalized setpoints and kinetic modifiers directly to the active endocrine engine.

* **Method**: `POST`
* **Role Requirement**: `Administrator` or `Researcher`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload**:
  ```json
  {
    "patientId": "PATIENT-001",
    "markerIds": ["F5_LEIDEN"],
    "regimen": "MaleToFemale"
  }
  ```
* **Response Status**: `200 OK`
* **Response Payload (JSON)**:
  ```json
  {
    "genomic_profile": {
      "patientId": "PATIENT-001",
      "regimen": "MaleToFemale",
      "thrombosisRiskIndex": 5.04,
      "overallClearanceMultiplier": 0.75,
      "recommendedMaxEstradiolPmolL": 500.0
    },
    "adjusted_endocrine_profile": {
      "regimen": "MaleToFemale",
      "targetEstradiolPmolL": 500.0,
      "targetTestosteroneNmolL": 1.2
    }
  }
  ```

---

## 9. In-Silico Simulation Campaigns

### `GET /api/simulations/campaigns`
Retrieves metadata, biophysical goals, and hardware accelerator specifications for all four in-silico simulation campaigns.

* **Method**: `GET`
* **Response Status**: `200 OK`
* **Response Payload (JSON)**:
  ```json
  [
    {
      "campaignId": "CAMPAIGN_SERUM_STABILITY",
      "name": "Campaign 1: oxDNA Physiological Serum & Low-Magnesium Stress",
      "simulationEngine": "oxDNA (OpenCL / SYCL)",
      "description": "Models structural fluctuations (RMSF) of DNA origami nanostructures at 37°C in human serum salt conditions (150 mM NaCl, 0.8 mM Mg2+).",
      "physicsGoal": "Verify that staple crossovers do not fray or melt under physiological ionic stress before ordering oligos.",
      "keyParameters": ["RMSF (< 1.2 nm)", "Melting Point Shift", "Crossover Fraying Count", "0.8 mM Mg2+ Tolerance"],
      "status": "Ready",
      "configFileTemplate": "oxdna_serum_stability.in"
    }
  ]
  ```

### `POST /api/simulations/run/serum-stability`
Executes Campaign 1: oxDNA physiological serum stability analysis calculating RMSF, Debye screening length, and crossover fraying.

* **Method**: `POST`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload**:
  ```json
  {
    "scaffoldName": "Bacteriophage M13mp18 (7,249 nt)",
    "temperatureCelsius": 37.0,
    "monovalentSaltMolar": 0.15,
    "divalentMagnesiumMilliMolar": 0.8,
    "stapleCrossoverCount": 180,
    "pllPegCoatingApplied": true,
    "cpGMethylationApplied": true
  }
  ```
* **Response Status**: `200 OK`
* **Response Payload**:
  ```json
  {
    "scaffoldName": "Bacteriophage M13mp18 (7,249 nt)",
    "temperatureCelsius": 37.0,
    "divalentMagnesiumMilliMolar": 0.8,
    "averageRmsfNm": 0.82,
    "maxCrossoverRmsfNm": 1.15,
    "debyeScreeningLengthNm": 0.78,
    "structuralIntegrityScore": 0.94,
    "compromisedCrossoverCount": 0,
    "totalCrossoverCount": 180,
    "verdict": "Structurally Stable Under Physiological Ionic Stress",
    "recommendedStabilization": "Lattice is fully passivated and rigid. Safe to proceed to Campaign 2 (Aptamer Gating)."
  }
  ```

### `POST /api/simulations/run/aptamer-gating`
Executes Campaign 2: LAMMPS Steered MD and umbrella sampling computing unbinding free energy and pituitary GnRH-R affinity.

* **Method**: `POST`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload**:
  ```json
  {
    "targetReceptor": "Anterior Pituitary Gonadotrope (GnRH-R)",
    "targetGonadotropin": "Luteinizing Hormone (LH)",
    "umbrellaSamplingWindows": 24,
    "reactionCoordinateMaxNm": 3.0
  }
  ```
* **Response Status**: `200 OK`

### `POST /api/simulations/run/payload-leakage`
Executes Campaign 3: Steroid payload cavity confinement measuring passive leakage in closed state and active release when opened.

* **Method**: `POST`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload**:
  ```json
  {
    "chassisGeometry": "Hexagonal Nanotube (6-HB)",
    "hormoneMolecule": "17β-Estradiol",
    "cavityFunctionalization": "Cyclodextrin Anchored",
    "loadedMoleculeCount": 50
  }
  ```
* **Response Status**: `200 OK`

### `POST /api/simulations/run/pbpk-endocrine`
Executes Campaign 4: Quantitative Systems Pharmacology (QSP) whole-body 5-compartment PBPK simulation over 30/60/90 days with patient genomic modifiers.

* **Method**: `POST`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload**:
  ```json
  {
    "patientId": "SUBJECT-001",
    "regimen": "MaleToFemale",
    "depotDoseMg": 25.0,
    "simulationDurationDays": 90,
    "deliveryIntervalDays": 180,
    "genomicMarkerIds": ["F5_LEIDEN", "COMT_VAL158MET"]
  }
  ```
* **Response Status**: `200 OK`
* **Response Payload (JSON)** — `PbpkEndocrineSimulationResult`:
  ```json
  {
    "patientId": "SUBJECT-001",
    "regimen": "MaleToFemale",
    "simulationDurationDays": 90,
    "depotDoseMg": 25.0,
    "averageSteadyStateEstradiolPmolL": 542.8,
    "averageSteadyStateTestosteroneNmolL": 1.15,
    "averageLhIuL": 1.42,
    "timeInTargetRangePercent": 94.5,
    "targetSuppressionAchieved": true,
    "thromboticSurgeDetected": false,
    "recommendedDosingIntervalDays": 180,
    "clinicalFeasibilityVerdict": "Optimal Efficacy with Cis-Typical Hormone Stability"
  }
  ```

### `GET /api/simulations/configs/{campaignId}`
Exports runnable oxDNA or LAMMPS input deck scripts formatted for GPU/SYCL hardware execution.

* **Method**: `GET`
* **Response Status**: `200 OK`

---

## 9b. Semi-Annual Time-Release Nanocarrier Depot Endpoints

### `POST /api/depots/formulations`
Creates and persists a patient-specific subcutaneous time-release depot configuration and optional baseline schedule points.

* **Method**: `POST`
* **Role Requirement**: `Administrator` or `Researcher` with subject access
* **Request Headers**: `Content-Type: application/json`
* **Request Payload**:
  ```json
  {
    "patientId": "SUBJECT-001",
    "regimen": "FemaleToMale",
    "polymerMatrixType": "PlgaPegPlga",
    "initialNanocarrierMassMg": 50.0,
    "dailyErosionRatePercent": 0.55,
    "releaseKineticsModel": "KorsmeyerPeppas",
    "targetHorizonDays": 180
  }
  ```
* **Response Status**: `201 Created`
* **Response Payload (JSON)** — `DepotFormulationResponse`:
  ```json
  {
    "formulation": {
      "depotId": "depot-d5b8c9e0",
      "patientId": "SUBJECT-001",
      "regimen": "FemaleToMale",
      "polymerMatrixType": "PlgaPegPlga",
      "initialNanocarrierMassMg": 50.0,
      "dailyErosionRatePercent": 0.55,
      "releaseKineticsModel": "KorsmeyerPeppas",
      "targetHorizonDays": 180,
      "createdAtUtc": "2026-11-10T18:00:00+00:00"
    },
    "schedule": []
  }
  ```

### `GET /api/depots/formulations/{patientId}`
Retrieves all persisted depot configurations and associated 180-day timepoint schedules for the specified patient.

* **Method**: `GET`
* **Role Requirement**: `Administrator`, `Researcher` with subject access, or self `Patient`
* **Response Status**: `200 OK`
* **Response Payload**: `IReadOnlyList<DepotFormulationResponse>`

### `POST /api/depots/simulate-release`
Executes an in-silico 180-day multi-phase time-release depot simulation (burst suppression, Korsmeyer-Peppas plateau, and terminal depletion).

* **Method**: `POST`
* **Role Requirement**: `Administrator` or `Researcher`
* **Request Payload**:
  ```json
  {
    "regimen": "MaleToFemale",
    "matrixType": "PlgaPegPlga",
    "kineticsModel": "KorsmeyerPeppas",
    "initialNanocarrierMassMg": 30.0,
    "dailyErosionRatePercent": 0.55,
    "horizonDays": 180,
    "clearanceMultiplier": 1.0,
    "targetDailyDoseMg": 0.08
  }
  ```
* **Response Status**: `200 OK`
* **Response Payload (JSON)**: `TimeReleaseSimulationResult` containing 180-day daily trajectory, TTR %, burst fraction, and clinical feasibility verdict.

### `POST /api/depots/{depotId}/assays`
Records a longitudinal clinical serum hormone assay observation linked to an active semi-annual depot formulation. Optional clinical notes are encrypted at rest with AES-256-GCM via `ProfileDataProtector`, and every write emits an immutable `DEPOT_ASSAY_RECORD` entry in the FDA 21 CFR Part 11 audit ledger.

* **Method**: `POST`
* **Role Requirement**: `Administrator` or `Researcher` with active subject access to the depot's patient
* **Request Payload**:
  ```json
  {
    "daySinceImplant": 60,
    "observedE2PmolL": 540.0,
    "observedTNmolL": 1.1,
    "observedLhIuL": 0.6,
    "observedFshIuL": 0.9,
    "observedShbgNmolL": 78.0,
    "observedHematocritPct": 41.5,
    "clinicalNotes": "Fasting morning venipuncture; no injection-site erythema."
  }
  ```
* **Response Status**: `201 Created` (`DepotAssayObservationResponse`)
* **Errors**: `400 Bad Request` (invalid day or biomarker bounds), `401 Unauthorized`, `403 Forbidden`, `404 Not Found`.

### `GET /api/depots/{depotId}/assays`
Retrieves all chronological longitudinal serum hormone assay observations for a depot formulation, decrypting clinical notes for authorized viewers.

* **Method**: `GET`
* **Role Requirement**: `Administrator`, `Researcher` with subject access, or self `Patient`
* **Response Status**: `200 OK` (`IReadOnlyList<DepotAssayObservationResponse>`)
* **Errors**: `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found`.

### `POST /api/depots/{depotId}/calibrate`
Assimilates all recorded serum assays for a depot into the deterministic regularized weighted least-squares (WLS) Bayesian calibration engine (`IDepotCalibrationService`), evaluates clinical safety guardrails, persists a calibration snapshot (`weaver_depot_calibration_snapshots`), and logs a `DEPOT_CALIBRATION_RUN` audit record.

* **Method**: `POST`
* **Role Requirement**: `Administrator` or `Researcher` with active subject access
* **Response Status**: `200 OK` (`DepotCalibrationResponse` with `inferredClearanceMultiplier`, `inferredDailyErosionRatePercent`, `residualRmse`, `adjustedRedoseDay`, `recommendedNextMassMg`, `recommendedNextErosionRatePercent`, `overallSafetyStatus`, `alerts`, and `recalibratedTrajectory`)
* **Errors**: `400 Bad Request` (no assays recorded yet), `401 Unauthorized`, `403 Forbidden`, `404 Not Found`.

### `GET /api/depots/{depotId}/calibrations/latest`
Retrieves the latest persisted adaptive Bayesian calibration snapshot, evaluated clinical safety alerts, and recalibrated 180-day trajectory for a depot formulation.

* **Method**: `GET`
* **Role Requirement**: `Administrator`, `Researcher` with subject access, or self `Patient`
* **Response Status**: `200 OK` (`DepotCalibrationResponse`)
* **Errors**: `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found` (unknown depot or no calibration snapshot computed yet).

### `POST /api/depots/{depotId}/simulate-multiyear`
Executes and persists a 1-to-10-year coupled hydrogel-to-epigenetic endocrine durability forecast (`IMultiYearHomeostasisService`), evaluating Day 90–180 handoff continuity, quiescent vs. proliferating DNMT1 methylation maintenance, annual checkpoints (`weaver_multiyear_homeostasis_checkpoints`), and FDA 21 CFR Part 11 audit trail (`DEPOT_MULTIYEAR_SIMULATION_RUN`).

* **Method**: `POST`
* **Role Requirement**: `Administrator` or `Researcher` with active subject access
* **Request Body (`SimulateMultiYearHomeostasisRequest`, JSON)**:
  * `circuitId` (optional `string`): Patient-owned epigenetic toggle circuit ID to couple into endogenous drive (must belong to the same `patientId` as the depot).
  * `horizonYears` (`integer`, default `10`, range `1–10`): Longitudinal horizon in years (`365–3650` discrete daily RK4 steps).
  * `mitoticFidelityRate` (`double`, default `0.9985`, range `0.90–0.9999`): Per-division DNMT1 maintenance methylation fidelity.
  * `transducedProgenitorFraction` (`double`, default `0.85`, range `0.10–1.0`): Initial transduced steroidogenic progenitor cell fraction.
  * `quiescentStemCellFraction` (`double`, default `0.35`, range `0.0–0.95`): Slow-cycling quiescent stem cell pool fraction within the target niche.
  * `tissueDivisionIntervalDays` (`double`, default `45.0`, range `7.0–365.0`): Mean proliferating cell-division interval in days.
  * `clearanceMultiplier` (`double`, default `1.0`, range `0.1–5.0`): Pharmacogenomic systemic clearance multiplier.
  * `promoterReinforcementStrength` (`double`, default `1.0`, range `0.0–2.0`): Cooperative reader-writer chromatin self-reinforcement strength.
* **Response Status**: `201 Created` (`Location: /api/depots/{depotId}/multiyear-forecasts/{runId}`, body: `MultiYearHomeostasisForecastReport` containing `projectedTenYearTtrPercent`, `handoffWindowTtrPercent`, `handoffTroughDropDetected`, `finalMethylatedProgenitorFraction`, `washoutOnsetYear`, `durabilityStatus` [`PermanentHomeostasisVerified` | `MitoticDriftAdvisory`], `mitoticDriftAlert`, `requiresBoosterDose`, `recommendedIntervention`, `annualCheckpoints`, and `trajectorySamples`)
* **Errors**: `400 Bad Request` (invalid kinetic bounds, unknown linked circuit, or cross-patient circuit mismatch), `401 Unauthorized`, `403 Forbidden`, `404 Not Found` (unknown `depotId`).

### `GET /api/depots/{depotId}/multiyear-forecasts`
Lists all persisted multi-year permanent homeostasis durability forecasts for a depot formulation in newest-first chronological order, reconstructing representative trajectory samples and annual checkpoints.

* **Method**: `GET`
* **Role Requirement**: `Administrator`, `Researcher` with subject access, or self `Patient`
* **Response Status**: `200 OK` (`MultiYearHomeostasisForecastReport[]`)
* **Errors**: `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found` (unknown `depotId`).

### `GET /api/depots/{depotId}/multiyear-forecasts/latest`
Retrieves the most recent persisted multi-year permanent homeostasis forecast and mitotic drift alert state for a depot formulation, powering the native desktop/mobile summary cards and tray advisory notifications.

* **Method**: `GET`
* **Role Requirement**: `Administrator`, `Researcher` with subject access, or self `Patient`
* **Response Status**: `200 OK` (`MultiYearHomeostasisForecastReport`)
* **Errors**: `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found` (unknown `depotId` or no multi-year forecast simulated yet).

---

## 10. Post-Quantum Cryptography & Regulatory Compliance

### `GET /api/compliance/status`
Returns active lattice cryptography ciphers (NIST FIPS 203 ML-KEM-768, FIPS 204 ML-DSA-65) and regulatory compliance posture.

* **Method**: `GET`
* **Response Status**: `200 OK`
* **Response Payload (JSON)**:
  ```json
  {
    "encryptionAtRestAlgorithm": "ML-KEM-768 + AES-256-GCM (NIST FIPS 203)",
    "auditSignatureAlgorithm": "ML-DSA-65 (NIST FIPS 204)",
    "isEncryptionAtRestActive": true,
    "isAuditLedgerIntact": true,
    "auditRecordCount": 42,
    "hipaaSafeHarborEnforced": true,
    "gdprArticle9And17Active": true,
    "ginaNonDiscriminationVerified": true,
    "totalSubjectsRegistered": 5,
    "cryptoShreddedSubjectCount": 1,
    "overallStatus": "Compliant",
    "generatedAtUtc": "2026-10-20T22:30:00.000Z"
  }
  ```

---

### `GET /api/compliance/audit-ledger`
Retrieves FDA 21 CFR Part 11 cryptographic hash-chained audit events.

* **Method**: `GET`
* **Query Parameters**: `limit` (optional integer, default 100, clamped 1-1000)
* **Response Status**: `200 OK`

---

### `GET /api/compliance/verify-ledger`
Executes mathematical SHA-384 hash-chain dependency and ML-DSA-65 signature verification across the entire audit ledger.

* **Method**: `GET`
* **Response Status**: `200 OK`
* **Response Payload**:
  ```json
  {
    "isValid": true,
    "totalRecordsVerified": 42,
    "message": "All 42 audit records verified cleanly with valid SHA-384 hashes and ML-DSA-65 signatures.",
    "firstViolationSequence": null
  }
  ```

---

### `POST /api/compliance/de-identify`
Sanitizes raw patient and clinical FASTA headers pursuant to HIPAA Safe Harbor (§ 164.514) and enforces GDPR Article 9 & GINA purpose limitation consent.

* **Method**: `POST`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload**:
  ```json
  {
    "patientIdentifier": "Jane Doe (Hospital-MRN-98432)",
    "rawData": ">Patient: Jane Doe, MRN: 98432\nATGCGATCGATCGATC",
    "gdprConsentConfirmed": true,
    "ginaPurposeLimited": true
  }
  ```
* **Response Status**: `200 OK`
* **Response Payload**:
  ```json
  {
    "pseudonymSubjectId": "sub_a1b2c3d4e5f67890",
    "sanitizedData": ">Patient: sub_a1b2c3d4e5f67890, MRN: [DE-IDENTIFIED-MRN]\nATGCGATCGATCGATC",
    "strippedIdentifiers": ["Jane Doe", "MRN: 98432"],
    "gdprConsentConfirmed": true,
    "ginaSafeguardVerified": true
  }
  ```

---

### `POST /api/compliance/crypto-shred`
Permanently destroys a subject's private ML-KEM-768 decryption key pursuant to GDPR Article 17 ("Right to Erasure").

* **Method**: `POST`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload**:
  ```json
  {
    "subjectId": "sub_a1b2c3d4e5f67890",
    "operatorId": "DATA_PROTECTION_OFFICER"
  }
  ```
* **Response Status**: `200 OK`
* **Response Payload**:
  ```json
  {
    "subjectId": "sub_a1b2c3d4e5f67890",
    "shredded": true,
    "message": "Subject sub_a1b2c3d4e5f67890 ML-KEM-768 private key zeroized pursuant to GDPR Article 17."
  }
  ```

---

### `POST /api/compliance/encrypt-record`
Encrypts health or endocrine records using the subject's post-quantum ML-KEM-768 public key with AES-256-GCM bulk encryption.

* **Method**: `POST`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload**:
  ```json
  {
    "subjectId": "sub_a1b2c3d4e5f67890",
    "recordPayload": {
      "regimen": "FemaleToMale",
      "targetTestosteroneNmolL": 20.0
    }
  }
  ```
* **Response Status**: `200 OK`

---

### `POST /api/compliance/decrypt-record`
Decrypts an authenticated post-quantum envelope using the subject's private ML-KEM-768 key.

* **Method**: `POST`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload**:
  ```json
  {
    "subjectId": "sub_a1b2c3d4e5f67890",
    "envelope": {
      "algorithm": "ML-KEM-768+AES-256-GCM",
      "keyId": "sub_a1b2c3d4e5f67890",
      "encapsulatedKeyBase64": "...",
      "initializationVectorBase64": "...",
      "authenticationTagBase64": "...",
      "ciphertextBase64": "...",
      "createdAtUtc": "2026-10-20T22:35:00.000Z"
    }
  }
  ```
* **Response Status**: `200 OK`

---

### `POST /api/compliance/dossiers/{patientId}/compile`
Compiles an immutable, HIPAA Safe Harbor pseudonymized FDA IND (`21 CFR 312`) or EMA IMPD submission dossier bundle (`SignedRegulatoryDossierBundle`), evaluates all 10 fail-closed readiness gates (`CMC_DNA_BLUEPRINT`, `CMC_LOT_COA`, `CMC_REVERSAL_ANTIDOTE`, `CMC_COLD_CHAIN_CUSTODY`, `QSP_PHARMACOGENOMICS`, `QSP_DEPOT_180D`, `QSP_EPIGENETIC_CIRCUIT`, `QSP_MULTIYEAR_HOMEOSTASIS`, `COMP_PHARMACOVIGILANCE`, `COMP_AUDIT_LEDGER`), signs canonical JSON with **ML-DSA-65**, encrypts the archival payload at rest via **AES-256-GCM** into `weaver_regulatory_dossiers` (`Migration024_RegulatoryDossierArchives`), and emits a `COMPLIANCE_IND_DOSSIER_COMPILE` 21 CFR Part 11 audit event.

* **Method**: `POST`
* **Role & Transport Gating**: `Administrator` or cohort-authorized `Researcher` over authenticated `Api` / `ApiWeb` transport (`Patient` accounts forbidden).
* **Request Payload (JSON)** — `CompileRegulatoryDossierRequest`:
  ```json
  {
    "submissionFramework": "FdaInd",
    "lotId": "lot_20261124_001",
    "depotId": "depot_20261124_001",
    "circuitId": "circ_20261124_001",
    "sponsorName": "NanoWeaver Sovereign Clinical Consortium",
    "clinicalTrialSiteCode": "ZURICH-04"
  }
  ```
* **Response Status**: `201 Created` (`SignedRegulatoryDossierBundle`) or `400 Bad Request` / `403 Forbidden`.

---

### `GET /api/compliance/dossiers/{patientId}`
Lists compiled FDA IND / EMA IMPD dossier archive summaries (`RegulatoryDossierSummary`) for the target patient ordered newest first, enforcing cohort and self-access scoping while redacting operator attribution fields (`[REDACTED]`, `IsRedactedForPatient = true`) for `Patient` callers.

* **Method**: `GET`
* **Role & Transport Gating**: `Administrator`, cohort-authorized `Researcher`, or `Patient` self (`Api` / `ApiWeb`).
* **Response Status**: `200 OK` (`IReadOnlyList<RegulatoryDossierSummary>`) or `403 Forbidden`.

---

### `GET /api/compliance/dossiers/{dossierId}/download`
Decrypts and streams the persisted **ML-DSA-65** signed `SignedRegulatoryDossierBundle` archive (`weaver_regulatory_dossiers`) matching `dossierId` after authorizing patient/cohort ownership.

* **Method**: `GET`
* **Role & Transport Gating**: `Administrator`, cohort-authorized `Researcher`, or `Patient` self (`Api` / `ApiWeb`).
* **Response Status**: `200 OK` (`SignedRegulatoryDossierBundle`), `403 Forbidden`, or `404 Not Found`.

---

### `POST /api/compliance/dossiers/verify`
Executes fail-closed cross-node SHA-256 canonical digest reconstruction and NIST FIPS 204 **ML-DSA-65** verification (`VerifyRegulatoryDossierRequest`) against the local node key and active federated peer keys in `weaver_peer_keys` (`LocalNode`, `TrustedPeer`, `RevokedSigner`, `UntrustedSigner`, or `InvalidSignature`), recording `COMPLIANCE_IND_DOSSIER_VERIFY` in `weaver_audit_ledger`.

* **Method**: `POST`
* **Role & Transport Gating**: Authenticated `Administrator`, `Researcher`, or `Patient` over `Api` / `ApiWeb` transport.
* **Response Status**: `200 OK` (`RegulatoryDossierVerificationReport`) or `400 Bad Request`.

---

### `POST /api/datasets/export-encrypted`
Exports an authenticated `.enc.tar.gz` trajectory bundle encrypted with ML-KEM-768 + AES-256-GCM and signed with ML-DSA-65.

* **Method**: `POST`
* **Role Requirement**: `Administrator` or `Researcher`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload (JSON)** — `ExportEncryptedDatasetRequest`:
  ```json
  {
    "trajectoryFileName": "dna_nanotube_sample.xyz",
    "subjectId": "sub_a1b2c3d4e5f67890",
    "exportDirectory": "simulations/exports"
  }
  ```
* **Response Status**: `200 OK`
* **Response Payload (JSON)**:
  ```json
  {
    "bundle_path": "dna_nanotube_sample.enc.tar.gz",
    "algorithm": "ML-KEM-768+AES-256-GCM",
    "subject_id": "sub_a1b2c3d4e5f67890",
    "message": "Encrypted dataset bundle packaged and signed with ML-DSA-65."
  }
  ```
* **Errors**: `400 Bad Request` if `trajectoryFileName` is missing or invalid; `404 Not Found` if file does not exist.

---

## 11. Authentication & Sovereign User Management Endpoints

The authentication subsystem provides public-key challenge-response authentication, role authorization (`Administrator`, `Researcher`, `Patient`), transport access boundaries (`Api`, `Web`, `ApiWeb`), and master setup locking.

### `GET /api/setup/status`
Checks whether initial master Administrator setup is required on this node.

* **Method**: `GET`
* **Response Status**: `200 OK`
* **Response Payload (JSON)** — `SetupStatusResponse`:
  ```json
  {
    "setupRequired": false
  }
  ```

---

### `POST /api/setup/initialize`
Initializes the master Administrator identity. Permanently locked once an Administrator account exists.

* **Method**: `POST`
* **Request Payload (JSON)** — `InitialSetupRequest`:
  ```json
  {
    "adminUsername": "admin_primary",
    "publicKeyBase64": "MC4CAQAwBQYDK2VwBCIEIA==",
    "algorithm": "Ed25519",
    "accessGate": "ApiWeb"
  }
  ```
* **Response Status**: `200 OK` — returns an `AuthTokenResponse` carrying the initial Bearer token.
* **Errors**: `400 Bad Request` when `adminUsername` or `publicKeyBase64` is missing or blank.

---

> [!NOTE]
> Keypair generation (`POST /api/setup/generate-keypair`) has been deprecated and removed. Ed25519 and ML-DSA-65 asymmetric keypairs are generated 100% client-side in WebCrypto / BouncyCastle so private keys never touch the server.

---

### `POST /api/auth/challenge`
Generates a cryptographically random, ephemeral 256-bit challenge for public key authentication.

* **Method**: `POST`
* **Request Payload (JSON)**:
  ```json
  {
    "username": "lead_researcher"
  }
  ```
* **Response Status**: `200 OK`
* **Response Payload (JSON)**:
  ```json
  {
    "challengeId": "ch_7a8b9c0d1e2f3456",
    "challengeBase64": "vj08kQW9fE+3K...==",
    "algorithm": "Ed25519",
    "expiresAtUtc": "2026-10-21T13:35:00.000Z"
  }
  ```

---

### `POST /api/auth/token`
Verifies the cryptographic signature over the challenge and issues an authenticated Bearer token. This completes proof of possession without the private key ever leaving the client.

* **Method**: `POST`
* **Request Payload (JSON)** — `TokenExchangeRequest`:
  ```json
  {
    "username": "lead_researcher",
    "challengeId": "ch_7a8b9c0d1e2f3456",
    "signatureBase64": "MEQCID...=="
  }
  ```
* **Response Status**: `200 OK` — `AuthTokenResponse`:
  ```json
  {
    "token": "eyJ1c2VybmFtZSI6...",
    "tokenType": "Bearer",
    "expiresInSeconds": 28800,
    "user": { "username": "lead_researcher", "role": "Researcher" }
  }
  ```
* **Errors**: `400 Bad Request` when `username`, `challengeId` or `signatureBase64` is missing; `401 Unauthorized` when the signature does not verify.

---

### `POST /api/auth/web-token`
Exchanges a digitally signed challenge nonce for an authenticated browser session and an `HttpOnly` `weaver_session` cookie. Operates on the web transport boundary (`isWebRequest: true`), enforcing same-origin or configured public origin validation.

* **Method**: `POST`
* **Request Payload (JSON)** — `TokenExchangeRequest`:
  ```json
  {
    "username": "lead_researcher",
    "challengeId": "chal_1234567890abcdef",
    "signatureBase64": "c2lnbmF0dXJlX2J5dGVzX2Jhc2U2NA=="
  }
  ```
* **Response Status**: `200 OK` — `AuthTokenResponse`, and sets the `weaver_session` cookie (`HttpOnly; SameSite=Strict; Secure`).
  ```json
  {
    "token": "eyJ1c2VybmFtZSI6...",
    "tokenType": "Bearer",
    "expiresInSeconds": 28800,
    "user": { "username": "lead_researcher", "role": "Researcher", "accessGate": "ApiWeb" }
  }
  ```
* **Errors**: `400 Bad Request` when required fields are missing; `401 Unauthorized` on challenge/signature mismatch or access-gating violation; `403 Forbidden` on origin mismatch.

---

### `GET /api/auth/me`
Returns the identity, role and access gate of the currently authenticated caller.

* **Method**: `GET`
* **Authentication**: Bearer token or `weaver_session` cookie.
* **Response Status**: `200 OK` — the `UserAccount` for the caller.
* **Errors**: `401 Unauthorized` when no authenticated identity is attached to the request.

---

### `POST /api/auth/logout`
Terminates the interactive session by clearing the `weaver_session` cookie and revoking the active session token in `IServerSessionActivityTracker`. Both browser sign-out controls revoke the token issued to that circuit and clear the tab’s stored session. The server expires the HttpOnly cookie when it belongs to the session being ended. Other independently issued sessions remain active.

* **Method**: `POST`
* **Response Status**: `200 OK`
  ```json
  {
    "message": "Successfully signed out."
  }
  ```

---

### `GET /api/users`
Retrieves all registered user accounts. Requires Administrator role.

* **Method**: `GET`
* **Response Status**: `200 OK`
* **Response Payload (JSON)**:
  ```json
  [
    {
      "username": "admin_primary",
      "role": "Administrator",
      "accessGate": "ApiWeb",
      "algorithm": "Ed25519",
      "publicKeyBase64": "MC4CAQAwBQYDK2VwBCIEIA==",
      "isActive": true,
      "createdAtUtc": "2026-10-21T08:30:00.000Z",
      "lastLoginUtc": "2026-10-21T13:05:00.000Z"
    }
  ]
  ```

---

### `POST /api/users`
Creates a new user account with specified role and access gate. Requires Administrator role.

* **Method**: `POST`
* **Request Payload (JSON)**:
  ```json
  {
    "username": "patient_0042",
    "role": "Patient",
    "accessGate": "Web",
    "algorithm": "Ed25519",
    "publicKeyPemOrBase64": "-----BEGIN PUBLIC KEY-----\nMFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAE...\n-----END PUBLIC KEY-----"
  }
  ```
* **Response Status**: `201 Created`

---

> [!NOTE]
> Keypair generation (`POST /api/users/generate-keypair`) has been deprecated and removed. Ed25519 and ML-DSA-65 asymmetric keypairs are generated 100% client-side in WebCrypto / BouncyCastle so private keys never touch the server.

---

### `DELETE /api/users/{username}`
Revokes and deactivates a user account. Master Administrator cannot be deleted.

* **Method**: `DELETE`
* **Response Status**: `200 OK`

---

## 12. Patient Clinical Records: Digitized DNA, Imports & Results

These endpoints associate digitized DNA designs, dataset imports and clinical results with an individual patient account.

### Access Control

Routes under `/api/patients/{username}/...` are gated by `Program.cs` as follows:

| Route family | Administrator | Researcher | Patient (own record) | Other authenticated user |
| :--- | :---: | :---: | :---: | :---: |
| `{username}/dna` | Full | Full | Own only | `403 Forbidden` |
| `{username}/imports` | Full | Full | Own only | `403 Forbidden` |
| `{username}/results` | Full | Full | Own only | `403 Forbidden` |

A `Patient` acting on their own `username` is always permitted; any other non-Administrator target returns `403 Forbidden`.

---

### `GET /api/patients/{username}/dna`
Lists every digitized DNA origami record belonging to the patient.

* **Method**: `GET`
* **Response Status**: `200 OK` — array of `PatientDigitalDnaRecord`.

---

### `POST /api/patients/{username}/dna`
Stores a new digitized DNA origami design against the patient.

* **Method**: `POST`
* **Request Payload (JSON)** — `CreatePatientDnaRequest`:
  ```json
  {
    "title": "FtM Aptamer-Gated Testosterone Carrier",
    "regimen": "FtM",
    "targetTissue": "Hepatic",
    "activeLigand": "Testosterone Cypionate",
    "nanocarrierGeometry": "Nanotube",
    "targetAptamerKdNm": 12.5,
    "scaffoldFasta": ">scaffold\nATGCATGCATGC",
    "notes": "Second iteration, tightened aptamer affinity."
  }
  ```
  All fields are optional; `targetAptamerKdNm` is a dissociation constant in nM.
* **Response Status**: `200 OK` — the persisted `PatientDigitalDnaRecord`.

---

### `GET /api/patients/{username}/dna/{id}`
Retrieves a single digitized DNA record by identifier.

* **Method**: `GET`
* **Response Status**: `200 OK` — `PatientDigitalDnaRecord`.
* **Errors**: `404 Not Found` when the identifier does not belong to that patient.

---

### `DELETE /api/patients/{username}/dna/{id}`
Permanently removes a digitized DNA record.

* **Method**: `DELETE`
* **Response Status**: `200 OK`
* **Errors**: `404 Not Found` when the identifier does not belong to that patient.

---

### `GET /api/patients/{username}/imports`
Lists dataset import events recorded against the patient.

* **Method**: `GET`
* **Response Status**: `200 OK` — array of `PatientDnaImportRecord`.

---

### `POST /api/patients/{username}/imports`
Registers a dataset import (for example a FASTA upload) against the patient.

* **Method**: `POST`
* **Request Payload (JSON)** — `CreatePatientImportRequest`:
  ```json
  {
    "importType": "FASTA",
    "status": "Pending",
    "metadataJson": "{\"sourceFile\":\"patient_scaffold.fasta\"}",
    "autoAnalyze": true
  }
  ```
  `importType` defaults to `FASTA` and `autoAnalyze` defaults to `true`.
* **Response Status**: `200 OK` — the persisted `PatientDnaImportRecord`.

---

### `GET /api/patients/{username}/imports/{id}`
Retrieves a single import record by identifier.

* **Method**: `GET`
* **Response Status**: `200 OK` — `PatientDnaImportRecord`.
* **Errors**: `404 Not Found`.

---

### `DELETE /api/patients/{username}/imports/{id}`
Removes an import record.

* **Method**: `DELETE`
* **Response Status**: `200 OK`
* **Errors**: `404 Not Found`.

---

### `GET /api/patients/{username}/results`
Lists clinical and simulation results recorded for the patient.

* **Method**: `GET`
* **Response Status**: `200 OK` — array of `PatientResultRecord`.

---

### `POST /api/patients/{username}/results`
Records a clinical or in-silico result, optionally linked to a DNA record or an import.

* **Method**: `POST`
* **Request Payload (JSON)** — `CreatePatientResultRequest`:
  ```json
  {
    "dnaRecordId": "a1b2c3d4e5f60718",
    "importId": null,
    "status": "Complete",
    "metricsJson": "{\"serumHalfLifeHours\":34.2}"
  }
  ```
  `status` defaults to `Complete`.
* **Response Status**: `200 OK` — the persisted `PatientResultRecord`.

---

### `GET /api/patients/{username}/results/{id}`
Retrieves a single result record by identifier.

* **Method**: `GET`
* **Response Status**: `200 OK` — `PatientResultRecord`.
* **Errors**: `404 Not Found`.

---

### `DELETE /api/patients/{username}/results/{id}`
Removes a result record.

* **Method**: `DELETE`
* **Response Status**: `200 OK`
* **Errors**: `404 Not Found`.

---

### `GET /api/patient/dna`
Generates an on-demand digital DNA payload from fabrication parameters, without persisting it. Note the singular `patient` segment: this is a stateless generator, not a stored-record route, and is therefore not gated by the `/api/patients` self-service rules above.

* **Method**: `GET`
* **Query Parameters**:

| Parameter | Type | Description |
| :--- | :--- | :--- |
| `patientId` | string | Optional pseudonymous subject identifier. |
| `regimen` | enum | `FtM` or `MtF`. |
| `geometry` | string | Nanocarrier geometry, for example `Nanotube`. |
| `targetKd` | number | Target aptamer dissociation constant in nM. |

* **Response Status**: `200 OK` — a `PatientDigitalDnaPackage`.

---

## 13. User Profile & Patient Demographic Directory

Profile, address and contact records for a user account. These carry personal data and are therefore gated strictly to the account owner or an Administrator.

### Access Control

| Route family | Administrator | Self | Any other user (incl. Researcher) |
| :--- | :---: | :---: | :---: |
| `{username}/profile` | Full | Full | `403 Forbidden` |
| `{username}/addresses` | Full | Full | `403 Forbidden` |
| `{username}/contacts` | Full | Full | `403 Forbidden` |

Unlike the clinical record routes in section 12, the `Researcher` role has **no** implicit access to demographic data.

---

### `GET /api/users/{username}/profile`
Retrieves the demographic and clinical profile for the account.

* **Method**: `GET`
* **Response Status**: `200 OK` — `UserProfile`:
  ```json
  {
    "username": "patient_one",
    "firstName": "Ada",
    "lastName": "Lovelace",
    "preferredName": "Ada",
    "emailAddress": "ada@example.org",
    "phoneNumber": "+1-555-0100",
    "dateOfBirth": "1990-12-10",
    "regimen": "MtF",
    "genderAssignedAtBirth": "Male",
    "pronouns": ["she", "her"],
    "emergencyMedicalNotes": "Anticoagulant therapy.",
    "bio": "Participating in the sovereign HRT study.",
    "languagePreference": "en-US",
    "createdAtUtc": "2026-10-21T08:30:00.000Z",
    "updatedAtUtc": "2026-10-21T13:05:00.000Z"
  }
  ```
* **Errors**: `403 Forbidden` when the caller is neither the account owner nor an Administrator.

---

### `PUT /api/users/{username}/profile`
Creates or replaces the profile for the account.

* **Method**: `PUT`
* **Request Payload (JSON)**: a `UserProfile` document as shown above. Sensitive fields are encrypted at rest by `ProfileDataProtector`.
* **Response Status**: `200 OK` — the stored `UserProfile`.
* **Errors**: `403 Forbidden`.

---

### `GET /api/users/{username}/addresses`
Lists postal addresses for the account.

* **Method**: `GET`
* **Response Status**: `200 OK` — array of `PatientAddress`.

---

### `POST /api/users/{username}/addresses`
Adds a postal address to the account.

* **Method**: `POST`
* **Request Payload (JSON)** — `PatientAddress`:
  ```json
  {
    "addressType": "Primary",
    "city": "Reykjavik",
    "stateOrProvince": "Capital Region",
    "postalCode": "101",
    "country": "Iceland",
    "isPrimary": true
  }
  ```
* **Response Status**: `200 OK` — the stored `PatientAddress`, including its generated `id`.

---

### `DELETE /api/users/{username}/addresses/{id}`
Removes a postal address.

* **Method**: `DELETE`
* **Response Status**: `200 OK`
* **Errors**: `404 Not Found`.

---

### `GET /api/users/{username}/contacts`
Lists emergency and next-of-kin contacts for the account.

* **Method**: `GET`
* **Response Status**: `200 OK` — array of `PatientContact`.

---

### `POST /api/users/{username}/contacts`
Adds an emergency contact to the account.

* **Method**: `POST`
* **Request Payload (JSON)** — `PatientContact`:
  ```json
  {
    "contactName": "Grace Hopper",
    "relationship": "Partner",
    "phoneNumber": "+1-555-0199",
    "emailAddress": "grace@example.org",
    "priorityOrder": 1,
    "canDiscussMedicalInfo": true,
    "notes": "Primary escalation contact."
  }
  ```
  `canDiscussMedicalInfo` defaults to `false` and must be set explicitly to authorize clinical disclosure.
* **Response Status**: `200 OK` — the stored `PatientContact`, including its generated `id`.

---

### `DELETE /api/users/{username}/contacts/{id}`
Removes an emergency contact.

* **Method**: `DELETE`
* **Response Status**: `200 OK`
* **Errors**: `404 Not Found`.

---

## 14. Secure Exception Handling & RFC 7807 ProblemDetails

All API error responses conform to **RFC 7807** Problem Details specifications with guaranteed zero-sensitive-data disclosure.

### Content Negotiation
Clients receive errors in either JSON or XML:
* `Accept: application/problem+json` (or `application/json`)
* `Accept: application/problem+xml` (or `application/xml`)

### Example RFC 7807 Error Payloads

<!-- tabs:start -->
#### **JSON (`application/problem+json`)**
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Not Found",
  "status": 404,
  "detail": "Trajectory dataset 'missing_file.xyz' not found in incoming queue.",
  "instance": "/api/trajectories/missing_file.xyz",
  "traceId": "00-a1b2c3d4e5f67890-123456789abcdef0-00",
  "timestamp": "2026-10-21T13:30:00.000Z"
}
```

#### **XML (`application/problem+xml`)**
```xml
<?xml version="1.0" encoding="utf-8"?>
<ProblemDetails>
  <Type>https://tools.ietf.org/html/rfc9110#section-15.5.5</Type>
  <Title>Not Found</Title>
  <Status>404</Status>
  <Detail>Trajectory dataset 'missing_file.xyz' not found in incoming queue.</Detail>
  <Instance>/api/trajectories/missing_file.xyz</Instance>
  <TraceId>00-a1b2c3d4e5f67890-123456789abcdef0-00</TraceId>
  <Timestamp>2026-10-21T13:30:00.000Z</Timestamp>
</ProblemDetails>
```
<!-- tabs:end -->

### Security Sanitization Guarantees
* **Path Masking**: System paths are replaced with `[REDACTED_PATH]`.
* **Password Stripping**: Connection string passwords and sensitive query parameters are masked as `[REDACTED]`.
* **Private Key Redaction**: PEM private keys are converted to `[REDACTED_KEY]`.
* **Internal Server Errors (500)**: Masked behind generic descriptions and correlation trace IDs, preventing database stack traces or SQL fragments from leaking.

---

## 15. Subject Access & Cohort Management Endpoints

The subject access subsystem provides fine-grained authorization, direct patient access delegation, and research cohort management.

### `GET /api/subject-access/grants`
Lists active direct subject access grants. Only accessible to Administrators.

* **Method**: `GET`
* **Query Parameters**:
  * `researcher` (optional): Filter grants by researcher username.
  * `subject` (optional): Filter grants by subject username.
* **Response Status**: `200 OK` — array of `SubjectGrant`.

---

### `POST /api/subject-access/grants`
Grants a researcher access to a subject/patient. Administrator only.

* **Method**: `POST`
* **Request Payload (JSON)**:
  ```json
  {
    "researcherUsername": "dr_watson",
    "subjectUsername": "patient_sovereign_01",
    "accessLevel": 2,
    "notes": "IRB Protocol 2026-HRT-04"
  }
  ```
* **Response Status**: `201 Created` — the persisted `SubjectGrant`.
* **Errors**: `400 Bad Request`, `404 Not Found`.

---

### `DELETE /api/subject-access/grants/{researcherUsername}/{subjectUsername}`
Revokes direct subject access. Administrator only.

* **Method**: `DELETE`
* **Response Status**: `200 OK`.
* **Errors**: `404 Not Found`.

---

### `GET /api/subject-access/my-subjects`
Lists subjects accessible to the authenticated researcher or administrator.

* **Method**: `GET`
* **Response Status**: `200 OK` — array of `AccessibleSubjectItem`:
  ```json
  [
    {
      "subjectUsername": "patient_sovereign_01",
      "effectiveLevel": 2,
      "grantedVia": "CohortGroup"
    }
  ]
  ```

---

### `GET /api/subject-groups`
Lists cohort groups accessible to the caller. Administrators see all groups; Researchers see created and granted cohorts.

* **Method**: `GET`
* **Response Status**: `200 OK` — array of `SubjectGroup`.

---

### `POST /api/subject-groups`
Creates a new research cohort group. Researchers may only enroll subjects they have authorized access to.

* **Method**: `POST`
* **Request Payload (JSON)**:
  ```json
  {
    "name": "MtF Micro-Dosing Cohort 2026",
    "description": "Controlled nanocarrier delivery study",
    "subjectUsernames": ["patient_001", "patient_002"]
  }
  ```
* **Response Status**: `201 Created` — the created `SubjectGroup`.
* **Errors**: `400 Bad Request`, `403 Forbidden` (if researcher attempts to enroll inaccessible subjects).

---

### `GET /api/subject-groups/{groupId}`
Retrieves cohort group details. Accessible to administrators, group creator, and granted researchers.

* **Method**: `GET`
* **Response Status**: `200 OK` — `SubjectGroup`.
* **Errors**: `403 Forbidden`, `404 Not Found`.

---

### `PUT /api/subject-groups/{groupId}`
Updates a cohort group name and description. Authorized for administrators and group creator.

* **Method**: `PUT`
* **Request Payload (JSON)**:
  ```json
  {
    "name": "MtF Extended Trial Cohort 2026",
    "description": "Updated protocol parameters"
  }
  ```
* **Response Status**: `200 OK` — `SubjectGroup`.
* **Errors**: `400 Bad Request`, `403 Forbidden`, `404 Not Found`.

---

### `DELETE /api/subject-groups/{groupId}`
Deletes a cohort group and cascades member and grant deletions. Authorized for administrators and group creator.

* **Method**: `DELETE`
* **Response Status**: `200 OK`.
* **Errors**: `403 Forbidden`, `404 Not Found`.

---

### `GET /api/subject-groups/{groupId}/members`
Lists all enrolled subject usernames for a cohort group.

* **Method**: `GET`
* **Response Status**: `200 OK` — array of string usernames.

---

### `POST /api/subject-groups/{groupId}/members`
Enrolls a subject into a cohort group. Authorized for administrators and group creator.

* **Method**: `POST`
* **Request Payload (JSON)**:
  ```json
  {
    "subjectUsername": "patient_003"
  }
  ```
* **Response Status**: `200 OK`.
* **Errors**: `400 Bad Request`, `403 Forbidden`, `404 Not Found`.

---

### `DELETE /api/subject-groups/{groupId}/members/{subjectUsername}`
Removes an enrolled subject from a cohort group. Authorized for administrators and group creator.

* **Method**: `DELETE`
* **Response Status**: `200 OK`.
* **Errors**: `403 Forbidden`, `404 Not Found`.

---

### `GET /api/subject-groups/{groupId}/grants`
Lists researcher access grants allocated over the cohort group. Administrator only.

* **Method**: `GET`
* **Response Status**: `200 OK` — array of `SubjectGroupGrant`.

---

### `POST /api/subject-groups/{groupId}/grants`
Grants a researcher access to all subjects enrolled in a cohort group. Administrator only.

* **Method**: `POST`
* **Request Payload (JSON)**:
  ```json
  {
    "researcherUsername": "dr_watson",
    "accessLevel": 2,
    "notes": "Cohort oversight grant"
  }
  ```
* **Response Status**: `201 Created` — `SubjectGroupGrant`.
* **Errors**: `400 Bad Request`, `403 Forbidden`, `404 Not Found`.

---

### `DELETE /api/subject-groups/{groupId}/grants/{researcherUsername}`
Revokes researcher access from a cohort group. Administrator only.

* **Method**: `DELETE`
* **Response Status**: `200 OK`.
* **Errors**: `403 Forbidden`, `404 Not Found`.

---

### `GET /api/federation/peers`
Lists all active P2P swarm federation peers registered in the `IPeerKeyRegistry`.

* **Method**: `GET`
* **Response Status**: `200 OK` — array of peer node descriptors (`PeerNodeDescriptor`).

---

### `POST /api/federation/manifests/build`
Builds a signed `TrajectoryFederationManifest` for a local trajectory file. The caller supplies the filename. The publishing node computes the chunk Merkle tree and signs it with its persisted identity.

* **Method**: `POST`
* **Role Requirement**: `Administrator` or `Researcher`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload (JSON)** — `FederationBuildManifestRequest`:
  ```json
  {
    "trajectoryFileName": "dna_nanotube_sample.xyz"
  }
  ```
* **Response Status**: `200 OK` — `TrajectoryFederationManifest`.
* **Errors**: `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found`.

---

### `POST /api/federation/manifests/verify`
Verifies a foreign dataset federation manifest signature and chunk hashes against trusted peer laboratories in `IPeerKeyRegistry`.

* **Method**: `POST`
* **Role Requirement**: `Administrator` or `Researcher`
* **Request Headers**: `Content-Type: application/json`
* **Request Payload (JSON)** — `TrajectoryFederationManifest`.
* **Response Status**: `200 OK` — `FederationVerifyManifestResponse`:
  ```json
  {
    "isValid": true,
    "trajectoryId": "dna_nanotube_sample.xyz",
    "chunkCount": 12,
    "totalSizeBytes": 12582912
  }
  ```
* **Errors**: `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`.

---

### `GET /api/federation/chunks/{fileName}`
Streams a 1 MB content-addressed trajectory chunk for P2P swarm synchronization. Mapped at `GET /api/federation/chunks/{fileName}` with an optional `?index={n}` query parameter.

* **Method**: `GET`
* **Role Requirement**: `Administrator` or `Researcher`
* **Parameters**:
  * `fileName` (string, path parameter, required): Target trajectory filename in shared storage.
  * `index` (integer, query parameter `?index=0`, optional, default: 0): 0-based chunk sequence index.
* **Response Status**: `200 OK` — binary chunk stream (`application/octet-stream`).
* **Errors**: `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found`.

---

## 15.5 Epigenetic Steroidogenic Toggle Circuit Endpoints (Milestone 42)

### `POST /api/endocrine/epigenetic-circuits`
Designs, validates, encrypts clinical notes for, evaluates Hill bistability, and persists a patient-specific epigenetic steroidogenic toggle circuit.

* **Method**: `POST`
* **Role Requirement**: `Administrator` or granted `Researcher` (`Patient` receives `403 Forbidden`)
* **Request Payload (`DesignEpigeneticCircuitRequest`)**: `patientId`, `regimen` (`MaleToFemale` / `FemaleToMale` / `Custom`), `targetTissue`, `effectorPlatform` (`CrisprOffOn` / `DCas9Dnmt3aTet1` / `DCas9KrabVp64`), optional `guides`, optional `notes` (encrypted at rest via AES-256-GCM).
* **Response Status**: `201 Created` — `EpigeneticCircuitEvaluationReport`.
* **Errors**: `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`.

### `GET /api/endocrine/epigenetic-circuits/{patientId}`
Lists all persisted epigenetic toggle circuits belonging to a patient with decrypted clinical notes and phase-plane geometry.

* **Method**: `GET`
* **Role Requirement**: `Administrator`, granted `Researcher`, or matching `Patient` self
* **Response Status**: `200 OK` — `EpigeneticCircuitEvaluationReport[]`.
* **Errors**: `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`.

### `POST /api/endocrine/epigenetic-circuits/{circuitId}/evaluate`
Re-evaluates Hill phase-plane bistability, CFD specificity, and endocrine steady states under patient clearance and chromatin stability factors (`clearanceMultiplier`, `epigeneticStabilityFactor`).

* **Method**: `POST`
* **Role Requirement**: `Administrator` or granted `Researcher`
* **Response Status**: `200 OK` — `EpigeneticCircuitEvaluationReport` (`Evaluated` or `Blocked`).
* **Errors**: `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found`.

### `POST /api/endocrine/epigenetic-circuits/{circuitId}/approve`
Performs live fail-closed safety gating (`CFD >= 98.0%`, `IsBistable && SeparatrixMargin >= 0.25`, `PredictedTtrPercent >= 85.0%` within target hormone bounds) and signs safe blueprints with the node's NIST FIPS 204 `ML-DSA-65` key.

* **Method**: `POST`
* **Role Requirement**: `Administrator` or granted `Researcher`
* **Response Status**:
  * `200 OK`: Returns `EpigeneticCircuitEvaluationReport` with `circuitStatus: "Approved"`, `signatureAlgorithm: "ML-DSA-65"`, `approvalPayloadSha256`, and `approvalSignatureBase64`.
  * `422 Unprocessable Entity`: Fail-closed `SecureProblemDetails` when CFD off-target specificity, bistable separatrix margin, or steady-state hormone gates fail.
* **Errors**: `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found`, `422 Unprocessable Entity`.

---

### SystemTelemetry Expanded Fields
The telemetry response object (`GET /api/system/telemetry`) includes the following hardware and simulation telemetry fields:
- `CpuUtilizationPercent` (float): Current CPU core utilization percentage.
- `GpuUtilizationPercent` (float): Active GPU / accelerator utilization percentage (OpenCL / SYCL / CUDA).
- `GpuTemperatureCelsius` (float): Current GPU die temperature in degrees Celsius.
- `ActiveSimulationCount` (integer): Number of concurrent active molecular dynamics simulations running in background containers.

---

### Web UI Display Preferences (`GET` / `PUT` / `DELETE /api/ui/preferences`)

Manages per-user `Simple` vs. `Advanced` progressive disclosure preferences backed by `weaver_user_preferences` (`Migration025_UserUiPreferences`) and fallback node configuration key `Ui:DefaultDisplayMode` (`Simple` by default, or `Advanced`).

#### `GET /api/ui/preferences`
Returns the caller's resolved `EffectiveUiPreference` (`username`, `displayMode`, `isUserOverride`, `nodeDefaultDisplayMode`, `updatedAtUtc`).
* **Role Requirement**: Any authenticated user (`Administrator`, `Researcher`, or `Patient`).
* **Response Status**: `200 OK`, `401 Unauthorized`.

#### `PUT /api/ui/preferences`
Persists `{"displayMode": "Simple" | "Advanced"}` for the signed-in caller and records a `UI_DISPLAY_MODE_CHANGED` audit event.
* **Role Requirement**: Any authenticated user (`Administrator`, `Researcher`, or `Patient`).
* **Response Status**: `200 OK`, `400 Bad Request` (`SecureProblemDetails` when payload is null or enum is invalid), `401 Unauthorized`.

#### `DELETE /api/ui/preferences`
Removes the caller's personal override row (`weaver_user_preferences`), emits a `UI_DISPLAY_MODE_RESET` audit event, and returns the resolved node default preference (`isUserOverride: false`).
* **Role Requirement**: Any authenticated user (`Administrator`, `Researcher`, or `Patient`).
* **Response Status**: `200 OK`, `401 Unauthorized`.

---

## 16. Automated Test Suite Execution & Coverage Gate

We mandate a 100% test pass rate and 100.00% line and branch code coverage across both .NET and JavaScript codebases.

### Universal Pre-Flight Verification Script
Run the automated verification gate before pushing changes:
```bash
./scripts/verify-all.sh
```
This script executes:
1. `dotnet format --verify-no-changes` (Zero formatting errors)
2. `npm test` (100% line, branch, and function JS coverage)
3. `dotnet test` (100% .NET unit and integration test pass rate)
4. Cobertura coverage gate (100.00% Line and 100.00% Branch threshold)
5. Markdown delimiter scan (Zero unescaped single-dollar LaTeX tokens)
6. XML docblock completeness scanner (`scripts/check-docblocks.py`)
7. Downward-only un-excluded coverage ratchet (`scripts/check-coverage-ratchet.py`)
8. Vendored JavaScript & SRI integrity verification (`scripts/verify-vendored-js.sh`)

---

## Next Steps
* Return to the [**Portal Home**](index.md).
* Review practical use cases in [**Example Biomedical Workflows**](example-workflows.md).
* Explore physical synthesis in [**DIY & HomeLab Fabrication**](diy-fabrication-guide.md).
