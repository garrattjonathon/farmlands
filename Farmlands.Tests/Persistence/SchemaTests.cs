using Farmlands.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Farmlands.Tests.Persistence;

/// <summary>Checks the generated DDL without needing a database, so these always run.</summary>
public class SchemaTests
{
    private static readonly string Script = BuildScript();

    private static string BuildScript()
    {
        var options = new DbContextOptionsBuilder<FarmlandsDbContext>().UseSqlServer("Server=unused;Database=unused").Options;
        using var db = new FarmlandsDbContext(options);
        return db.Database.GenerateCreateScript();
    }

    [Theory]
    [InlineData("CREATE TABLE [categories]")]
    [InlineData("CREATE TABLE [customers]")]
    [InlineData("CREATE TABLE [products]")]
    [InlineData("CREATE TABLE [product_tags]")]
    [InlineData("CREATE TABLE [saved_lists]")]
    [InlineData("CREATE TABLE [saved_list_items]")]
    public void Creates_the_planned_tables(string expected) => Assert.Contains(expected, Script);

    [Theory]
    [InlineData("[stores]")]
    [InlineData("store_id")]
    [InlineData("outbox")]
    [InlineData("processed_messages")]
    [InlineData("dead_letter")]
    public void Leaves_out_of_scope_tables_out(string unexpected) => Assert.DoesNotContain(unexpected, Script, StringComparison.OrdinalIgnoreCase);

    [Theory]
    [InlineData("[price_cents] bigint NOT NULL")]
    [InlineData("[gst_inclusive] bit NOT NULL")]
    [InlineData("[stock_on_hand] int NOT NULL")]
    [InlineData("[reorder_level] int NOT NULL")]
    [InlineData("[attributes_json] nvarchar(max) NOT NULL")]
    [InlineData("[sku] varchar(20) NOT NULL")]
    [InlineData("[created_utc] datetimeoffset NOT NULL")]
    [InlineData("[customer_id] int NOT NULL")]
    [InlineData("FK_saved_lists_customers_customer_id")]
    [InlineData("[id] uniqueidentifier NOT NULL")]
    public void Uses_the_planned_column_names_and_types(string expected) => Assert.Contains(expected, Script);

    [Theory]
    [InlineData("ck_products_status")]
    [InlineData("ck_products_price_cents")]
    [InlineData("ck_products_stock_on_hand")]
    [InlineData("ck_products_reorder_level")]
    [InlineData("ck_products_attributes_json")]
    [InlineData("ck_saved_list_items_quantity")]
    [InlineData("ux_products_sku")]
    public void Enforces_the_rules_in_the_database_too(string expected) => Assert.Contains(expected, Script);
}
