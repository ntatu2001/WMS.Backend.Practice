using System.Net;
using System.Text.Json;

namespace WMS.Practice.Tests;

[Collection("api")]
public class AuthorizationTests
{
    private readonly ApiFixture _api;
    public AuthorizationTests(ApiFixture api) => _api = api;

    [PostgresFact]
    public async Task Health_check_is_open_to_anonymous_callers()
    {
        var response = await _api.GetAsync("/health", role: null);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("Healthy", response.Body);
    }

    public static IEnumerable<object[]> Urls() => new[]
    {
        "SearchOrders?kind=receipt",
        "OrderStatistics?kind=receipt&groupBy=status",
        "WarehouseSummary",
        "SearchLocations",
        "StockSummary",
        "FindLots",
        "MovementReport?from=2026-11-01&to=2026-11-30",
        "SearchStockTakes",
        "LocationHistory?locationId=A.1.1",
    }.Select(u => new object[] { u });

    [PostgresTheory, MemberData(nameof(Urls))]
    public async Task Manager_gets_200_and_Admin_gets_200(string url)
    {
        Assert.Equal(HttpStatusCode.OK, (await _api.GetAsync("WarehouseAPI/InventoryReport/" + url, "Manager")).Status);
        Assert.Equal(HttpStatusCode.OK, (await _api.GetAsync("WarehouseAPI/InventoryReport/" + url, "Admin")).Status);
    }

    [PostgresTheory, MemberData(nameof(Urls))]
    public async Task Staff_gets_403(string url) =>
        Assert.Equal(HttpStatusCode.Forbidden, (await _api.GetAsync("WarehouseAPI/InventoryReport/" + url, "Staff")).Status);

    [PostgresTheory, MemberData(nameof(Urls))]
    public async Task Anonymous_gets_401(string url) =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.GetAsync("WarehouseAPI/InventoryReport/" + url, null)).Status);
}

[Collection("api")]
public class StockTests
{
    private readonly ApiFixture _api;
    public StockTests(ApiFixture api) => _api = api;

    private Task<ApiResult> Get(string url) => _api.GetAsync("WarehouseAPI/InventoryReport/" + url);

    [PostgresFact]
    public async Task StockSummary_groups_by_material_and_never_adds_different_units()
    {
        var r = await Get("StockSummary");
        Assert.Equal(HttpStatusCode.OK, r.Status);
        Assert.Equal(new[] { "M1", "M2", "M3" }.OrderBy(x => x), r.Column("materialId").OrderBy(x => x));

        var steel = r.Row("materialId", "M1");
        Assert.Equal(29490, steel.GetProperty("totalQuantity").GetDouble());
        Assert.Equal("kg", steel.GetProperty("unit").GetString());
        Assert.Equal(3, steel.GetProperty("lotCount").GetInt32());
        Assert.Equal(3, steel.GetProperty("locationCount").GetInt32());

        Assert.Equal("pcs", r.Row("materialId", "M2").GetProperty("unit").GetString());
        // The text 'None' is treated as no unit.
        Assert.Equal(JsonValueKind.Null, r.Row("materialId", "M3").GetProperty("unit").ValueKind);
        // The key field is absent when grouping by material.
        Assert.False(steel.TryGetProperty("warehouseId", out _));
    }

    [PostgresFact]
    public async Task StockSummary_ignores_the_case_of_exact_ids()
    {
        var r = await Get("StockSummary?warehouseId=wh1&materialId=m1");
        Assert.Equal(HttpStatusCode.OK, r.Status);
        Assert.Equal(29490, r.Rows[0].GetProperty("totalQuantity").GetDouble());
    }

    [PostgresFact]
    public async Task StockSummary_by_location_prefix_does_not_match_a_longer_sibling()
    {
        var r = await Get("StockSummary?groupBy=location&locationPrefix=A.1.1");
        Assert.Equal(new[] { "A.1.1" }, r.Column("locationId")); // A.1.10 is excluded, A.1.1.1 holds no stock
        Assert.Equal(9490, r.Rows[0].GetProperty("totalQuantity").GetDouble());
    }

    [PostgresFact]
    public async Task StockSummary_by_warehouse_and_lot_return_their_key()
    {
        var byWarehouse = await Get("StockSummary?groupBy=warehouse");
        Assert.All(byWarehouse.Column("warehouseId"), w => Assert.Equal("WH1", w));

        var byLot = await Get("StockSummary?groupBy=lot&materialId=M1");
        Assert.Equal(new[] { "L1", "L2", "L3" }, byLot.Column("lotNumber").OrderBy(x => x));
    }

    [PostgresFact]
    public async Task StockSummary_stockLevel_out_of_stock_keeps_materials_without_stock()
    {
        var r = await Get("StockSummary?stockLevel=out_of_stock");
        Assert.Equal(new[] { "M4" }, r.Column("materialId"));
        Assert.Equal(0, r.Rows[0].GetProperty("totalQuantity").GetDouble());
    }

    [PostgresFact]
    public async Task StockSummary_stockLevel_below_minimum_uses_MinimumStockLevel()
    {
        var r = await Get("StockSummary?stockLevel=below_minimum");
        // M2: 50 < 1000. M4: 0 < 5. M3 has no minimum, M1 has none either.
        Assert.Equal(new[] { "M2", "M4" }, r.Column("materialId").OrderBy(x => x));
        Assert.Equal(1000, r.Row("materialId", "M2").GetProperty("minimumStock").GetDouble());
    }

    [PostgresFact]
    public async Task StockSummary_filters_by_material_class_name_partially()
    {
        var r = await Get("StockSummary?materialClass=meta");
        Assert.Equal(new[] { "M1", "M2" }, r.Column("materialId").OrderBy(x => x));
    }

    [PostgresFact]
    public async Task StockSummary_stockLevel_with_other_groupBy_is_400_and_names_the_parameter()
    {
        var r = await Get("StockSummary?groupBy=location&stockLevel=out_of_stock");
        Assert.Equal(HttpStatusCode.BadRequest, r.Status);
        Assert.Contains("stockLevel", r.Json.GetProperty("message").GetString());
    }

    [PostgresTheory]
    [InlineData("StockSummary?warehouseId=NOPE", "Warehouse NOPE not found")]
    [InlineData("StockSummary?materialId=NOPE", "Material NOPE not found")]
    [InlineData("StockSummary?locationPrefix=ZZ", "Location ZZ not found")]
    [InlineData("FindLots?warehouseId=NOPE", "Warehouse NOPE not found")]
    [InlineData("FindLots?materialId=NOPE", "Material NOPE not found")]
    [InlineData("SearchLocations?warehouseId=NOPE", "Warehouse NOPE not found")]
    [InlineData("WarehouseSummary?warehouseId=NOPE", "Warehouse NOPE not found")]
    [InlineData("MovementReport?from=2026-11-01&to=2026-11-30&materialId=NOPE", "Material NOPE not found")]
    [InlineData("SearchStockTakes?lotNumber=NOPE", "Lot NOPE not found")]
    [InlineData("LocationHistory?locationId=NOPE", "Location NOPE not found")]
    public async Task Unknown_ids_are_404_with_a_clear_message(string url, string message)
    {
        var r = await Get(url);
        Assert.Equal(HttpStatusCode.NotFound, r.Status);
        Assert.Equal(message, r.Json.GetProperty("message").GetString());
    }

    [PostgresFact]
    public async Task A_valid_warehouse_without_stock_is_200_and_empty()
    {
        var r = await Get("StockSummary?warehouseId=WH2");
        Assert.Equal(HttpStatusCode.OK, r.Status);
        Assert.Empty(r.RowList);
        Assert.Equal(0, r.Json.GetProperty("totalMatched").GetInt32());
    }

    [PostgresFact]
    public async Task FindLots_hides_empty_lots_unless_a_status_is_given()
    {
        var plain = await Get("FindLots");
        Assert.DoesNotContain("L6", plain.Column("lotNumber"));
        Assert.Equal(5, plain.Json.GetProperty("totalMatched").GetInt32());

        var blocked = await Get("FindLots?status=IsBlocked");
        Assert.Equal(new[] { "L6" }, blocked.Column("lotNumber"));
        Assert.Equal(0, blocked.Rows[0].GetProperty("quantity").GetDouble());
    }

    [PostgresFact]
    public async Task FindLots_default_order_is_oldest_receipt_first_with_unreceived_lots_last()
    {
        var r = await Get("FindLots");
        Assert.Equal(new[] { "L1", "L4", "L2", "L3", "L5" }, r.Column("lotNumber"));
        Assert.StartsWith("2026-11-05", r.Rows[0].GetProperty("receivedDate").GetString());
        Assert.Equal("WH1", r.Rows[0].GetProperty("warehouses").GetString());
    }

    [PostgresFact]
    public async Task FindLots_neverIssued_ignores_cancelled_issue_lots()
    {
        var r = await Get("FindLots?neverIssued=true");
        // L1 was issued (IL1 Done); L4 only has a Cancelled issue lot.
        Assert.Equal(new[] { "L2", "L3", "L4", "L5" }, r.Column("lotNumber").OrderBy(x => x));
    }

    [PostgresFact]
    public async Task FindLots_filters_by_quantity_age_sort_and_limit()
    {
        Assert.Equal(new[] { "L4", "L5" }, (await Get("FindLots?maxQuantity=100")).Column("lotNumber").OrderBy(x => x));
        Assert.Equal(new[] { "L1", "L4" }, (await Get("FindLots?receivedBefore=2026-11-10")).Column("lotNumber").OrderBy(x => x));
        Assert.Equal("L3", (await Get("FindLots?sort=quantity_desc")).Rows[0].GetProperty("lotNumber").GetString());

        var limited = await Get("FindLots?limit=2");
        Assert.True(limited.Json.GetProperty("truncated").GetBoolean());
        Assert.Equal(5, limited.Json.GetProperty("totalMatched").GetInt32());
        Assert.Equal(2, limited.Rows.GetArrayLength());
    }

    [PostgresFact]
    public async Task FindLots_with_a_warehouse_returns_only_lots_stored_there()
    {
        Assert.Equal(5, (await Get("FindLots?warehouseId=WH1")).Rows.GetArrayLength());
        Assert.Empty((await Get("FindLots?warehouseId=WH2")).RowList);
    }

    [PostgresFact]
    public async Task FindLots_invalid_status_and_sort_are_400()
    {
        var status = await Get("FindLots?status=Bogus");
        Assert.Equal(HttpStatusCode.BadRequest, status.Status);
        Assert.Contains("status", status.Json.GetProperty("message").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await Get("FindLots?sort=sideways")).Status);
    }
}
