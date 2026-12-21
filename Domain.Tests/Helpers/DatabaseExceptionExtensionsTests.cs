using AK.DbSample.Database;
using AK.DbSample.Database.Entities;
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

	[Fact]
	public async Task Foreign_Key_Violation_Is_Not_Unique_Key_Violation()
	{
		// WHEN save an invoice for a client that doesn't exist
		var exception = await Assert.ThrowsAsync<DbUpdateException>(() => ScopedDataContextExecAsync(
			async context =>
			{
				context.Invoices.Add(new Invoice { Number = "INV-01", ClientId = 1, Date = DateOnly.Parse("2020-07-07"), Amount = 10 });
				await context.SaveChangesAsync();
			}));

		// THEN it's a foreign key violation, not a unique key violation
		Assert.True(exception.IsForeignKeyViolation());
		Assert.False(exception.IsUniqueKeyViolation());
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
