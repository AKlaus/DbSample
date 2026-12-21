using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AK.DbSample.Domain.Helpers;

public static class DatabaseExceptionExtensions
{
	/// <summary>
	///		Checks whether the database can't be reached or didn't respond in time
	/// </summary>
	/// <remarks>
	///		It doesn't recognise an exhausted connection pool, as that isn't a <see cref="SqlException"/>
	/// </remarks>
	public static bool IsDatabaseUnavailable(this Exception? exception)
		=> exception switch
		{
			null => false,
			SqlException sqlException => sqlException.Class >= 20	// The connection failed or broke
				|| sqlException.Number is -2		// Connection or query timeout
										or 4060		// Can't open the database
										or 18456,	// Login failed
			// EF Core may wrap the original exception, e.g. when it runs out of retries
			_ => exception.InnerException.IsDatabaseUnavailable()
		};

	/// <summary>
	///		Checks whether the saved data violated a primary key or a unique index
	/// </summary>
	public static bool IsUniqueKeyViolation(this DbUpdateException exception)
		=> exception.InnerException is SqlException { Number: 2601		// Duplicate key in a unique index
															or 2627 };	// Duplicate key in a primary key or unique constraint

	/// <summary>
	///		Checks whether the saved data violated a foreign key, e.g. referred to a deleted record
	/// </summary>
	/// <remarks>
	///		SQL Server reports a violated check constraint with the same error number. The schema has none
	/// </remarks>
	public static bool IsForeignKeyViolation(this DbUpdateException exception)
		=> exception.InnerException is SqlException { Number: 547 };
}
