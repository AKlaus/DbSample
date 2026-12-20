using AK.DbSample.Domain.Services.Client;
using AK.DbSample.Domain.Services.Client.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Xunit;

namespace AK.DbSample.Domain.Tests.Services.Client;

public class ClientUniqueNameOnCreateUpdateTests : TestDbBase
{
	private IClientCommandService ClientCommandService => Container.GetRequiredService<IClientCommandService>();

	public ClientUniqueNameOnCreateUpdateTests(ITestOutputHelper output) : base(output){}
	
	[Fact]
	public async Task Create_Client_With_Non_Unique_Name_Fails()
	{
		// GIVEN a DB with a client
		await SeedClient("Name");
		
		// WHEN create a new client with the same name
		var (_, result) = await ClientCommandService.Create(new CreateUpdateClientRequest("Name"));
		
		// THEN operation fails
		Assert.False(result.IsSuccess);
		await ScopedDataContextExecAsync(
			async context =>
			{
				var clientCount = await context.Clients.CountAsync();
				Assert.Equal(1, clientCount);
			});
	}
	
	[Fact]
	public async Task Create_Client_With_Name_Taken_Concurrently_Fails()
	{
		// GIVEN another request creates a client with the same name after the check
		RunOnceBeforeNextSave(() => SeedClient("Name"));
		
		// WHEN create a new client
		var (_, result) = await ClientCommandService.Create(new CreateUpdateClientRequest("Name"));
		
		// THEN operation fails as if the check had found the name
		Assert.False(result.IsSuccess);
		Assert.Equal(["Client with name 'Name' already exists"], result.Errors);
		await ScopedDataContextExecAsync(
			async context =>
			{
				var clientCount = await context.Clients.CountAsync();
				Assert.Equal(1, clientCount);
			});
	}
	
	[Fact]
	public async Task Update_Client_With_Existing_Name_Fails()
	{
		// GIVEN a DB with a client
		await SeedClient("Name1");
		var clientId = await SeedClient("Name2");
		
		// WHEN rename client 'Name2' to 'Name1'
		var result = await ClientCommandService.Update(clientId, new CreateUpdateClientRequest("Name1"));
		
		// THEN operation fails
		Assert.False(result.IsSuccess);
	}

	[Fact]
	public async Task Update_Client_With_Name_Taken_Concurrently_Fails()
	{
		// GIVEN a client, and another request creates a client with the new name after the check
		var clientId = await SeedClient("Name1");
		RunOnceBeforeNextSave(() => SeedClient("Name2"));
		
		// WHEN rename the client to 'Name2'
		var result = await ClientCommandService.Update(clientId, new CreateUpdateClientRequest("Name2"));
		
		// THEN operation fails as if the check had found the name
		Assert.False(result.IsSuccess);
		Assert.Equal(["Client with name 'Name2' already exists"], result.Errors);
		await ScopedDataContextExecAsync(
			async context =>
			{
				var client = await context.Clients.FindAsync(clientId);
				Assert.Equal("Name1", client!.Name);
			});
	}

	[Fact]
	public async Task Update_Client_With_Its_Current_Name_Succeeds()
	{
		// GIVEN a DB with a client
		var clientId = await SeedClient("Name");

		// WHEN update the client with its current name
		var result = await ClientCommandService.Update(clientId, new CreateUpdateClientRequest("Name"));

		// THEN operation succeeds
		Assert.True(result.IsSuccess);
	}
}