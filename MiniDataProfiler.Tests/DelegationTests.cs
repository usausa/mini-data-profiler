namespace MiniDataProfiler;

using System.Data;
using System.Data.Common;
using System.Transactions;

using Microsoft.Data.Sqlite;

public sealed class DelegationTests
{
    private static ProfileDbConnection CreateConnection(IProfileListener? listener = null)
    {
#pragma warning disable CA2000
        var sqlite = new SqliteConnection("Data Source=:memory:");
        var con = new ProfileDbConnection(listener ?? new RecordingListener(), sqlite);
#pragma warning restore CA2000
        con.Open();
        return con;
    }

    private static SqliteConnection CreateSqliteConnection() => new("Data Source=:memory:");

    private static ProviderDbConnection CreateProviderConnection() => new();

    private static DisposeRecordingDbConnection CreateRecordingConnection(List<string> calls) => new(calls);

    private static ProfileDbConnection Wrap(DbConnection inner) => new(new RecordingListener(), inner);

    [Fact]
    public void CommandTextGetSetIsTransparent()
    {
        // Arrange
        using var con = CreateConnection();
        using var cmd = con.CreateCommand();

        // Act
        cmd.CommandText = "SELECT 1";

        // Assert
        Assert.Equal("SELECT 1", cmd.CommandText);
    }

    [Fact]
    public void CommandTimeoutGetSetIsTransparent()
    {
        // Arrange
        using var con = CreateConnection();
        using var cmd = con.CreateCommand();

        // Act
        cmd.CommandTimeout = 42;

        // Assert
        Assert.Equal(42, cmd.CommandTimeout);
    }

    [Fact]
    public void CommandTypeGetSetIsTransparent()
    {
        // Arrange
        using var con = CreateConnection();
        using var cmd = con.CreateCommand();

        // Act
        cmd.CommandType = CommandType.Text;

        // Assert
        Assert.Equal(CommandType.Text, cmd.CommandType);
    }

    [Fact]
    public void DesignTimeVisibleGetSetIsTransparent()
    {
        // Arrange
        using var con = CreateConnection();
        using var cmd = con.CreateCommand();

        // Act
        cmd.DesignTimeVisible = false;

        // Assert
        Assert.False(cmd.DesignTimeVisible);
    }

    [Fact]
    public void UpdatedRowSourceGetSetIsTransparent()
    {
        // Arrange
        using var con = CreateConnection();
        using var cmd = con.CreateCommand();

        // Act
        cmd.UpdatedRowSource = UpdateRowSource.None;

        // Assert
        Assert.Equal(UpdateRowSource.None, cmd.UpdatedRowSource);
    }

    [Fact]
    public void ParametersWorkWithParameterizedQuery()
    {
        // Arrange
        using var con = CreateConnection();

        using var create = con.CreateCommand();
        create.CommandText = "CREATE TABLE items (id INTEGER, name TEXT)";
        create.ExecuteNonQuery();

        using var ins = con.CreateCommand();
        ins.CommandText = "INSERT INTO items VALUES (@id, @name)";
        var p1 = ins.CreateParameter();
        p1.ParameterName = "@id";
        p1.Value = 10;
        ins.Parameters.Add(p1);
        var p2 = ins.CreateParameter();
        p2.ParameterName = "@name";
        p2.Value = "test";
        ins.Parameters.Add(p2);
        ins.ExecuteNonQuery();

        // Act
        using var sel = con.CreateCommand();
        sel.CommandText = "SELECT name FROM items WHERE id = @id";
        var p3 = sel.CreateParameter();
        p3.ParameterName = "@id";
        p3.Value = 10;
        sel.Parameters.Add(p3);
        var result = sel.ExecuteScalar();

        // Assert
        Assert.Equal("test", result);
    }

    [Fact]
    public void ConnectionSetToProfileDbConnectionInnerCommandUsesInnerConnection()
    {
        // Arrange
        using var con = CreateConnection();
        using var cmd = con.CreateCommand();

        // Act
        cmd.Connection = con;
        cmd.CommandText = "SELECT 42";
        var result = cmd.ExecuteScalar();

        // Assert
        Assert.Equal(42L, result);
    }

    [Fact]
    public void ConnectionCommandUsesInnerConnection()
    {
        // Arrange
        using var inner = new DisposeRecordingDbConnection([]);
        using var con = new ProfileDbConnection(new RecordingListener(), inner);

        // Act
        using var cmd = con.CreateCommand();

        // Assert
        Assert.Same(con, cmd.Connection);
        Assert.Same(inner, inner.LastCommand!.Connection);
    }

    [Fact]
    public void DataSourceCommandKeepsInnerConnection()
    {
        // Arrange
        using var owner = new DisposeRecordingDbConnection([]);
        using var inner = new DisposeRecordingDbDataSource([], owner);
        using var ds = new ProfileDbDataSource(new RecordingListener(), inner);

        // Act
        using var cmd = ds.CreateCommand();

        // Assert
        Assert.Null(cmd.Connection);
        Assert.Same(owner, inner.LastCommand!.Connection);
    }

    [Fact]
    public void ConnectionBatchUsesInnerConnection()
    {
        // Arrange
        using var inner = new DisposeRecordingDbConnection([]);
        using var con = new ProfileDbConnection(new RecordingListener(), inner);

        // Act
        using var batch = con.CreateBatch();

        // Assert
        Assert.Same(con, batch.Connection);
        Assert.Same(inner, inner.LastBatch!.Connection);
    }

    [Fact]
    public void DataSourceBatchKeepsInnerConnection()
    {
        // Arrange
        using var owner = new DisposeRecordingDbConnection([]);
        using var inner = new DisposeRecordingDbDataSource([], owner);
        using var ds = new ProfileDbDataSource(new RecordingListener(), inner);

        // Act
        using var batch = ds.CreateBatch();

        // Assert
        Assert.Null(batch.Connection);
        Assert.Same(owner, inner.LastBatch!.Connection);
    }

    [Fact]
    public void TransactionSetToProfileDbTransactionIsUnwrapped()
    {
        // Arrange
        using var con = CreateConnection();

        using var create = con.CreateCommand();
        create.CommandText = "CREATE TABLE txtest (val INTEGER)";
        create.ExecuteNonQuery();

        // Act
        using var tx = (ProfileDbTransaction)con.BeginTransaction();

        using var ins = con.CreateCommand();
        ins.CommandText = "INSERT INTO txtest VALUES (99)";
        ins.Transaction = tx;
        ins.ExecuteNonQuery();

        tx.Commit();

        // Assert
        using var sel = con.CreateCommand();
        sel.CommandText = "SELECT val FROM txtest";
        var result = sel.ExecuteScalar();

        Assert.Equal(99L, result);
    }

    [Fact]
    public void TransactionCommitPersistsData()
    {
        // Arrange
        using var con = CreateConnection();
        using var create = con.CreateCommand();
        create.CommandText = "CREATE TABLE txdata (val INTEGER)";
        create.ExecuteNonQuery();

        // Act
        using var tx = con.BeginTransaction();
        using var ins = con.CreateCommand();
        ins.CommandText = "INSERT INTO txdata VALUES (7)";
        ins.Transaction = tx;
        ins.ExecuteNonQuery();
        tx.Commit();

        // Assert
        using var sel = con.CreateCommand();
        sel.CommandText = "SELECT COUNT(*) FROM txdata";

        Assert.Equal(1L, sel.ExecuteScalar());
    }

    [Fact]
    public void TransactionRollbackRevertsData()
    {
        // Arrange
        using var con = CreateConnection();
        using var create = con.CreateCommand();
        create.CommandText = "CREATE TABLE txdata2 (val INTEGER)";
        create.ExecuteNonQuery();

        // Act
        using var tx = con.BeginTransaction();
        using var ins = con.CreateCommand();
        ins.CommandText = "INSERT INTO txdata2 VALUES (7)";
        ins.Transaction = tx;
        ins.ExecuteNonQuery();
        tx.Rollback();

        // Assert
        using var sel = con.CreateCommand();
        sel.CommandText = "SELECT COUNT(*) FROM txdata2";

        Assert.Equal(0L, sel.ExecuteScalar());
    }

    //--------------------------------------------------------------------------------
    // Connection
    //--------------------------------------------------------------------------------

    [Fact]
    public void ConnectionPropertiesComeFromInnerConnection()
    {
        // Arrange
        using var inner = new ProviderDbConnection { ConnectionString = "a" };
        using var con = new ProfileDbConnection(new RecordingListener(), inner);
        using var sqlite = CreateConnection();

        // Act & Assert
        Assert.Equal("a", con.ConnectionString);
        con.ConnectionString = "b";
        Assert.Equal("b", inner.ConnectionString);
        Assert.Equal(7, con.ConnectionTimeout);
        Assert.Equal("server", con.DataSource);
        Assert.Equal("1.2.3", con.ServerVersion);
        Assert.True(con.CanCreateBatch);
        Assert.False(sqlite.CanCreateBatch);

        con.ChangeDatabase("db1");
        Assert.Equal("db1", inner.DatabaseName);
        Assert.Equal("db1", con.Database);
    }

    [Fact]
    public async Task ChangeDatabaseAsyncIsPassedToInnerConnection()
    {
        // Arrange
        await using var inner = CreateProviderConnection();
        await using var con = Wrap(inner);

        // Act
        await con.ChangeDatabaseAsync("db1", TestContext.Current.CancellationToken).ConfigureAwait(true);

        // Assert
        Assert.Equal("db1", inner.DatabaseName);
    }

    [Fact]
    public void EnlistTransactionIsPassedToInnerConnection()
    {
        // Arrange
        using var inner = new ProviderDbConnection();
        using var con = new ProfileDbConnection(new RecordingListener(), inner);
        using var transaction = new CommittableTransaction();

        // Act
        con.EnlistTransaction(transaction);

        // Assert
        Assert.Same(transaction, inner.EnlistedTransaction);
    }

    [Fact]
    public void OpenAndCloseChangeInnerState()
    {
        // Arrange
        using var inner = new SqliteConnection("Data Source=:memory:");
        using var con = new ProfileDbConnection(new RecordingListener(), inner);
        var changes = new List<ConnectionState>();
        con.StateChange += (_, e) => changes.Add(e.CurrentState);

        // Act & Assert
        con.Open();
        Assert.Equal(ConnectionState.Open, inner.State);
        con.Close();
        Assert.Equal(ConnectionState.Closed, inner.State);
        Assert.Equal([ConnectionState.Open, ConnectionState.Closed], changes);
    }

    [Fact]
    public async Task OpenAsyncAndCloseAsyncChangeInnerState()
    {
        // Arrange
        await using var inner = CreateSqliteConnection();
        await using var con = Wrap(inner);

        // Act & Assert
        await con.OpenAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
        Assert.Equal(ConnectionState.Open, inner.State);
        await con.CloseAsync().ConfigureAwait(true);
        Assert.Equal(ConnectionState.Closed, inner.State);
    }

    private static string Dump(DataTable table) =>
        String.Join('\n', table.Rows.Cast<DataRow>().Select(static x => String.Join(',', x.ItemArray)).Prepend(table.TableName));

    [Fact]
    public void GetSchemaReturnsInnerSchema()
    {
        // Arrange
        using var con = CreateConnection();
        var inner = con.InnerConnection;
        using var expectedAll = inner.GetSchema();
        using var expectedWords = inner.GetSchema("ReservedWords");
        var expectedError = Assert.Throws<ArgumentException>(() => inner.GetSchema("ReservedWords", ["x"]));

        // Act
        using var all = con.GetSchema();
        using var words = con.GetSchema("ReservedWords");
        using var restricted = con.GetSchema("ReservedWords", []);
        var error = Assert.Throws<ArgumentException>(() => con.GetSchema("ReservedWords", ["x"]));

        // Assert
        Assert.NotEmpty(expectedAll.Rows);
        Assert.NotEmpty(expectedWords.Rows);
        Assert.Equal(Dump(expectedAll), Dump(all));
        Assert.Equal(Dump(expectedWords), Dump(words));
        Assert.Equal(Dump(expectedWords), Dump(restricted));
        Assert.Equal(expectedError.Message, error.Message);
    }

    [Fact]
    public async Task GetSchemaAsyncReturnsInnerSchema()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        await using var con = CreateConnection();
        var inner = con.InnerConnection;
        using var expectedAll = await inner.GetSchemaAsync(token).ConfigureAwait(true);
        using var expectedWords = await inner.GetSchemaAsync("ReservedWords", token).ConfigureAwait(true);
        var expectedError = await Assert.ThrowsAsync<ArgumentException>(() => inner.GetSchemaAsync("ReservedWords", ["x"], token)).ConfigureAwait(true);

        // Act
        using var all = await con.GetSchemaAsync(token).ConfigureAwait(true);
        using var words = await con.GetSchemaAsync("ReservedWords", token).ConfigureAwait(true);
        using var restricted = await con.GetSchemaAsync("ReservedWords", [], token).ConfigureAwait(true);
        var error = await Assert.ThrowsAsync<ArgumentException>(() => con.GetSchemaAsync("ReservedWords", ["x"], token)).ConfigureAwait(true);

        // Assert
        Assert.NotEmpty(expectedAll.Rows);
        Assert.NotEmpty(expectedWords.Rows);
        Assert.Equal(Dump(expectedAll), Dump(all));
        Assert.Equal(Dump(expectedWords), Dump(words));
        Assert.Equal(Dump(expectedWords), Dump(restricted));
        Assert.Equal(expectedError.Message, error.Message);
    }

    [Fact]
    public void DataSourceConnectionStringComesFromInnerDataSource()
    {
        // Arrange
        using var inner = new FakeDbDataSource("Data Source=:memory:");
        using var ds = new ProfileDbDataSource(new RecordingListener(), inner);

        // Assert
        Assert.Equal("Data Source=:memory:", ds.ConnectionString);
    }

    //--------------------------------------------------------------------------------
    // Command and batch
    //--------------------------------------------------------------------------------

    [Fact]
    public void CommandCancelAndPrepareArePassedToInnerCommand()
    {
        // Arrange
        List<string> calls = [];
        using var inner = new DisposeRecordingDbConnection(calls);
        using var con = new ProfileDbConnection(new RecordingListener(), inner);
        using var cmd = con.CreateCommand();

        // Act
        cmd.Cancel();
        cmd.Prepare();

        // Assert
        Assert.Equal(["Command.Cancel", "Command.Prepare"], calls);
    }

    [Fact]
    public async Task CommandPrepareAsyncIsPassedToInnerCommand()
    {
        // Arrange
        List<string> calls = [];
        await using var inner = CreateRecordingConnection(calls);
        await using var con = Wrap(inner);
        await using var cmd = con.CreateCommand();

        // Act
        await cmd.PrepareAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);

        // Assert
        Assert.Equal(["Command.PrepareAsync"], calls);
    }

    [Fact]
    public void BatchCancelAndPrepareArePassedToInnerBatch()
    {
        // Arrange
        List<string> calls = [];
        using var inner = new DisposeRecordingDbConnection(calls);
        using var con = new ProfileDbConnection(new RecordingListener(), inner);
        using var batch = con.CreateBatch();

        // Act
        batch.Timeout = 42;
        batch.Cancel();
        batch.Prepare();

        // Assert
        Assert.Equal(42, batch.Timeout);
        Assert.Equal(42, inner.LastBatch!.Timeout);
        Assert.Equal(["Batch.Cancel", "Batch.Prepare"], calls);
    }

    [Fact]
    public async Task BatchPrepareAsyncIsPassedToInnerBatch()
    {
        // Arrange
        List<string> calls = [];
        await using var inner = CreateRecordingConnection(calls);
        await using var con = Wrap(inner);
        await using var batch = con.CreateBatch();

        // Act
        await batch.PrepareAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);

        // Assert
        Assert.Equal(["Batch.PrepareAsync"], calls);
    }

    [Fact]
    public void ConnectionAndTransactionAreUnwrappedForInner()
    {
        // Arrange
        using var inner1 = new DisposeRecordingDbConnection([]);
        using var con1 = new ProfileDbConnection(new RecordingListener(), inner1);
        using var inner2 = new DisposeRecordingDbConnection([]);
        using var con2 = new ProfileDbConnection(new RecordingListener(), inner2);
        using var tx = con2.BeginTransaction();
        using var innerTx = inner2.BeginTransaction();
        using var cmd = con1.CreateCommand();
        using var batch = con1.CreateBatch();

        // Act & Assert
        cmd.Connection = con2;
        batch.Connection = con2;
        cmd.Transaction = tx;
        batch.Transaction = tx;
        Assert.Same(con2, tx.Connection);
        Assert.Same(con2, cmd.Connection);
        Assert.Same(con2, batch.Connection);
        Assert.Same(tx, cmd.Transaction);
        Assert.Same(tx, batch.Transaction);
        Assert.Same(inner2, inner1.LastCommand!.Connection);
        Assert.Same(inner2, inner1.LastBatch!.Connection);
        Assert.IsType<DisposeRecordingDbTransaction>(inner1.LastCommand.Transaction);
        Assert.Same(inner1.LastCommand.Transaction, inner1.LastBatch.Transaction);

        cmd.Connection = inner2;
        batch.Connection = inner2;
        cmd.Transaction = innerTx;
        batch.Transaction = innerTx;
        Assert.Same(inner2, inner1.LastCommand.Connection);
        Assert.Same(inner2, inner1.LastBatch.Connection);
        Assert.Same(innerTx, inner1.LastCommand.Transaction);
        Assert.Same(innerTx, inner1.LastBatch.Transaction);
    }

    //--------------------------------------------------------------------------------
    // Transaction
    //--------------------------------------------------------------------------------

    private static void CreateTable(ProfileDbConnection con)
    {
        using var cmd = con.CreateCommand();
        cmd.CommandText = "CREATE TABLE t (val INTEGER)";
        cmd.ExecuteNonQuery();
    }

    private static void Insert(ProfileDbConnection con, DbTransaction tx, int value)
    {
        using var cmd = con.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "INSERT INTO t VALUES (@value)";
        var parameter = cmd.CreateParameter();
        parameter.ParameterName = "@value";
        parameter.Value = value;
        cmd.Parameters.Add(parameter);
        cmd.ExecuteNonQuery();
    }

    private static object? Values(ProfileDbConnection con)
    {
        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT group_concat(val) FROM (SELECT val FROM t ORDER BY val)";
        return cmd.ExecuteScalar();
    }

    [Fact]
    public async Task TransactionPropertiesComeFromInnerTransaction()
    {
        // Arrange
        await using var inner = CreateRecordingConnection([]);
        await using var con = Wrap(inner);

        // Act
        var tx = await con.BeginTransactionAsync(System.Data.IsolationLevel.Snapshot, TestContext.Current.CancellationToken).ConfigureAwait(true);

        // Assert
        Assert.Equal(System.Data.IsolationLevel.Snapshot, tx.IsolationLevel);
        Assert.False(tx.SupportsSavepoints);
        Assert.Same(con, tx.Connection);
        await tx.DisposeAsync().ConfigureAwait(true);
    }

    [Fact]
    public async Task TransactionAsyncCompletesInnerTransaction()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        await using var con = CreateConnection();
        CreateTable(con);

        // Act
        var tx = await con.BeginTransactionAsync(token).ConfigureAwait(true);
        Insert(con, tx, 1);
        await tx.CommitAsync(token).ConfigureAwait(true);
        await tx.DisposeAsync().ConfigureAwait(true);

        tx = await con.BeginTransactionAsync(token).ConfigureAwait(true);
        Insert(con, tx, 2);
        await tx.RollbackAsync(token).ConfigureAwait(true);

        // Assert
        Assert.Equal("1", Values(con));
        await tx.DisposeAsync().ConfigureAwait(true);
    }

    [Fact]
    public void SavepointIsPassedToInnerTransaction()
    {
        // Arrange
        using var con = CreateConnection();
        CreateTable(con);
        using var tx = con.BeginTransaction();

        // Act
        Insert(con, tx, 1);
        tx.Save("s1");
        Insert(con, tx, 2);
        tx.Rollback("s1");
        Insert(con, tx, 3);
        tx.Release("s1");

        // Assert
        Assert.True(tx.SupportsSavepoints);
        Assert.Throws<SqliteException>(() => tx.Rollback("s1"));
        tx.Commit();
        Assert.Equal("1,3", Values(con));
    }

    [Fact]
    public async Task SavepointAsyncIsPassedToInnerTransaction()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        await using var con = CreateConnection();
        CreateTable(con);
        var tx = await con.BeginTransactionAsync(token).ConfigureAwait(true);

        // Act
        Insert(con, tx, 1);
        await tx.SaveAsync("s1", token).ConfigureAwait(true);
        Insert(con, tx, 2);
        await tx.RollbackAsync("s1", token).ConfigureAwait(true);
        Insert(con, tx, 3);
        await tx.ReleaseAsync("s1", token).ConfigureAwait(true);

        // Assert
        await Assert.ThrowsAsync<SqliteException>(() => tx.RollbackAsync("s1", token)).ConfigureAwait(true);
        await tx.CommitAsync(token).ConfigureAwait(true);
        Assert.Equal("1,3", Values(con));
        await tx.DisposeAsync().ConfigureAwait(true);
    }
}
