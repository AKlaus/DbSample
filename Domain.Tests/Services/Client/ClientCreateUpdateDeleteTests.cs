using AK.DbSample.Domain.Services.Client;
using AK.DbSample.Domain.Services.Client.DTOs;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Xunit;

namespace AK.DbSample.Domain.Tests.Services.Client;

public class ClientCreateUpdateDeleteTests : TestDbBase
{
	private IClientCommandService ClientCommandService => Container.GetRequiredService<IClientCommandService>();

	public ClientCreateUpdateDeleteTests(ITestOutputHelper output) : base(output) {}
	
	[Fact]
	public async Task Create_Client_Works()
	{
		// GIVEN empty DB
		
		// WHEN create a new client
		var (clientId, result) = await ClientCommandService.Create(new CreateUpdateClientRequest("Test"));
		
		// THEN client appears in the DB
		Assert.True(result.IsSuccess);
		await ScopedDataContextExecAsync(
			async context =>
			{
				var client = await context.Clients.FindAsync(clientId);
				Assert.NotNull(client);
				Assert.Equal("Test", client.Name);
			});
	}
	
	[Theory]
	[InlineData(100, true)]
	[InlineData(101, false)]
	public async Task Create_Client_Checks_Name_Length(int nameLength, bool expectedSuccess)
	{
		// GIVEN empty DB
		
		// WHEN create a new client with a name of the given length
		var (_, result) = await ClientCommandService.Create(new CreateUpdateClientRequest(new string('A', nameLength)));
		
		// THEN operation succeeds only within the column size
		Assert.Equal(expectedSuccess, result.IsSuccess);
		await ScopedDataContextExecAsync(
			async context =>
			{
				var clientCount = await context.Clients.CountAsync();
				Assert.Equal(expectedSuccess ? 1 : 0, clientCount);
			});
	}
	
	[Fact]
	public async Task Update_Client_Works()
	{
		// GIVEN a DB with a client
		var clientId = await SeedClient("Name");
		
		// WHEN update name of the client
		var result = await ClientCommandService.Update(clientId, new CreateUpdateClientRequest("XYZ"));
		
		// THEN the name is updated
		Assert.True(result.IsSuccess);
		await ScopedDataContextExecAsync(
			async context =>
			{
				var client = await context.Clients.FindAsync(clientId);
				Assert.NotNull(client);
				Assert.Equal("XYZ", client.Name);
			});
	}
	
	[Fact]
	public async Task Delete_Client_Works()
	{
		// GIVEN a DB with a client
		var clientId = await SeedClient();
		
		// WHEN delete the client
		var result = await ClientCommandService.Delete(clientId);
		
		// THEN the client cease to exist
		Assert.True(result.IsSuccess);
		await ScopedDataContextExecAsync(
			async context =>
			{
				var client = await context.Clients.FindAsync(clientId);
				Assert.Null(client);
			});
	}

	[Fact]
	public async Task Delete_Client_With_Invoices_Deletes_Invoices()
	{
		// GIVEN a DB with a client that has an invoice
		var clientId = await SeedClient();
		await SeedInvoice("INV-1", clientId, new DateOnly(2026, 1, 1), 10);
		
		// WHEN delete the client
		var result = await ClientCommandService.Delete(clientId);
		
		// THEN the client's invoices cease to exist
		Assert.True(result.IsSuccess);
		await ScopedDataContextExecAsync(
			async context =>
			{
				var invoiceCount = await context.Invoices.CountAsync();
				Assert.Equal(0, invoiceCount);
			});
	}
}