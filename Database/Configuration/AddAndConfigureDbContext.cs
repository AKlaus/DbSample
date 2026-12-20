using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AK.DbSample.Database.Configuration;

public static partial class ServiceCollectionExtensions
{
	/// <summary>
	///		Register the main databases
	/// </summary>
	public static void AddAndConfigureDbContext(this IServiceCollection services, string? connectionString, bool registerMigrationsAssembly)
	{
		services.AddDbContext<DataContext>((_, options) =>
			{
				connectionString = connectionString?.Trim();

				// 'dotnet ef' commands need a connection string even when they do not connect, as in the build pipeline.
				// See https://github.com/dotnet/efcore/issues/1470#issuecomment-163353265
				if (string.IsNullOrWhiteSpace(connectionString))
					connectionString = "Server=localhost,1433;Initial Catalog=SampleDb";

				// Enabling retries for resiliency, see: https://docs.microsoft.com/en-us/ef/core/miscellaneous/connection-resiliency
				options.UseSqlServer(connectionString,
					sqlOptions =>
					{
						sqlOptions.EnableRetryOnFailure();
						if (registerMigrationsAssembly)
							sqlOptions.MigrationsAssembly(typeof(DataContext).Assembly.FullName);
					});
			});
	}
}
