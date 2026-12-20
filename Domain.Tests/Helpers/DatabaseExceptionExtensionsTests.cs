using AK.DbSample.Database;
using AK.DbSample.Domain.Helpers;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;

using Xunit;

namespace AK.DbSample.Domain.Tests.Helpers;

public class DatabaseExceptionExtensionsTests(ITestOutputHelper output) : TestDbBase(output)
{
	[Theory]
	[InlineData("Data Source=localhost,1")]			// Nothing listens on the port
	[InlineData("Initial Catalog=NonExistingDb")]
	[InlineData("Password=Wrong_Passw0rd")]
	public async Task Failed_Connection_Is_Database_Unavailable(string connectionStringOverride)
	{
		// GIVEN a connection string with a wrong setting (the last value wins)
		// WHEN connect to the database
		var exception = await Assert.ThrowsAsync<SqlException>(() => ExecuteSqlAsync("SELECT 1", connectionStringOverride));

		// THEN the database is unavailable
		Assert.True(exception.IsDatabaseUnavailable());
	}

	[Fact]
	public async Task Query_Timeout_Is_Database_Unavailable()
	{
		// WHEN a query takes longer than the timeout
		var exception = await Assert.ThrowsAsync<SqlException>(() => ExecuteSqlAsync("WAITFOR DELAY '00:00:10'", "Command Timeout=1"));

		// THEN the database is unavailable, also when EF Core wraps the exception
		Assert.True(exception.IsDatabaseUnavailable());
		Assert.True(new RetryLimitExceededException("Out of retries", exception).IsDatabaseUnavailable());
	}

	[Fact]
	public async Task Invalid_Query_Is_Not_Database_Unavailable()
	{
		// WHEN query a table that doesn't exist
		var exception = await Assert.ThrowsAsync<SqlException>(() => ExecuteSqlAsync("SELECT * FROM NonExistingTable"));

		// THEN the database is available
		Assert.False(exception.IsDatabaseUnavailable());
	}

	private async Task ExecuteSqlAsync(string sql, string connectionStringOverride = "")
	{
		var connectionString = Container.GetRequiredService<DataContext>().Database.GetConnectionString();
		// Fail fast, without retries and the connection pool
		await using var connection = new SqlConnection($"{connectionString};Connection Timeout=5;ConnectRetryCount=0;Pooling=false;{connectionStringOverride}");
		await connection.OpenAsync();

		await using var command = new SqlCommand(sql, connection);
		await command.ExecuteNonQueryAsync();
	}
}
