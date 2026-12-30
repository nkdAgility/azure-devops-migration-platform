// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) Naked Agility Limited

using System;
using System.Collections.Generic;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using DevOpsMigrationPlatform.Abstractions;
using DevOpsMigrationPlatform.Infrastructure.Agent.WorkItems.Revisions;
using DevOpsMigrationPlatform.Infrastructure.Storage;
using Microsoft.Data.Sqlite;

namespace DevOpsMigrationPlatform.Infrastructure.Agent.WorkItems.Identity;

/// <summary>
/// SQLite-backed implementation of <see cref="IIdMapStore"/>.
/// Opens or creates <c>Checkpoints/idmap.db</c> at the package root.
/// This is package-local indexed storage — not a control-plane database.
/// </summary>
/// <remarks>
/// <b>Architectural exception — direct filesystem I/O</b>:
/// SQLite requires a real file-system path in the connection string; it cannot operate through
/// the <see cref="IArtefactStore"/> abstraction.  This class is infrastructure-layer code
/// (not module or domain code) and the path is supplied by <c>WorkItemsModule</c> which derives
/// it from <c>MigrationJob.Package.PackageUri</c> — the same value that backs the
/// <see cref="IArtefactStore"/> root.  All module and domain code must continue to access
/// package content exclusively through <see cref="IArtefactStore"/>.
/// See guardrails rule 13 (Data Integrity &amp; Persistence) for the general constraint.
/// </remarks>
public sealed class SqliteIdMapStore : IIdMapStore
{
    private readonly string _dbFilePath;
    private SqliteConnection? _connection;

    public SqliteIdMapStore(string dbFilePath)
    {
        if (string.IsNullOrWhiteSpace(dbFilePath))
            throw new ArgumentException("dbFilePath must not be empty.", nameof(dbFilePath));
        _dbFilePath = dbFilePath;
    }

    public SqliteIdMapStore(DbConnection connection)
    {
        _connection = (SqliteConnection)(connection ?? throw new ArgumentNullException(nameof(connection)));
        _dbFilePath = _connection.DataSource;
    }

    /// <inheritdoc/>
    public async Task InitializeAsync(CancellationToken ct)
    {
        var dir = Path.GetDirectoryName(_dbFilePath);
        if (!string.IsNullOrWhiteSpace(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir); // Permitted: SQLite requires real file-system path (see class remarks)

        _connection ??= new SqliteConnection($"Data Source={SqliteFilePath.ToDataSource(_dbFilePath)}");
        if (_connection.State != System.Data.ConnectionState.Open)
            await _connection.OpenAsync(ct).ConfigureAwait(false);

        // Use memory journal to avoid creating <filename>-journal files whose path
        // may exceed MAX_PATH (260 chars) on Windows when LongPathsEnabled=0.
        // The ID-map store is rebuilt from the source on re-import, so no
        // crash-durable journal is required.
        using var pragmaCmd = _connection.CreateCommand();
        pragmaCmd.CommandText = "PRAGMA journal_mode=MEMORY;";
        await pragmaCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);

        using var cmd = _connection.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS work_item_map (
                source_id INTEGER PRIMARY KEY,
                target_id INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS attachment_map (
                source_work_item_id INTEGER NOT NULL,
                revision_index       INTEGER NOT NULL,
                relative_path        TEXT    NOT NULL,
                target_attachment_id TEXT    NOT NULL,
                PRIMARY KEY (source_work_item_id, revision_index, relative_path)
            );
            CREATE TABLE IF NOT EXISTS last_revision_index (
                source_id      INTEGER PRIMARY KEY,
                revision_index INTEGER NOT NULL
            );
            CREATE TABLE IF NOT EXISTS skipped_revisions (
                source_id   INTEGER NOT NULL,
                reason      TEXT    NOT NULL,
                recorded_at TEXT    NOT NULL DEFAULT (datetime('now')),
                PRIMARY KEY (source_id, reason)
            );
            CREATE TABLE IF NOT EXISTS applied_links (
                source_id INTEGER NOT NULL,
                link_key  TEXT    NOT NULL,
                PRIMARY KEY (source_id, link_key)
            );
            CREATE INDEX IF NOT EXISTS ix_work_item_map_target ON work_item_map (target_id);
            """;
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<int?> GetTargetWorkItemIdAsync(int sourceId, CancellationToken ct)
    {
        EnsureInitialized();
        using var cmd = _connection!.CreateCommand();
        cmd.CommandText = "SELECT target_id FROM work_item_map WHERE source_id = @sid";
        cmd.Parameters.AddWithValue("@sid", sourceId);
        var result = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return result is null or DBNull ? null : Convert.ToInt32(result);
    }

    /// <inheritdoc/>
    public async Task SetWorkItemMappingAsync(int sourceId, int targetId, CancellationToken ct)
    {
        EnsureInitialized();
        using var cmd = _connection!.CreateCommand();
        cmd.CommandText = "INSERT OR REPLACE INTO work_item_map (source_id, target_id) VALUES (@sid, @tid)";
        cmd.Parameters.AddWithValue("@sid", sourceId);
        cmd.Parameters.AddWithValue("@tid", targetId);
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<string?> GetAttachmentIdAsync(int sourceWorkItemId, int revisionIndex, string relativePath, CancellationToken ct)
    {
        EnsureInitialized();
        using var cmd = _connection!.CreateCommand();
        cmd.CommandText = """
            SELECT target_attachment_id FROM attachment_map
            WHERE source_work_item_id = @wid AND revision_index = @rev AND relative_path = @path
            """;
        cmd.Parameters.AddWithValue("@wid", sourceWorkItemId);
        cmd.Parameters.AddWithValue("@rev", revisionIndex);
        cmd.Parameters.AddWithValue("@path", relativePath);
        var result = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return result is null or DBNull ? null : (string)result;
    }

    /// <inheritdoc/>
    public async Task SetAttachmentMappingAsync(int sourceWorkItemId, int revisionIndex, string relativePath, string targetAttachmentId, CancellationToken ct)
    {
        EnsureInitialized();
        using var cmd = _connection!.CreateCommand();
        cmd.CommandText = """
            INSERT OR REPLACE INTO attachment_map
                (source_work_item_id, revision_index, relative_path, target_attachment_id)
            VALUES (@wid, @rev, @path, @tid)
            """;
        cmd.Parameters.AddWithValue("@wid", sourceWorkItemId);
        cmd.Parameters.AddWithValue("@rev", revisionIndex);
        cmd.Parameters.AddWithValue("@path", relativePath);
        cmd.Parameters.AddWithValue("@tid", targetAttachmentId);
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task SeedWorkItemMappingsAsync(IAsyncEnumerable<IdMapEntry> entries, CancellationToken ct)
    {
        EnsureInitialized();
        using var tx = _connection!.BeginTransaction();
        using var cmd = _connection.CreateCommand();
        cmd.Transaction = (SqliteTransaction)tx;
        cmd.CommandText = "INSERT OR IGNORE INTO work_item_map (source_id, target_id) VALUES (@sid, @tid)";
        var pSid = cmd.Parameters.Add("@sid", SqliteType.Integer);
        var pTid = cmd.Parameters.Add("@tid", SqliteType.Integer);

        await foreach (var entry in entries.WithCancellation(ct).ConfigureAwait(false))
        {
            pSid.Value = entry.SourceId;
            pTid.Value = entry.TargetId;
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        tx.Commit();
    }

    /// <inheritdoc/>
    public async Task<int?> GetLastRevisionIndexAsync(int sourceId, CancellationToken ct)
    {
        EnsureInitialized();
        using var cmd = _connection!.CreateCommand();
        cmd.CommandText = "SELECT revision_index FROM last_revision_index WHERE source_id = @sid";
        cmd.Parameters.AddWithValue("@sid", sourceId);
        var result = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return result is null or DBNull ? null : Convert.ToInt32(result);
    }

    /// <inheritdoc/>
    public async Task UpdateLastRevisionIndexAsync(int sourceId, int revisionIndex, CancellationToken ct)
    {
        EnsureInitialized();
        using var cmd = _connection!.CreateCommand();
        // MAX semantics: only update if new value is greater than existing value
        cmd.CommandText = """
            INSERT INTO last_revision_index (source_id, revision_index) VALUES (@sid, @rev)
            ON CONFLICT(source_id) DO UPDATE SET revision_index = MAX(revision_index, excluded.revision_index)
            """;
        cmd.Parameters.AddWithValue("@sid", sourceId);
        cmd.Parameters.AddWithValue("@rev", revisionIndex);
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<IdMapEntry>> CheckIntegrityAsync(
        Func<int, CancellationToken, Task<bool>> targetExistsAsync,
        CancellationToken ct)
    {
        EnsureInitialized();
        var stale = new List<IdMapEntry>();

        using var cmd = _connection!.CreateCommand();
        cmd.CommandText = "SELECT source_id, target_id FROM work_item_map";
        using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);

        var entries = new List<IdMapEntry>();
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            entries.Add(new IdMapEntry
            {
                SourceId = reader.GetInt32(0),
                TargetId = reader.GetInt32(1)
            });
        }

        foreach (var entry in entries)
        {
            ct.ThrowIfCancellationRequested();
            var exists = await targetExistsAsync(entry.TargetId, ct).ConfigureAwait(false);
            if (!exists)
                stale.Add(entry);
        }

        return stale;
    }

    /// <inheritdoc/>
    public async Task RecordSkippedRevisionAsync(int sourceId, string reason, CancellationToken ct)
    {
        EnsureInitialized();
        using var cmd = _connection!.CreateCommand();
        cmd.CommandText = """
            INSERT OR REPLACE INTO skipped_revisions (source_id, reason)
            VALUES (@sid, @reason)
            """;
        cmd.Parameters.AddWithValue("@sid", sourceId);
        cmd.Parameters.AddWithValue("@reason", reason);
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyCollection<string>> GetAppliedLinkKeysAsync(int sourceId, CancellationToken ct)
    {
        EnsureInitialized();
        using var cmd = _connection!.CreateCommand();
        cmd.CommandText = "SELECT link_key FROM applied_links WHERE source_id = @sid";
        cmd.Parameters.AddWithValue("@sid", sourceId);
        var keys = new List<string>();
        using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
            keys.Add(reader.GetString(0));
        return keys;
    }

    /// <inheritdoc/>
    public async Task SetAppliedLinkKeysAsync(int sourceId, IReadOnlyCollection<string> keys, CancellationToken ct)
    {
        EnsureInitialized();
        // A link between two items has two ends, and either item's revision can add or drop it, so each
        // change is made to the other item's keys too.
        var ownTargetId = await GetTargetWorkItemIdAsync(sourceId, ct).ConfigureAwait(false);
        var previous = await GetAppliedLinkKeysAsync(sourceId, ct).ConfigureAwait(false);
        using var tx = _connection!.BeginTransaction();
        if (ownTargetId is not null)
        {
            var current = new HashSet<string>(keys, StringComparer.OrdinalIgnoreCase);
            await ChangeOtherEndsAsync(
                (SqliteTransaction)tx,
                "DELETE FROM applied_links WHERE link_key = @key COLLATE NOCASE AND source_id IN (SELECT source_id FROM work_item_map WHERE target_id = @tid)",
                previous.Where(k => !current.Contains(k)), ownTargetId.Value, ct).ConfigureAwait(false);
            await ChangeOtherEndsAsync(
                (SqliteTransaction)tx,
                "INSERT OR IGNORE INTO applied_links (source_id, link_key) SELECT source_id, @key FROM work_item_map WHERE target_id = @tid",
                keys, ownTargetId.Value, ct).ConfigureAwait(false);
        }

        using (var delete = _connection.CreateCommand())
        {
            delete.Transaction = (SqliteTransaction)tx;
            delete.CommandText = "DELETE FROM applied_links WHERE source_id = @sid";
            delete.Parameters.AddWithValue("@sid", sourceId);
            await delete.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        using (var insert = _connection.CreateCommand())
        {
            insert.Transaction = (SqliteTransaction)tx;
            insert.CommandText = "INSERT OR IGNORE INTO applied_links (source_id, link_key) VALUES (@sid, @key)";
            insert.Parameters.AddWithValue("@sid", sourceId);
            var pKey = insert.Parameters.Add("@key", SqliteType.Text);
            foreach (var key in keys)
            {
                pKey.Value = key;
                await insert.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            }
        }

        tx.Commit();
    }

    /// <summary>Runs <paramref name="sql"/> for the item at the other end of each work item link in <paramref name="keys"/>.</summary>
    private async Task ChangeOtherEndsAsync(
        SqliteTransaction tx, string sql, IEnumerable<string> keys, int ownTargetId, CancellationToken ct)
    {
        using var cmd = _connection!.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        var pKey = cmd.Parameters.Add("@key", SqliteType.Text);
        var pTarget = cmd.Parameters.Add("@tid", SqliteType.Integer);
        foreach (var link in AppliedLinkKeys.ToRelations(keys).RelatedLinks)
        {
            pKey.Value = AppliedLinkKeys.OtherEnd(link, ownTargetId);
            pTarget.Value = link.RelatedWorkItemId;
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            _connection.Dispose();
            _connection = null;
        }
        return default;
    }

    private void EnsureInitialized()
    {
        if (_connection is null)
            throw new InvalidOperationException(
                $"{nameof(SqliteIdMapStore)} has not been initialised. Call {nameof(InitializeAsync)} first.");
    }
}
