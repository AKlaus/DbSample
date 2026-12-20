using AK.DbSample.Domain.Helpers;

using DomainResults.Common;
using DomainResults.Mvc;

using Microsoft.AspNetCore.Diagnostics;

namespace AK.DbSample.Api.Configuration;

/// <summary>
///		Responds with '503 Service Unavailable' when the database is unavailable.
///		Any other exception gets the default '500 Internal Server Error'
/// </summary>
/// <remarks>
///		It doesn't log the exception, as EF Core has already done it
/// </remarks>
internal class DatabaseUnavailableExceptionHandler : IExceptionHandler
{
	public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
	{
		if (!exception.IsDatabaseUnavailable())
			return false;

		await DomainResult.CriticalDependencyError("The database can't be reached or didn't respond in time. Try again later.")
			.ToResult((problemDetails, _) => problemDetails.Title = "The database is unavailable")
			.ExecuteAsync(httpContext);
		return true;
	}
}
