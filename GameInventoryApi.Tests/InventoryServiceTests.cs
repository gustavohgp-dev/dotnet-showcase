using DotNetGameInventoryAPI.Data;
using DotNetGameInventoryAPI.Models;
using DotNetGameInventoryAPI.Services;
using Microsoft.EntityFrameworkCore;

namespace GameInventoryApi.Tests;

public class InventoryServiceTests
{
    private AppDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        
        return new AppDbContext(options);
    }
    
    [Fact]
    public void GetAll_EmptyDatabase_ReturnsEmptyList()
    {
        // Arrange
        var context = CreateInMemoryContext();
        var service = new InventoryService(context);

        // Act
        var result = service.GetAll();

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public void GetAll_WithItems_ReturnsAllItems()
    {
        //Arrange
        AppDbContext context = CreateInMemoryContext();
        context.InventoryItems.AddRange(
            new InventoryItem{Name = "Iron Sword", Quantity = 1},
            new InventoryItem{Name = "Health Potion", Quantity = 5}
            );

        context.SaveChanges();
        InventoryService service = new InventoryService(context);
        
        //Act
        IEnumerable<InventoryItem> result = service.GetAll();
        
        //Assert
        Assert.Equal(2, result.Count());
    }

    [Fact]
    public void GetByID_ExistingID_ReturnsCorrectItem()
    {
        //Arrange
        AppDbContext context = CreateInMemoryContext();
        context.InventoryItems.AddRange(
            new InventoryItem{Name = "Iron Sword", Quantity = 1},
            new InventoryItem{Name = "Health Potion", Quantity = 5}
        );

        context.SaveChanges();
        
        InventoryService service = new InventoryService(context);
        InventoryItem savedItem = context.InventoryItems.First(i => i.Name == "Health Potion");
        
        //Act
        InventoryItem? result = service.GetById(savedItem.Id);
        
        //Assert
        Assert.NotNull(result);
        Assert.Equal("Health Potion", result.Name);
    }

    [Fact]
    public void GetById_NonExistentId_ReturnsNull()
    {
        //Arrange
        AppDbContext context = CreateInMemoryContext();
        context.InventoryItems.AddRange(
            new InventoryItem{Name = "Iron Sword", Quantity = 1},
            new InventoryItem{Name = "Health Potion", Quantity = 5}
        );

        context.SaveChanges();
        InventoryService service = new InventoryService(context);
        
        //Act
        InventoryItem? result = service.GetById(3);
        
        //Assert
        Assert.Null(result);
    }

    [Fact]
    public void Create_ValidDto_AssignsIdAndPersistsItem()
    {
        //Arrange
        AppDbContext context = CreateInMemoryContext();
        context.InventoryItems.AddRange(
            new InventoryItem{Name = "Iron Sword", Quantity = 1},
            new InventoryItem{Name = "Health Potion", Quantity = 5}
        );

        context.SaveChanges();
        InventoryService service = new InventoryService(context);

        //Act
        InventoryItem createdItem = service.Create(new CreateInventoryItemDto { Name = "Iron Shield", Quantity = 1 });
        IEnumerable<InventoryItem> result1 = service.GetAll();
        InventoryItem? result2 = service.GetById(createdItem.Id);

        //Assert
        Assert.Equal(3, result1.Count());
        Assert.NotNull(result2);
        Assert.Equal("Iron Shield", result2.Name);
    }

    [Fact]
    public void Delete_ExistingId_ReturnsTrueAndRemovesItem()
    {
        //Arrange
        AppDbContext context = CreateInMemoryContext();
        context.InventoryItems.AddRange(
            new InventoryItem{Name = "Iron Sword", Quantity = 1},
            new InventoryItem{Name = "Health Potion", Quantity = 5}
        );

        context.SaveChanges();
        InventoryService service = new InventoryService(context);
        
        //Act
        var result1 = service.Delete(1);
        var result2 = service.GetAll();
        
        //Assert
        Assert.True(result1);
        Assert.Single(result2);
    }
}