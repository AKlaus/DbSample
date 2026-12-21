using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AK.DbSample.Domain.Tests.Helpers;

/// <summary>
///		Runs an action once, just before the next save, e.g. to simulate a concurrent request
/// </summary>
internal class BeforeSaveInterceptor : SaveChangesInterceptor
{
	private Func<Task>? _action;

	public void RunOnceBeforeNextSave(Func<Task> action) => _action = action;

	public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
	{
		var action = _action;
		_action = null;		// The action may save changes too, which mustn't run it again
		if (action != null)
			await action();

		return result;
	}
}
