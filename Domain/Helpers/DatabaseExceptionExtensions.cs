using Microsoft.Data.SqlClient;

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
}
