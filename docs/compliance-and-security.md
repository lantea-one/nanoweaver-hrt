# Post-Quantum Cryptography & Regulatory Compliance Suite

> **NIST FIPS 203 (ML-KEM-768), FIPS 204 (ML-DSA-65), HIPAA Safe Harbor, GDPR Article 17 Crypto-Shredding, GINA, and FDA 21 CFR Part 11 Audit Trails**

NanoWeaverHrt processes deeply sensitive biomedical payloads: individualized endocrine kinetics profiles, targeted DNA origami nanocarrier sequences, patient pharmacogenomic variants (e.g., Factor V Leiden, AR CAG repeats), and multi-gigabyte molecular dynamics trajectory files.

To safeguard patient sovereignty against future quantum computing threats ("Harvest Now, Decrypt Later") and fulfill international regulatory standards, the platform integrates an enterprise-grade **Post-Quantum Cryptography (PQC)** engine and a **Unified Regulatory Compliance Suite**.

---

## 1. Threat Landscape: "Harvest Now, Decrypt Later"

Conventional healthcare infrastructure relies heavily on classical public-key cryptography (RSA-2048, ECDSA, Diffie-Hellman). Shor's algorithm, running on a sufficiently powerful Cryptanalytically Relevant Quantum Computer (CRQC), will render these classical mathematical primitives solvable in polynomial time.

Hostile state actors and adversarial organizations currently intercept and hoard encrypted patient genomic and endocrine data. When CRQCs become operational, archived data will be decrypted retroactively.

```mermaid
flowchart LR
    Adversary["Adversary Intercepts Data Today<br>(Harvest Phase)"] --> Storage[("Encrypted Archive<br>Stored Until CRQC Ready")]
    Storage --> CRQC["Quantum Computer with Shor's Algorithm<br>(CRQC Future Emergence)"]
    CRQC --> ClassicBreak["Breaks Classical RSA / ECC<br>Exposes Genomic Privacy"]
    CRQC -.->|Blocked by Lattice Math| PQC["ML-KEM-768 + AES-256-GCM<br>Remains Quantum Secure"]
```

NanoWeaverHrt protects patient data **today** using post-quantum lattice-based mathematical structures that remain provably intractable for both classical supercomputers and quantum architectures.

---

## 2. Post-Quantum Cryptographic Architecture

The cryptographic subsystem conforms strictly to the finalized National Institute of Standards and Technology (NIST) Post-Quantum Cryptography standards:

### Cryptographic Algorithms Overview

| Purpose | Algorithm Standard | Key / Block Size | Quantum Security Level | Intractable Hardness Problem |
| :--- | :--- | :--- | :--- | :--- |
| **Key Encapsulation (KEM)** | **ML-KEM-768** (NIST FIPS 203) | Public: 1,184 B<br>Private: 2,400 B<br>Ciphertext: 1,088 B | NIST Level 3 (equivalent to AES-192, 128-bit quantum security) | Module Learning With Errors (M-LWE) over polynomial rings |
| **Digital Signatures** | **ML-DSA-65** (NIST FIPS 204) | Public: 1,952 B<br>Private: 4,032 B<br>Signature: 3,309 B | NIST Level 3 | Module Learning with Errors & Short Integer Solution (M-SIS) |
| **Bulk Data Encryption** | **AES-256-GCM** | Key: 256 bits<br>IV: 96 bits<br>Tag: 128 bits | 128-bit quantum security against Grover's algorithm (O(2¹²⁸)) | Symmetric block cipher with Galois Counter Mode authentication |
| **Cryptographic Hashing** | **SHA-384** / **SHA-256** | 384 bits / 256 bits | Collision resistant against quantum attack | Merkle–Damgård construction |

---

## 3. Hybrid Post-Quantum Envelope Encryption

All patient health records, endocrine profiles, and exported trajectory bundles utilize **hybrid envelope encryption**:

```mermaid
sequenceDiagram
    autonumber
    actor Client as Subject / Researcher
    participant Storage as EncryptedStorageService
    participant PQC as PostQuantumCryptoProvider
    participant KeyMgmt as KeyManagementService
    participant Ledger as ComplianceAuditService

    Client->>Storage: EncryptSubjectRecord(subjectId, record)
    Storage->>KeyMgmt: GetSubjectKey(subjectId)
    KeyMgmt-->>Storage: SubjectKeyProfile (ML-KEM-768 Public Key)
    Storage->>PQC: EncryptEnvelope(plaintext, publicKey, keyId)
    PQC->>PQC: MLKemEncapsulator.Encapsulate() -> (SharedSecret, CiphertextKey)
    PQC->>PQC: AES-256-GCM Encrypt(plaintext, SharedSecret, IV)
    PQC->>PQC: ZeroMemory(SharedSecret)
    PQC-->>Storage: EncryptedEnvelope (EncapsulatedKey, IV, Tag, Ciphertext)
    Storage->>Ledger: LogAction("SYSTEM", "EncryptHealthRecord", subjectId, details)
    Storage-->>Client: EncryptedEnvelope
```

### Zeroization of Memory
Whenever ephemeral symmetric keys or shared secrets are derived during key encapsulation or decapsulation, raw key byte spans are cleared using `System.Security.Cryptography.CryptographicOperations.ZeroMemory` inside guarded `finally` blocks, preventing secret material from lingering in process memory or core dumps.

---

## 4. Multi-Tier Key Management & GDPR Article 17 Crypto-Shredding

The platform implements per-subject key derivation and multi-tier cryptographic isolation via `IKeyManagementService`:

1. **Node Secret Files (`WEAVER_NODE_KEYS_DIR`)**: Owner-only (`0600`) persisted secrets generated on first launch:
   - `token_signing.key`: 256-bit HMAC-SHA256 bearer token signing key.
   - `phi_master.key`: 256-bit AES-256-GCM master key sealing patient PHI and the subject key vault.
   - `node_signing_mldsa65.key`: 32-byte FIPS 204 ML-DSA-65 seed signing the FDA 21 CFR Part 11 audit ledger (`KeyId` = lowercase hex SHA-256 of the 1,952-byte public key).
   - `dataset_signing_ed25519.key`: 32-byte Ed25519 seed signing `.tar.gz` dataset export manifests (`KeyId` = lowercase hex SHA-256 of the 32-byte public key).
2. **Persisted Subject Key Profiles (`weaver_subject_keys` & `.weaver-subject-erasure.jsonl`)**: Dedicated ML-KEM-768 key pairs generated per subject (`sub_...`), sealed at rest under `phi_master.key` with HKDF-SHA256 and subject-ID AAD binding, and tracked by an append-only fsynced GDPR Article 17 erasure journal.

### GDPR Article 17: Right to Erasure via Crypto-Shredding
In distributed computing and peer-to-peer synthetic biology environments, physically deleting raw trajectory coordinates or multi-gigabyte logs across immutable backups or peer nodes is often practically impossible.

Under **GDPR Article 17**, NanoWeaverHrt achieves irreversible cryptographic erasure through **Crypto-Shredding**:

```mermaid
flowchart TD
    Request["Subject Requests Erasure<br>(GDPR Article 17)"] --> Trigger["Call /api/compliance/crypto-shred"]
    Trigger --> KeyService["KeyManagementService.CryptoShredSubjectKey(subjectId)"]
    KeyService --> Zeroize["Cryptographically Zeroize Private Key Material<br>(ML-KEM-768 Private Key -> null)"]
    Zeroize --> MarkShredded["Mark Profile IsShredded = true<br>Record ShreddedAtUtc Timestamp"]
    MarkShredded --> Audit["Append Immutable Part 11 Audit Record<br>'CryptoShredSubject' Signed with ML-DSA-65"]
    Audit --> Result["All Historical Ciphertexts Become Mathematically Unrecoverable<br>(Zero Data Leakage Risk)"]
```

Once shredded:
* Any subsequent decryption attempt immediately throws a `CryptographicException`.
* Attempting to encrypt new records under the shredded subject ID is strictly prohibited.
* The public identity and pseudonymized audit events remain intact for regulatory audit compliance, but the underlying health data is permanently rendered pseudorandom mathematical noise.

---

## 5. FDA 21 CFR Part 11 Tamper-Evident Audit Ledger

For synthetic biology workflows intended for eventual clinical or translational deployment, computer systems must comply with **FDA 21 CFR Part 11** (Electronic Records; Electronic Signatures).

### Cryptographic Hash-Chained Architecture
The `ComplianceAuditService` maintains an append-only, tamper-evident audit ledger chained cryptographically using SHA-384 digests and signed with the node's post-quantum ML-DSA-65 key:

```mermaid
flowchart LR
    Genesis["Sequence 0: Genesis Record<br>PreviousHash: 000...000<br>Signed: ML-DSA-65"] --> Rec1["Sequence 1: IngestScaffold<br>PreviousHash: SHA-384(Seq 0)<br>Signed: ML-DSA-65"]
    Rec1 --> Rec2["Sequence 2: ScreenGenomics<br>PreviousHash: SHA-384(Seq 1)<br>Signed: ML-DSA-65"]
    Rec2 --> Rec3["Sequence 3: CryptoShredSubject<br>PreviousHash: SHA-384(Seq 2)<br>Signed: ML-DSA-65"]
```

### Mathematical Digest Verification
Each record hash Hᵢ is calculated deterministically:

$$H_i = \text{SHA-384}\left(\text{Seq}_i \mathbin{\Vert} \text{TimeUtc}_i \mathbin{\Vert} H_{i-1} \mathbin{\Vert} \text{Operator}_i \mathbin{\Vert} \text{Action}_i \mathbin{\Vert} \text{Resource}_i \mathbin{\Vert} \text{DetailsJson}_i\right)$$

### Continuous Integrity Auditing
The `VerifyLedgerIntegrity()` engine continuously verifies the ledger:
1. **Sequence Continuity**: Validates that sequences increment monotonically (0, 1, 2, ..., N) with zero gaps.
2. **Unbroken Hash Links**: Verifies that each record's `PreviousHash` matches the exact `CurrentHash` of its immediate predecessor.
3. **Payload Digest Verification**: Recomputes the SHA-384 hash over all fields and verifies match with `CurrentHash`.
4. **Post-Quantum Signature Verification**: Verifies the ML-DSA-65 signature against the node's authoritative public key.

If any byte in any record is modified, inserted, or reordered, `VerifyLedgerIntegrity()` fails immediately, reporting the exact sequence number and failure category, while degrading platform status to `"Degraded"`.

---

## 6. HIPAA Safe Harbor & GINA Compliance Engine

### HIPAA Safe Harbor (§ 164.514) De-Identification
The platform includes an automated de-identification pre-processor for genomic FASTA sequences, patient records, and clinical metadata. It sanitizes all 18 HIPAA Safe Harbor identifiers:

* Direct Patient Names, Aliases, and Clinician Identifiers
* Medical Record Numbers (MRN), Social Security Numbers, and Health Plan IDs
* Geographic identifiers smaller than state level (hospitals, clinics, street addresses)
* Dates directly related to individuals (birth dates, admission dates, discharge dates)
* Contact information (phone numbers, email addresses, IP addresses, URLs)

The engine substitutes identifiers with deterministic, non-reversible cryptographic pseudonyms formatted as:
`sub_<first-16-chars-of-sha256-digest>`

### GINA (Genetic Information Nondiscrimination Act) Safeguards
In accordance with GINA, genetic and pharmacogenomic data can only be accessed or processed for explicit synthetic biology nanocarrier design, dosage calibration, and safety validation.

The `DeIdentifySubject` engine enforces:
1. **Explicit GDPR Article 9 Consent Confirmation**: Operation fails if `gdprConsentConfirmed` is false.
2. **GINA Non-Discrimination Purpose Limitation**: Operation fails if `ginaPurposeLimited` is false.
3. **Audit Log Emission**: The de-identification event is automatically signed and appended to the Part 11 audit ledger.

---

## 7. Encrypted Trajectory Dataset Bundles (`.enc.tar.gz`)

When exporting simulation datasets for cross-lab collaboration or public distribution, users can invoke the encrypted dataset exporter:

* **Endpoint**: `POST /api/datasets/export-encrypted`
* **Workflow**:
  1. Compresses trajectory coordinate files (`.xyz`, `.dump`, `.dcd`) into a `.tar.gz` archive.
  2. Encrypts the archive using the recipient or subject's post-quantum ML-KEM-768 public key with AES-256-GCM bulk encryption.
  3. Appends an SHA-256 tamper-evident manifest signed with the node's ML-DSA-65 key.
  4. Saves the resulting file as `<filename>.<subjectId>.<timestamp>.enc.tar.gz`.

---

## 8. Web UI & REST API Management

### Sovereign Web UI (`/compliance`)
The interactive Blazor dashboard provides continuous compliance monitoring:
* **Real-Time PQC Badge**: Visual confirmation of active ML-KEM-768 and ML-DSA-65 cipher suites.
* **Compliance Matrix**: Live operational status for HIPAA Safe Harbor, GDPR Articles 9 & 17, GINA, and FDA 21 CFR Part 11.
* **Interactive Safe Harbor De-Identification Sandbox**: Test and sanitize clinical FASTA sequences directly in the browser.
* **Crypto-Shredding Management**: On-demand execution of GDPR Article 17 private key zeroization.
* **Live Audit Ledger Viewer**: Searchable table displaying real-time SHA-384 hash links, timestamps, operators, and signature status, with an on-demand "Run Verification Audit" integrity check button.

### REST API Endpoints

| Endpoint | Method | Description |
| :--- | :--- | :--- |
| `/api/compliance/status` | `GET` | Returns platform-wide compliance posture, active PQC ciphers, and ledger health. |
| `/api/compliance/audit-ledger?limit=100` | `GET` | Retrieves the latest tamper-evident FDA Part 11 audit records. |
| `/api/compliance/verify-ledger` | `GET` | Executes full mathematical SHA-384 and ML-DSA-65 signature ledger verification. |
| `/api/compliance/de-identify` | `POST` | De-identifies clinical sequences pursuant to HIPAA Safe Harbor and validates GINA/GDPR consent. |
| `/api/compliance/crypto-shred` | `POST` | Irreversibly zeroizes a subject's private ML-KEM key (GDPR Article 17). |
| `/api/compliance/encrypt-record` | `POST` | Encrypts arbitrary health records under a subject's post-quantum ML-KEM key. |
| `/api/compliance/decrypt-record` | `POST` | Decrypts an authenticated envelope using the subject's private ML-KEM key. |
| `/api/datasets/export-encrypted` | `POST` | Exports an encrypted, ML-DSA-65-signed trajectory bundle (`.enc.tar.gz`). |

---

## 9. BouncyCastle FIPS 203 ML-KEM-768 & AES-256-GCM Salt AAD Interop
- **BouncyCastle FIPS 203 `ML-KEM-768`**: Integrated via BouncyCastle cryptographic provider to guarantee standardized module learning with errors encapsulation and decapsulation.
- **AES-256-GCM Salt & Additional Authenticated Data (AAD)**: Encrypted payloads bind cryptographic salts, initialization vectors, and deterministic Additional Authenticated Data (such as subject IDs and timestamps) to prevent ciphertext substitution and replay attacks across P2P federation channels.

---

## 10. Asymmetric PKI Identity, RBAC & Idle Session Watchdog

To prevent credential leakage, eliminate brute-force password attacks, and protect against administrative hijacking, NanoWeaverHrt implements a **zero-password cryptographic public-key infrastructure (PKI)** for all user accounts and API clients.

### Cryptographic Identity & Challenge-Response Authentication
User identities are anchored to asymmetric cryptographic keypairs:
* **Supported Algorithms**: Ed25519 (Edwards-curve Digital Signature Algorithm, RFC 8032) and ML-DSA-65 (NIST FIPS 204 Module-Lattice-Based Digital Signature Algorithm, post-quantum).
* **Challenge-Response Handshake**: The client submits their username to receive a cryptographically random 256-bit challenge. The client signs the challenge with their local private key (optionally unlocked with a passphrase) and submits the signature. Upon verification, a cryptographically signed session token is issued.
* **Zero Passwords Stored**: Passwords and private keys are never stored on the server. If a passphrase is used, it only encrypts the private key locally on the user's workstation.

### Per-Node Symmetric Key Material (Generated on First Launch)

Two symmetric secrets belong to the node itself rather than to a user, and **no default value for either ships with the source code**:

| Secret | Purpose | Algorithm | Provisioning |
| :--- | :--- | :--- | :--- |
| Token signing key | Seals and verifies session bearer tokens | HMAC-SHA256, 256-bit key | 32 bytes from `RandomNumberGenerator` on first launch |
| PHI master key | Protects patient profile fields at rest (avatars, demographics, clinical notes) | AES-256-GCM, 256-bit key, 96-bit nonce per value, 128-bit tag | 32 bytes from `RandomNumberGenerator` on first launch |

Both are persisted as mode `0600` files in a dedicated `node-keys` directory that is deliberately **outside** the database they protect and outside every directory reachable by an HTTP route, and both are read back on each start so that sessions and encrypted data survive a restart. Key files are published atomically, so a half-written key is never observable and two nodes starting simultaneously on shared storage converge on the same key. A key file that is unreadable or not exactly 32 bytes long aborts startup: there is no derived fallback and no silent regeneration, because regenerating would make stored patient ciphertext permanently unreadable.

Consequences worth stating plainly:
* Each node's keys are unique to that node, so a session token minted by one node is rejected by any other node, and one node cannot decrypt another node's patient data.
* Back up the complete key directory with the database, preserving permissions and erasure history. The [backup and restore guide](getting-started.md#node-key-material-generated-on-first-launch) lists the effective paths, files and recovery checks.
* Patient data written by a release that predated per-node provisioning is re-encrypted under the node's own key automatically on the first start after the upgrade; it is read once with the superseded key, rewritten with the new one, and no operator ever handles a secret.

### Role-Based Access Control (RBAC) & Transport Boundaries

| Role | Cluster Privileges | Data Visibility | Operational Actions |
| :--- | :--- | :--- | :--- |
| **Administrator** | Full read/write system control | All cluster, simulation, telemetry, and patient records | User registration/revocation, configuration overrides, database migrations |
| **Researcher** | Execution and observation | All simulations, trajectories, and endocrine models | Launch simulations, stream trajectories, run pharmacodynamics, export datasets |
| **Patient** | Restricted observation | Own individualized simulation and endocrine profile only | Monitor personal therapy setpoints, download encrypted digital DNA payloads |

Users are further restricted by **Access Gating Boundaries**:
* `Api`: REST API access only (service accounts, automated ingestion bots, automated laboratory pipetting robots).
* `Web`: Interactive web dashboard access only (clinicians, researchers, patients via web browsers).
* `ApiWeb`: Dual interactive UI and REST API capabilities (system administrators, principal investigators).

### Sovereign User Management UI (`/users`)

Authenticated administrators manage cryptographic identities directly via the User Management interface:

![Sovereign User Management](images/09_user_management.png)

Features include:
* Real-time user catalog displaying usernames, assigned roles, transport access gates, algorithm types, and truncated public key fingerprints.
* In-browser keypair generation generating high-entropy Ed25519 or NIST FIPS 204 ML-DSA-65 keys with immediate `.pem` download.
* Immediate cryptographic identity revocation with audit ledger event logging.

### Automatic Browser Idle Session Expiration

Unattended workstations in clinical and wet-lab environments represent a critical security vulnerability. NanoWeaverHrt implements an automated **Browser Idle Timeout Guard**:

![Session Expiration and Login](images/10_login_and_idle_timeout.png)

1. **Multi-Event Client Activity Watchdog**: Client-side JavaScript registers passive DOM listeners across all user interactions (`mousemove`, `mousedown`, `keydown`, `scroll`, `touchstart`, `click`).
2. **Throttled Activity Heartbeats**: Active browser sessions transmit periodic heartbeats every 30 seconds to refresh `LastActivityUtc` on the server session state.
3. **Inactivity Expiration**: If no user activity is detected for **15 minutes** (default configurable timeout):
   - Client-side timer triggers an immediate redirect to `/login?reason=idle_timeout`.
   - The server session state invokes `SignOut()`, clearing all cached identity tokens and credentials from memory.
   - The user is greeted with a clear visual notice: *"Your session has expired due to 15 minutes of inactivity. For sovereign security and patient confidentiality, you have been automatically signed out. Please authenticate with your private key to continue."*

---

## 11. Deterministic Multi-Dialect SQL Schema Migrations

NanoWeaverHrt guarantees reliable database evolution without relying on fragile ad-hoc DDL scripts or manual SQL interventions.

### Architecture of `DatabaseMigrationRunner`
The migration subsystem coordinates versioned, idempotent schema updates across all 4 supported backends: **SQLite** (local embedded node), **PostgreSQL** (`pg_duckdb` cluster backend), **DuckDB** (in-process analytics), and **MySQL / MariaDB**:

```mermaid
flowchart TD
    Boot["Service Startup / Connection Pool Init"] --> Runner["DatabaseMigrationRunner.MigrateAsync(conn, dialect)"]
    Runner --> CheckTable["Ensure 'weaver_schema_migrations' Exists"]
    CheckTable --> FetchApplied["Fetch Applied Migration Versions"]
    FetchApplied --> FilterPending["Filter Registered Migrations (Version > Applied)"]
    FilterPending --> HasPending{"Pending Migrations?"}
    HasPending -- No --> UpToDate["Schema Up-to-Date (Proceed to App Boot)"]
    HasPending -- Yes --> Loop["Iterate Migrations Ordered by Version"]
    Loop --> Tx["Begin Database Transaction"]
    Tx --> ExecDDL["Execute Dialect DDL (SQLite / PostgreSQL / DuckDB / MySQL)"]
    ExecDDL --> Record["Record Version in 'weaver_schema_migrations'"]
    Record --> Commit["Commit Transaction"]
    Commit --> HasMore{"More Migrations?"}
    HasMore -- Yes --> Loop
    HasMore -- No --> Finished["All Migrations Applied Cleanly"]
```

### Registered Migration Manifest

| Version | Migration Name | Dialect Highlights | Purpose |
| :--- | :--- | :--- | :--- |
| **001** | `001_InitialSchema` | SQLite, PostgreSQL, DuckDB, MySQL | Creates `weaver_configuration`, `weaver_share_keys`, and `weaver_users` tables. |
| **002** | `002_UserAuditAndIndexes` | `CREATE INDEX IF NOT EXISTS` | Adds secondary indexes on `role`, `access_gate`, and `is_active` for high-throughput auth. |
| **003** | `003_UserProfileAddressesAndContacts` | Dialect DDL Parity | Adds patient address, emergency contact, and demographic directory columns to `weaver_user_profiles`. |
| **004** | `004_PatientDnaImportsAndResults` | Multi-engine relational storage | Creates `weaver_patient_dna_imports` and `weaver_patient_dna_results` tables. |
| **005** | `005_EncryptPatientPhi` | Cryptographic data-at-rest migration | Encrypts existing patient protected health information (PHI) fields in `weaver_user_profiles`. |
| **006** | `006_EncryptGenderIdentity` | HIPAA Safe Harbor encryption | Encrypts `gender_identity` column in `weaver_user_profiles` using AES-256-GCM. |
| **007** | `007_PeerKeyRegistry` | Decentralized federation DDL | Creates `weaver_peer_keys` table for federated node Ed25519 public key verification. |
| **008** | `008_SubjectKeyStore` | Persistent key storage | Creates `weaver_subject_keys` table for persistent node and subject cryptographic key storage. |
| **009** | `009_AuditLedgerStore` | FDA 21 CFR Part 11 ledger | Creates `weaver_audit_ledger` table with microsecond timestamp and SHA-256 hash chains. |
| **010** | `010_EncryptPatientDnaPhi` | Envelope PHI encryption | Encrypts patient DNA payload PHI in `weaver_patient_dna_imports` using envelope encryption. |
| **011** | `011_SubjectAccessAndGroups` | Multi-tier RBAC DDL | Creates `weaver_subject_groups` and `weaver_subject_group_members` tables for tiered cohort access. |
| **012** | `012_GuiPreferences` | Transactional preferences | Creates `weaver_gui_preferences` table storing user UI configuration, localization choices, and theme states. |
| **013** | `013_TimeReleaseDepotFormulations` | Semi-annual depot storage | Creates `weaver_depot_formulations` and `weaver_depot_release_schedules` tables. |
| **014** | `014_DepotLongitudinalAssays` | Longitudinal calibration DDL | Creates `weaver_depot_assay_observations` and `weaver_depot_calibration_snapshots` tables. |
| **015** | `015_FabricationLotLedger` | Wet-lab batch & QC DDL | Creates `weaver_fabrication_lots` and `weaver_fabrication_qc_checks` tables with FK links. |
| **016** | `016_FabricationLotRevocation` | Recall tombstone DDL | Creates `weaver_fabrication_lot_revocations` table for permanent lot recalls. |
| **017** | `017_FederatedRevocationFeed` | Peer recall gossip DDL | Creates `weaver_federated_lot_revocations` table persisting verified upstream peer recalls. |
| **018** | `018_FederatedPeerSyncState` | SSRF-safe sync state DDL | Creates `weaver_federated_peer_sync_endpoints` table tracking automated peer pull-sync subscriptions. |
| **019** | `019_ColdChainStabilityAndCustody` | Arrhenius & custody ledger DDL | Creates `weaver_lot_thermal_excursions` and `weaver_lot_custody_handoffs` tables (DuckDB FK without `ON DELETE CASCADE`). |
| **020** | `020_ClinicalPharmacovigilance` | Pharmacovigilance & CARPA DDL | Creates `weaver_lot_adverse_events` and `weaver_lot_immunogenicity_assays` tables (DuckDB FK without `ON DELETE CASCADE`). |
| **021** | `021_EpigeneticToggleCircuits` | Epigenetic toggle DDL | Creates `weaver_epigenetic_circuits` and `weaver_epigenetic_guide_rnas` tables (DuckDB FK without `ON DELETE CASCADE`). |
| **022** | `022_MultiYearHomeostasisForecasts` | 10-year durability DDL | Creates `weaver_multiyear_homeostasis_runs` and `weaver_multiyear_homeostasis_checkpoints` tables. |
| **023** | `023_ReversalAntidoteProtocols` | Antidote kill-switch DDL | Creates `weaver_lot_reversal_antidotes` and `weaver_lot_neutralization_events` tables (DuckDB FK without `ON DELETE CASCADE`). |
| **024** | `024_RegulatoryDossierArchives` | Regulatory IND / IMPD DDL | Creates `weaver_regulatory_dossiers` table (SQLite `INTEGER`, Postgres/DuckDB `BOOLEAN`, MySQL `LONGTEXT`/`TINYINT(1)`, 3 indexes) storing encrypted dossier snapshots. |

---

## 12. Zero-Information-Disclosure RFC 7807 ProblemDetails

In accordance with strict security hardening guidelines, NanoWeaverHrt eliminates sensitive data leakage across all REST API endpoints.

### RFC 7807 Specification & Content Negotiation
All unhandled exceptions, validation failures, and authorization denials return structured Problem Details compliant with **RFC 7807**, formatted according to the client's `Accept` header:
* `application/problem+json` (default)
* `application/problem+xml`

### Sanitization & Redaction Guarantees
The `SecureExceptionSanitizer` enforces four zero-disclosure rules:
1. **Filesystem Path Redaction**: All Windows (`C:\...`) and Unix (`/home/...`, `/etc/...`) paths in error messages are replaced with `[REDACTED_PATH]`.
2. **Credential Redaction**: Connection string passwords, user passwords, and authorization tokens (`password=...;`, `pwd=...;`) are stripped and replaced with `[REDACTED]`.
3. **Cryptographic Key Redaction**: Any PEM headers or base64 key blocks (`BEGIN PRIVATE KEY`, `BEGIN EC PRIVATE KEY`) are sanitized to `[REDACTED_KEY]`.
4. **Internal Server Error Masking (HTTP 500)**: Raw stack traces, database schema details, and unhandled exception internals are never exposed to API consumers. The client receives an opaque correlation trace ID (`traceId`) to provide to system administrators for internal log correlation.

---

## 13. Subject Access Delegation, Tiered Gating & Research Cohorts

To support decentralized collaborative clinical studies without compromising patient confidentiality, NanoWeaverHrt implements asymmetric subject access delegation and cohort privacy boundaries.

### Tiered Subject Access Levels
Subject access grants operate under a strictly hierarchical 3-tier authorization model:

| Level | Name | Numeric Rank | Permitted Operations & Data Scope |
| :--- | :--- | :--- | :--- |
| **1** | `ReadAccess` | `1` | Basic observational study access, subject identifiers, and aggregate non-PHI metrics. |
| **2** | `GenomicAccess` | `2` | Digitized DNA origami blueprints, fasta sequence imports, and biophysical nanocarrier simulation trajectories. |
| **3** | `FullReadAccess` | `3` | Complete patient clinical history, encrypted endocrine records, and demographic contact profiles. |

### Multi-Tier Resolution Model
When a researcher requests access to a subject record, the authorization pipeline resolves the effective access level across direct subject grants, granted cohort groups, and created cohort groups:

$$
\text{EffectiveLevel} = \max\Big(\text{DirectGrantLevel}, \max_{G \in \text{GrantedGroups}}(G.\text{Level}), \max_{G \in \text{CreatedGroups}}(G.\text{Level})\Big)
$$

### Cohort Isolation & Privacy Invariants
1. **Administrator Delegation**: Only users holding the `Administrator` role can grant researchers access to individual patients or assign researcher access to cohort groups.
2. **Cohort Enrollment Scoping**: Researchers and Administrators can create research cohorts (`SubjectGroup`), but Researchers can only enroll subjects they already possess authorized access to (`GenomicAccess` or higher).
3. **Immutable Creator Binding**: The `created_by` field on cohort groups is cryptographically immutable and verified against the caller's session token to prevent creator spoofing or elevation of privilege.
4. **Tamper-Evident Audit Logging**: Every grant allocation, revocation, cohort creation, update, deletion, and member mutation is recorded in `weaver_audit_ledger` with cryptographic hash chain continuity.

---

## 14. Sovereign Code-Signing PKI & Automated 90-Day Rotation

To guarantee binary integrity, authenticity, and tamper-resistance for all distributed release artifacts without relying on centralized commercial certificate authority vendor lock-in, NanoWeaverHrt implements a sovereign X.509 Code-Signing Public Key Infrastructure (PKI) combined with an OpenPGP/GPG archive signing keyring.

```mermaid
flowchart TD
    subgraph SovereignPKI ["Sovereign Code-Signing PKI Hierarchy"]
        RootCA["Sovereign Root CA<br>(ECDSA P-384 / 10-Year Validity)<br>docs/assets/keys/nanoweaver-codesign-root-ca.crt"]
        LeafCert["Leaf Code-Signing Certificate<br>(ECDSA P-384 / 90-Day Validity)<br>EKU: critical, 1.3.6.1.5.5.7.3.3<br>docs/assets/keys/nanoweaver-codesign-leaf.crt"]
        GPGKey["OpenPGP Archive Key<br>(Ed25519 / 90-Day Validity)<br>docs/assets/keys/nanoweaver-archive-keyring.asc"]
        RootCA --> LeafCert
    end

    subgraph Automation ["Automated 90-Day Rotation (CI / CD)"]
        Cron["Monthly Scheduled Trigger<br>cron: '0 3 1 * *'"]
        CheckExpiry["Check Leaf Expiration<br>openssl x509 -checkend 2592000"]
        Rotate["Mint Fresh 90-Day Leaf Certificate<br>& OpenPGP Keypair"]
        Publish["Update docs/assets/keys/<br>& Commit Anchors"]
        Cron --> CheckExpiry
        CheckExpiry -->|< 30 Days Remaining| Rotate
        Rotate --> Publish
    end

    subgraph PackageSigner ["Release Package Signing Engine (scripts/pki/sign-packages.sh)"]
        Binaries["Binaries & Archives<br>(.deb, .rpm, .pkg.tar.zst, .exe, .msix, .dmg, .apk)"]
        CMS["Detached X.509 CMS Signatures (.p7s)<br>openssl cms -sign -binary"]
        GpgSig["Detached OpenPGP Signatures (.asc & .sig)<br>gpg --detach-sign"]
        Manifest["Master SHA256SUMS Manifest<br>SHA256SUMS.p7s / SHA256SUMS.asc"]
        Binaries --> CMS
        Binaries --> GpgSig
        Binaries --> Manifest
    end

    LeafCert --> PackageSigner
    GPGKey --> PackageSigner
```

### Let's Encrypt & ACME Architectural Boundary
Public ACME certificate authorities such as Let's Encrypt strictly issue **TLS Server Authentication (`id-kp-serverAuth`, OID `1.3.6.1.5.5.7.3.1`)** certificates and intentionally reject the **Code Signing Extended Key Usage (`id-kp-codeSigning`, OID `1.3.6.1.5.5.7.3.3`)** required by operating system package verifiers (Windows Authenticode, macOS Gatekeeper, Android Package Manager, and Linux package signers).

To achieve the exact same automated, short-lived 90-day renewal security properties popularized by ACME, the platform maintains an internal sovereign code-signing authority.

### Certificate Hierarchy & File Contracts
All public trust anchors are version-controlled in the repository under `docs/assets/keys/`:

1. **Root CA Certificate (`docs/assets/keys/nanoweaver-codesign-root-ca.crt`)**:
   - **Subject**: `CN=NanoWeaver HRT Sovereign Code Signing Root CA, O=Lantea Sovereign Research, C=US`
   - **Algorithm**: ECDSA P-384 (`secp384r1`), 10-year validity.
   - **Key Usage**: `critical, keyCertSign, cRLSign`
   - **Basic Constraints**: `critical, CA:TRUE, pathlen:0`
2. **Leaf Code-Signing Certificate (`docs/assets/keys/nanoweaver-codesign-leaf.crt`)**:
   - **Subject**: `CN=NanoWeaver HRT Release Engineering, O=Lantea Sovereign Research, C=US`
   - **Algorithm**: ECDSA P-384 (`secp384r1`), 90-day validity.
   - **Key Usage**: `critical, digitalSignature`
   - **Extended Key Usage**: `critical, codeSigning (1.3.6.1.5.5.7.3.3)`
   - **Basic Constraints**: `critical, CA:FALSE`
3. **OpenPGP Public Keyring (`docs/assets/keys/nanoweaver-archive-keyring.asc`)**:
   - **Identity**: `NanoWeaver HRT Archive Signing Key <release@lantea.one>`
   - **Algorithm**: Ed25519 signing key with cv25519 encryption subkey, 90-day validity.

### Secret Hygiene & Keystore Formats
Private keys (`*.key`, `*.pfx`, `*.p12`, `*.jks`, `*.keystore`) are strictly quarantined under `artifacts/pki-private/` (enforced by `.gitignore`) and never checked into version control:
- **PKCS#12 Bundle (`artifacts/pki-private/codesign-leaf.pfx`)**: Password-protected archive bundle combining leaf key, leaf certificate, and root CA for Windows Authenticode (`osslsigncode`) and macOS (`rcodesign`).
- **Android Signing Keystore (`artifacts/pki-private/codesign-android.keystore`)**: Standard PKCS#12 Android keystore for `apksigner` and `jarsigner`.
- **OpenPGP Isolated Keyring (`artifacts/pki-private/gnupg/`)**: Dedicated GnuPG directory isolating private release keys from developer host keyrings.

### Automated 90-Day Rotation Lifecycle
The scheduled CI workflows (`.forgejo/workflows/rotate-codesign-certs.yml` and `.github/workflows/rotate-codesign-certs.yml`) run on the 1st of every month at 03:00 UTC:
1. Executes `scripts/pki/provision-or-rotate-codesign.sh --check-expiry-seconds 2592000`.
2. If remaining validity is less than 30 days (`2,592,000` seconds), generates a fresh 90-day leaf certificate signed by the Sovereign Root CA and a fresh 90-day OpenPGP signing keypair.
3. Automatically commits updated public trust anchors in `docs/assets/keys/` and publishes them to documentation wiki mirrors.

---

## 9. Wet-Lab Batch Chain of Custody & ML-DSA-65 Lot Release Certificates (Milestone 35)

To extend FDA 21 CFR Part 11 integrity from computational modeling into physical nanocarrier synthesis:
- **Deterministic Canonical Payload Binding**: `FabricationLotService` serializes the lot ID, parent depot ID, optional Milestone 34 calibration snapshot ID, target mass, erosion rate, Opentrons protocol SHA-256 digest, UTC issuance timestamp, and every evaluated QC gate into deterministic UTF-8 JSON and hashes it with SHA-256.
- **NIST FIPS 204 ML-DSA-65 Signing**: Certificates of Analysis are signed directly inside `IKeyManagementService.SignWithNodeSigningKey` without exposing private key material, and re-verified live on every `GET /api/fabrication/lots/{lotId}/certificate` lookup via `IPostQuantumCryptoProvider.VerifySignature`.
- **Fail-Closed Quarantine & Tamper Evidence**: Missing or failed wet-lab gates transition the lot to `Quarantined` with `Certificate = null`. Any post-release modification to persisted lot mass, protocol digest, or QC rows causes canonical hash reconstruction to diverge and flags `signatureVerified: false`.
- **PHI Encryption & GDPR Erasure**: Optional wet-lab technician notes are encrypted at rest with AES-256-GCM (`ProfileDataProtector`), every lifecycle step emits a hash-chained 21 CFR Part 11 audit event (`FABRICATION_LOT_CREATE`, `FABRICATION_QC_RECORD`, `FABRICATION_LOT_RELEASE`, `FABRICATION_LOT_QUARANTINE`, `FABRICATION_LOT_REVOKE`, `FABRICATION_CERT_VERIFY`), and `IFabricationLotRepository.DeleteByPatientIdAsync` provides atomic GDPR Article 17 erasure cascades across revocations, QC checks, and lots.
- **Cross-Node Federated Verification & Recall Tombstones (Milestone 36)**: Receiving nodes verify exported JSON Certificates of Analysis via `POST /api/fabrication/certificates/verify` against their local key, `IPeerKeyRegistry` (`LocalNode`, `TrustedPeer`, `RevokedSigner`, `UntrustedSigner`, or `InvalidSignature`), and `weaver_fabrication_lot_revocations` (Migration 016), ensuring permanently recalled lots fail closed (`isTrusted: false`, `isRevoked: true`) even when their original signature remains mathematically intact.
- **Federated Peer Lot Revocation Feed & Recall Gossip Ledger (Milestone 38)**: Fabricating nodes export de-identified, NIST FIPS 204 **ML-DSA-65** signed lot revocation feeds via `GET /api/fabrication/revocations/feed`. Peer clinics cryptographically verify canonical SHA-256 hashes, ML-DSA-65 signatures, and active `IPeerKeyRegistry` trust anchors via `POST /api/fabrication/revocations/import` (rejecting tampered, untrusted, or revoked-signer feeds fail-closed with HTTP 422), persisting verified upstream recalls in `weaver_federated_lot_revocations` (Migration 017) and enforcing them automatically during every `POST /api/fabrication/certificates/verify` check.
- **Automated Peer Revocation Pull-Sync & SSRF Hardening (Milestone 39)**: `FederatedPeerSyncService` and `FederatedRevocationSyncHostedService` automate periodic pull-sync of signed peer revocation feeds configured in `weaver_federated_peer_sync_endpoints` (Migration 018). Every outbound pull re-validates DNS and IP ranges against SSRF (blocking RFC 1918, RFC 4193 ULA, link-local, cloud metadata `169.254.169.254`, CGNAT, multicast, IPv4-mapped IPv6, mixed dual-A records, credentials, query/fragment, and plaintext HTTP outside explicit loopback opt-in), disables HTTP redirects (`AllowAutoRedirect = false` plus explicit 3xx rejection), caps responses to 512 KiB via `ArrayPool<byte>.Shared`, enforces pinned active `ML-DSA-65` peer keys (`TrustedPeer` only, rejecting self-spoofed `LocalNode` feeds), and emits hash-chained 21 CFR Part 11 audit events (`FABRICATION_PEER_SUBSCRIPTION_UPSERT`, `FABRICATION_PEER_SUBSCRIPTION_DELETE`, `FABRICATION_PEER_SYNC_SUCCESS`, `FABRICATION_PEER_SYNC_FAILURE`).
- **Cold-Chain Thermal Stability, Arrhenius Shelf-Life & SHA-256 Chain-of-Custody Ledger (Milestone 40)**: `ColdChainStabilityService` and `ColdChainCustodyRepository` (`Migration019_ColdChainStabilityAndCustody`, creating `weaver_lot_thermal_excursions` and `weaver_lot_custody_handoffs`) model first-order Arrhenius thermal potency decay (`Ea = 72.0 kJ/mol`, `-20°C` reference 365-day ≥ `90.0%` potency budget) with cooperative dsDNA melting-cliff penalties (`10x` between `37.0°C` and `42.0°C`, irreversible `100x` `CatastrophicDenaturation` above `42.0°C`). Optional excursion notes are encrypted at rest with AES-256-GCM (`ProfileDataProtector.EncryptField`), custody handoffs commit microsecond-normalized timestamps (`yyyy-MM-ddTHH:mm:ss.ffffffZ`) and 4-decimal numbers into a portable cross-engine SHA-256 hash chain, clinical `PatientAdministration` and CoA verification fail closed when compromised, GDPR Article 17 erasures cascade atomically inside `DeleteByPatientIdAsync`, and 21 CFR Part 11 audit events (`FABRICATION_THERMAL_LOG_RECORD`, `FABRICATION_CUSTODY_HANDOFF_RECORD`) are appended to `weaver_audit_ledger`.
- **Post-Implantation Pharmacovigilance, Immunogenicity Surveillance & Quarantine Escalation (Milestone 41)**: `ClinicalPharmacovigilanceService` and `ClinicalPharmacovigilanceRepository` (`Migration020_ClinicalPharmacovigilance`, creating `weaver_lot_adverse_events` and `weaver_lot_immunogenicity_assays`) track CTCAE v5.0 post-implantation adverse events (`Grade1Mild`–`Grade4LifeThreatening`) and quantitative CARPA/TLR9/humoral biomarker panels (`CH50`, `C3a`, `C5a`, `IL-6`, `TNF-α`, `anti-PEG IgM`, `anti-dsDNA IgG`, `TLR9` activation index). Clinical notes are encrypted at rest via AES-256-GCM (`ProfileDataProtector.EncryptField`), severe CTCAE Grade >= 3 events or critical CARPA/TLR9/humoral excursions automatically transition non-revoked lots to `Quarantined` and fail closed in `ApplyPharmacovigilanceGateAsync` on `POST /api/fabrication/certificates/verify` and `PatientAdministration`, GDPR Article 17 erasures cascade across both child tables in `DeleteByPatientIdAsync`, and 21 CFR Part 11 audit entries (`FABRICATION_ADVERSE_EVENT_RECORD`, `FABRICATION_IMMUNOGENICITY_RECORD`, `FABRICATION_PHARMACOVIGILANCE_QUARANTINE`) are committed to `weaver_audit_ledger`.
- **Epigenetic Steroidogenic Toggle Circuits & Fail-Closed ML-DSA-65 Synthesis Gate (Milestone 42)**: `EpigeneticCircuitService` and `EpigeneticCircuitRepository` (`Migration021_EpigeneticToggleCircuits`, creating `weaver_epigenetic_circuits` and `weaver_epigenetic_guide_rnas`) encrypt optional clinician design notes via AES-256-GCM (`ProfileDataProtector.EncryptField`), block synthesis sign-off fail-closed (HTTP `422 Unprocessable Entity`, persisting `EpigeneticCircuitStatus.Blocked` with zero signature material) whenever any guide RNA falls below `98.0%` genome-wide CFD specificity, Hill dynamics collapse to monostability, separatrix margin drops below `0.25`, or serum E2/T misses clinical targets, sign valid blueprints canonically with NIST FIPS 204 `ML-DSA-65`, support offline signature tamper verification (`VerifyApprovalSignature`), enforce atomic GDPR Article 17 patient cascades in `DeleteByPatientIdAsync`, and log `EPIGENETIC_CIRCUIT_DESIGN`, `EPIGENETIC_CIRCUIT_EVALUATE`, and `EPIGENETIC_CIRCUIT_APPROVE` to `weaver_audit_ledger`.
- **Multi-Year Endocrine Homeostasis & Mitotic Cell-Turnover Durability (Milestone 43)**: `MultiYearHomeostasisService` and `MultiYearHomeostasisRepository` (`Migration022_MultiYearHomeostasisForecasts`, creating `weaver_multiyear_homeostasis_runs` and `weaver_multiyear_homeostasis_checkpoints`) enforce strict `Administrator`, granted-`Researcher`, and `Patient`-self authorization boundaries (`AuthorizeMultiYearDepotAccessAsync`, forbidding `POST` simulation execution by `Patient` accounts), bind cross-module epigenetic circuit linkage (`circuitId`) fail-closed to matching `patientId` ownership, preserve atomic GDPR Article 17 erasure cascades across annual checkpoint rows (`DeleteByPatientIdAsync`), surface early mitotic drift warnings to the Desktop Tray controller (`MitoticDriftAlert`), and record FDA 21 CFR Part 11 audit events (`DEPOT_MULTIYEAR_SIMULATION_RUN`) into `weaver_audit_ledger`.
- **Toehold Strand-Displacement Reversal Antidote & Fail-Closed Pre-Implantation Gate (Milestone 44)**: `ReversalAntidoteService` and `ReversalAntidoteRepository` (`Migration023_ReversalAntidoteProtocols`, creating `weaver_lot_reversal_antidotes` and `weaver_lot_neutralization_events`) cryptographically bind patient-specific Watson-Crick invading ssDNA antidote oligos to primary wet-lab fabrication lots using canonical SHA-256 + NIST FIPS 204 **ML-DSA-65** signatures (`VerifyAntidotePairingSignature`). When `Fabrication:RequirePairedAntidote` is enabled (`true`) in configuration or `IConfigurationRepository`, `ColdChainStabilityService.RecordCustodyHandoffAsync` fails closed on `CustodyStage.PatientAdministration` unless an `ActiveStandby`, ML-DSA-65 verified antidote exists on record (`VerifyActivePairedAntidoteAsync`). Emergency administration (`AdministerAntidoteAsync`) requires valid pairing integrity, transitions the antidote to `Neutralized`, permanently revokes the primary lot (`FabricationLotStatus.Revoked` + `weaver_fabrication_lot_revocations`), cascades GDPR Article 17 erasures inside `FabricationLotRepository.DeleteByPatientIdAsync`, and records `FABRICATION_ANTIDOTE_PAIR` and `FABRICATION_ANTIDOTE_ADMINISTER` events into `weaver_audit_ledger`.
- **Regulatory IND / IMPD Dossier Compiler & Reproducible Audit Bundle Verification (Milestone 45)**: `RegulatoryDossierService` and `RegulatoryDossierRepository` (`Migration024_RegulatoryDossierArchives`, creating `weaver_regulatory_dossiers`) compile HIPAA Safe Harbor pseudonymized (`PseudonymizedPatientId` with zero raw patient usernames in exported manifests) FDA IND (`21 CFR 312`) and EMA IMPD submission bundles (`SignedRegulatoryDossierBundle`). Compilation enforces 10 fail-closed readiness gates spanning CMC (`CMC_DNA_BLUEPRINT`, `CMC_LOT_COA`, `CMC_REVERSAL_ANTIDOTE`, `CMC_COLD_CHAIN_CUSTODY`), preclinical QSP (`QSP_PHARMACOGENOMICS`, `QSP_DEPOT_180D`, `QSP_EPIGENETIC_CIRCUIT`, `QSP_MULTIYEAR_HOMEOSTASIS`), and compliance (`COMP_PHARMACOVIGILANCE`, `COMP_AUDIT_LEDGER`), signs canonical JSON digests with NIST FIPS 204 **ML-DSA-65**, encrypts archival bundles at rest with AES-256-GCM (`ProfileDataProtector`), supports patient metadata redaction (`[REDACTED]`), verifies cross-node bundles against `IPeerKeyRegistry` (`LocalNode`, `TrustedPeer`, `RevokedSigner`, `UntrustedSigner`, `InvalidSignature`), cascades GDPR Article 17 deletions via `DeleteByPatientIdAsync`, and logs `COMPLIANCE_IND_DOSSIER_COMPILE` and `COMPLIANCE_IND_DOSSIER_VERIFY` to `weaver_audit_ledger`.


