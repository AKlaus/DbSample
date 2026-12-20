using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;

namespace AK.DbSample.Api.Configuration;

/// <summary>
///		Responds with '503 Service Unavailable' when the API can't reach the database.
///		Any other exception gets the default '500 Internal Server Error'
/// </summary>
/// <remarks>
///		It doesn't log the exception, as EF Core has already done it
/// </remarks>
internal class DatabaseUnavailableExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
	public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
	{
		if (!IsDatabaseUnavailable(exception))
			return false;

		httpContext.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
		return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
		{
			HttpContext = httpContext,
			ProblemDetails =
			{
				Status = StatusCodes.Status503ServiceUnavailable,
				Title = "The database is unavailable",
				Detail = "Can't connect to the database. Try again later."
			}
		});
	}

	private static bool IsDatabaseUnavailable(Exception? exception)
		=> exception switch
		{
			null => false,
			SqlException sqlException => sqlException.Class >= 20	// The connection failed or broke
				|| sqlException.Number is -2		// Timeout
										or 4060		// Can't open the database
										or 18456,	// Login failed
			// EF Core may wrap the original exception, e.g. when it runs out of retries
			_ => IsDatabaseUnavailable(exception.InnerException)
		};
}
