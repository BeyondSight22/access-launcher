namespace AccessLauncher.Tests;

// My Shopping List (Kenneth, 2026-12-28): first of the four
// Useful examples he approved. Add/check/remove with
// quantities, plain text export for the phone.
public sealed class ShoppingListTests
{
    [Fact]
    public void ToTextFile_StillToGetFirst_CheckedAfter()
    {
        var items = new[]
        {
            new ShoppingItem { Name = "Milk", Quantity = "1 gallon", Checked = true },
            new ShoppingItem { Name = "Eggs", Quantity = "2 dozen", Note = "brown if they have them" },
            new ShoppingItem { Name = "Bread" }
        };
        var text = ShoppingListText.ToTextFile(items);
        Assert.Contains("My Shopping List", text);
        Assert.Contains("2 items still to get.", text);
        Assert.Contains("[ ] Eggs — quantity 2 dozen — brown if they have them", text);
        Assert.Contains("[ ] Bread", text);
        Assert.Contains("Already got:", text);
        Assert.Contains("[x] Milk — quantity 1 gallon", text);
        Assert.True(text.IndexOf("Eggs", System.StringComparison.Ordinal) <
                    text.IndexOf("Milk", System.StringComparison.Ordinal));
        Assert.Equal("Eggs, quantity 2 dozen, brown if they have them, not checked",
            items[1].ToString());
        Assert.Equal("Milk, quantity 1 gallon, checked, already got it",
            items[0].ToString());
    }

    [Fact]
    public void Catalog_ShoppingListIsFourteenthSmallApp()
    {
        var app = SmallAppCatalog.All[13];
        Assert.Equal("My Shopping List", app.Name);
        Assert.Equal("MyShoppingList.exe", app.ExeName);
        Assert.Equal("0.20.39", app.AppVersion);
        Assert.Equal("My-Shopping-List-v0.20.39-win-x64.zip", app.AssetName());
    }
}
